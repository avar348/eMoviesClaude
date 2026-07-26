# eMovies API

A C# (.NET 10) **modular monolith** backend: one deployable ASP.NET Core host, four
independent modules, each owning its own models, controllers, services, AutoMapper
profiles and PostgreSQL schema. Authentication is delegated to **Keycloak**.

---

## Architecture

```
api/
├── eMovies.slnx
├── docker-compose.yml          Postgres + Keycloak + API
├── Dockerfile
├── keycloak/
│   └── emovies-realm.json      Realm, clients, roles and demo users (auto-imported)
└── src/
    ├── Api/eMovies.Api/                 Host: pipeline, Keycloak auth, Swagger, health
    ├── Shared/eMovies.Shared/           Shared kernel: IModule, ICurrentUser, paging, auditing
    └── Modules/
        ├── Catalog/
        │   ├── eMovies.Modules.Catalog.Contracts/   Published cross-module surface
        │   └── eMovies.Modules.Catalog/             Movies, genres, stock  → schema `catalog`
        ├── Identity/eMovies.Modules.Identity/       User profiles          → schema `identity`
        ├── Rentals/eMovies.Modules.Rentals/         Rent / return / fees   → schema `rentals`
        └── Reviews/eMovies.Modules.Reviews/         Ratings + moderation   → schema `reviews`
```

### What makes it modular

Every module implements `IModule` (in the shared kernel) and is registered in exactly one
place — `ModuleExtensions.Modules`. The host knows nothing about a module's internals.

```csharp
public static readonly IReadOnlyList<IModule> Modules =
[
    new CatalogModule(),
    new IdentityModule(),
    new RentalsModule(),
    new ReviewsModule(),
];
```

Each module:

- has its **own `DbContext`, PostgreSQL schema and migration history table**, so modules
  migrate and evolve independently;
- keeps its controllers in its own assembly (registered as MVC *application parts*);
- registers its own services and options (`Modules:Rentals`, `Modules:Reviews`).

**Modules never touch each other's tables.** The only cross-module path is a published
contract in a separate assembly. Catalog publishes `ICatalogModuleApi`:

```csharp
Task<MovieSummary?> GetMovieAsync(Guid movieId, CancellationToken ct);
Task<bool> TryReserveCopyAsync(Guid movieId, CancellationToken ct);   // atomic, no overselling
Task ReleaseCopyAsync(Guid movieId, CancellationToken ct);
```

Rentals and Reviews reference `eMovies.Modules.Catalog.Contracts` — never the Catalog
implementation. Cross-module ids (`Rental.MovieId`, `Review.MovieId`) are **logical
references with no foreign key**, which is what keeps the schemas independently
deployable if a module is ever extracted into its own service.

---

## Modules

### Catalog — `/api/movies`, `/api/genres`
Movies, genres (many-to-many), stock levels, slugs, soft deactivation. Stock changes run
as single conditional `UPDATE` statements so two concurrent rentals cannot oversell the
last copy. Eight starter genres are seeded by the initial migration.

### Identity — `/api/profiles`
Local profile for each Keycloak user, provisioned on first call to `GET /api/profiles/me`.
Keycloak remains the system of record for credentials and roles; this module stores store
preferences (display name, language, avatar) and a cached copy of username/email.

### Rentals — `/api/rentals`
Rent, return and cancel. Enforces a per-customer limit on open rentals, prevents renting
the same title twice at once, and charges a late fee past the due date. Reserving a copy
goes through the Catalog contract; if persisting the rental then fails, the copy is
released again as a compensating action.

### Reviews — `/api/reviews`, `/api/movies/{id}/reviews`, `/api/movies/{id}/rating`
Star ratings and written reviews with a moderation workflow.

| Requirement | How it works |
| --- | --- |
| Ratings | `Rating` 1–5 (bounds configurable), backed by a DB check constraint |
| Written reviews | Optional `Headline` + `Body` alongside the rating |
| Average movie rating | `GET /api/movies/{movieId}/rating` — average, count and star distribution, computed from **approved reviews only** |
| Review moderation | `Pending → Approved / Rejected`; queue at `GET /api/reviews/moderation-queue`; rejection requires a note that is shown to the author. Editing a published review sends it back to the queue |
| One review per user per movie | **Unique index** on `(MovieId, UserId)`; a duplicate returns `409 Conflict` rather than relying on a read-then-write check two requests could both pass |

Unapproved reviews are visible only to their author and to moderators.

---

## Authentication (Keycloak)

The API is a **pure resource server**: it validates bearer tokens and never runs a login
flow. Wiring lives in `src/Api/eMovies.Api/Extensions/AuthenticationExtensions.cs` and
`src/Api/eMovies.Api/Infrastructure/`.

- **Token validation** — JWT bearer against the realm's OIDC discovery document at
  `{ServerUrl}/realms/{Realm}/.well-known/openid-configuration`.
- **Role flattening** — Keycloak ships roles as nested JSON (`realm_access.roles` and
  `resource_access.{client}.roles`), which ASP.NET Core does not read natively.
  `KeycloakRolesClaimsTransformation` flattens both into standard role claims, so
  `[Authorize(Roles = …)]` and role-based policies work normally.
- **Secure by default** — a fallback authorization policy protects every endpoint. Every
  controller action requires a signed-in caller; the only anonymous routes are the
  `/health/live` and `/health/ready` probes used by container orchestration.
- **Swagger** — signs in with authorization code + PKCE as its own public client.

**Two URLs, on purpose.** Keycloak stamps whichever host was used into a token's `iss`
claim, so a containerised API needs both:

| Setting | Meaning | Value in Docker |
| --- | --- | --- |
| `Keycloak__ServerUrl` | how the **API** reaches Keycloak (discovery, JWKS) | `http://keycloak:8080` |
| `Keycloak__PublicServerUrl` | how **browsers and clients** reach it | `http://localhost:8080` |

Both are accepted as valid issuers, and the Swagger login redirect always uses the public
one. Running everything on the host, leave `PublicServerUrl` unset and it falls back to
`ServerUrl`. Skipping this is what produces `IDX10205: Issuer validation failed`.

### Realm contents (`keycloak/emovies-realm.json`, imported automatically)

Realm `emovies`, with clients `emovies-api` (confidential, this API), `emovies-swagger`
(public, Swagger UI) and `emovies-spa` (public, for a front-end).

| Realm role | Grants |
| --- | --- |
| `emovies-admin` | Everything, including user administration |
| `emovies-staff` | Catalog management, all rentals, review moderation |
| `emovies-member` | Rent movies, write reviews, manage own profile (default for new sign-ups) |

Demo users — all with password `Password123!`:
`admin.user`, `staff.user`, `member.user`.

Policies map roles to intent (`src/Shared/eMovies.Shared/Security/Policies.cs`):
`catalog:manage`, `rentals:write`, `rentals:read-all`, `users:manage`, `reviews:write`,
`reviews:moderate`.

> **Audience validation** is on. Keycloak does not put the API in `aud` by default, so
> each client in the realm carries an `oidc-audience-mapper` that adds `emovies-api`.
> If you point this API at a realm you built yourself and start getting 401s, either add
> that mapper or set `Keycloak__ValidateAudience=false`.
>
> Note that a realm import must **not** declare a `clientScopes` array or per-client
> `defaultClientScopes` unless it also redefines the built-ins: doing so replaces
> Keycloak's defaults and silently strips `sub`, `realm_access` and profile claims from
> issued tokens.

---

## AutoMapper

Each module owns a `Profile` (`CatalogMappingProfile`, `RentalsMappingProfile`,
`IdentityMappingProfile`, `ReviewsMappingProfile`). The host builds **one** configuration
by scanning the module assemblies:

```csharp
services.AddAutoMapper(cfg => cfg.AddMaps(moduleAssemblies));
```

List queries use `ProjectTo<T>()` so mapping happens in SQL — only the projected columns
are selected, with no intermediate entity materialisation. Request→entity maps explicitly
ignore server-controlled fields (ids, slugs, stock, moderation state, audit columns) so a
client cannot set them by adding a field to the JSON body.

> **Licensing note:** this uses AutoMapper **16.2.0**, which logs this at every startup:
>
> ```
> warn: LuckyPennySoftware.AutoMapper.License[0]
>       You do not have a valid license key ... allowed for development and testing
>       ... running in production you are required to have a licensed version.
> ```
>
> Versions 15.0+ are commercially licensed (free for individuals and organisations under
> $5M revenue). The last MIT release, 14.0.0, carries a known high-severity advisory
> ([GHSA-rvv3-g6hj-g44x](https://github.com/advisories/GHSA-rvv3-g6hj-g44x)) with no
> patched 14.x, so pinning back is not a safe option. **Decide before you ship**: buy a
> licence, or drop AutoMapper — the profiles are plain classes and each one maps to a
> handful of hand-written extension methods.

---

## Running it

### Everything in Docker

```bash
docker compose up -d --build
```

| Service | URL |
| --- | --- |
| API + Swagger | http://localhost:8081/swagger |
| Keycloak admin | http://localhost:8080 (`admin` / `admin`) |
| Postgres | `localhost:5433` (`emovies` / `emovies`) |

The API container applies all four modules' migrations on startup
(`Database__MigrateOnStartup=true`).

Host ports are set in `.env`. Postgres is published on **5433**, not 5432, because a
natively installed Postgres binds `127.0.0.1:5432` and would otherwise shadow the
container for anything connecting to `localhost`.

### API on the host, infrastructure in Docker

```bash
docker compose up -d postgres keycloak
dotnet run --project src/Api/eMovies.Api
```

Swagger: http://localhost:5080/swagger — click **Authorize** and sign in as one of the
demo users.

### Getting a token from the command line

```bash
curl -s -X POST http://localhost:8080/realms/emovies/protocol/openid-connect/token \
  -d grant_type=password -d client_id=emovies-api \
  -d client_secret=dev-only-api-secret-change-me \
  -d username=member.user -d password='Password123!' | jq -r .access_token
```

---

## Database

Four schemas in one database, one migration history table each:

| Module | Schema | Tables |
| --- | --- | --- |
| Catalog | `catalog` | `movies`, `genres`, `movie_genres` |
| Identity | `identity` | `user_profiles` |
| Rentals | `rentals` | `rentals` |
| Reviews | `reviews` | `reviews` |

Conventions applied across modules: UUIDv7 primary keys (index-friendly inserts),
Postgres `xmin` as the optimistic concurrency token, enums stored as text, and
`CreatedAtUtc` / `CreatedBy` / `UpdatedAtUtc` / `UpdatedBy` filled in automatically by
`AuditableEntityInterceptor` from the Keycloak subject.

---

## Making database changes (migrations)

- [The one rule](#the-one-rule) — one migration, one module
- [Command reference](#which-project-and-context-to-use)
- [**The steps**](#the-steps) — the eight-step procedure for any schema change
- [Worked example: a nullable string](#worked-example-adding-a-trailer-url-to-a-movie) (`TrailerUrl`)
- [**Worked example: a boolean flag**](#worked-example-adding-a-boolean-flag) (`IsFeatured`) — covers backfilling existing rows
- [Undoing a migration](#undoing-a-migration) · [Inspecting state](#inspecting-state) · [Per environment](#applying-migrations-in-each-environment) · [Seed data](#seed-data)

### The one rule

**Every migration belongs to exactly one module.** There is no solution-wide migration and
no shared `DbContext`. A schema change means picking the module that owns the table and
running `dotnet ef` against *that* project, always passing `--context`. Migrations land in
that module's `Persistence/Migrations/` folder and are tracked in that module's own
`__ef_migrations_history` table.

If a change seems to need two modules' tables at once, that is a design signal: either it
belongs in one module, or the modules should exchange data through a published contract.

### Prerequisites

```bash
dotnet tool install --global dotnet-ef
```

Each module ships an `IDesignTimeDbContextFactory`, so `dotnet ef` never has to boot the
API host. The factory defaults to the local compose database and can be pointed elsewhere:

```bash
export ConnectionStrings__Postgres="Host=localhost;Port=5433;Database=emovies;Username=emovies;Password=emovies"
```

### Which project and context to use

| Module | `--project` | `--context` |
| --- | --- | --- |
| Catalog | `src/Modules/Catalog/eMovies.Modules.Catalog` | `CatalogDbContext` |
| Identity | `src/Modules/Identity/eMovies.Modules.Identity` | `IdentityDbContext` |
| Rentals | `src/Modules/Rentals/eMovies.Modules.Rentals` | `RentalsDbContext` |
| Reviews | `src/Modules/Reviews/eMovies.Modules.Reviews` | `ReviewsDbContext` |

Set these once per shell and the commands below stay short:

```bash
export M=src/Modules/Catalog/eMovies.Modules.Catalog
export C=CatalogDbContext
```

| Task | Command |
| --- | --- |
| Create a migration | `dotnet ef migrations add <Name> --project $M --context $C --output-dir Persistence/Migrations` |
| Apply to the database | `dotnet ef database update --project $M --context $C` |
| List them | `dotnet ef migrations list --project $M --context $C` |
| Roll back to a migration | `dotnet ef database update <Name> --project $M --context $C` |
| Delete the last one | `dotnet ef migrations remove --project $M --context $C` |
| Generate deploy SQL | `dotnet ef migrations script --idempotent --project $M --context $C -o catalog.sql` |

### The steps

Every schema change follows the same eight steps. Steps 3–6 are the `dotnet ef` part; the
rest is ordinary code.

**1. Decide which module owns the table.** Movies and genres → Catalog. Rentals → Rentals.
Reviews → Reviews. Profiles → Identity. This choice decides the project, the context and
the schema for every command that follows.

**2. Edit the model** in that module's `Models/` folder — add, change or remove the
property on the entity class.

**3. Update the EF configuration** in that module's `Persistence/Configurations/`. Set
lengths, precision, indexes and constraints here rather than relying on annotations alone,
so the whole table shape reads in one file.

**4. Scaffold the migration.** Substitute the project and context from the table above:

```bash
dotnet ef migrations add <DescriptiveName> --project src/Modules/<Module>/eMovies.Modules.<Module> --context <Module>DbContext --output-dir Persistence/Migrations
```

Name it after the change (`AddMovieTrailerUrl`, `MakeReviewBodyRequired`), not after the
ticket number — this name shows up in the history table forever.

**5. Read the generated migration before applying it.** This is the step people skip and
regret. EF infers intent from a model diff, so a renamed property looks identical to
"drop the old column, add a new one" — which silently discards every row's data. If the
generated `Up` drops something you meant to keep, fix it by hand (`migrationBuilder.RenameColumn`)
or delete the migration and adjust the model.

**6. Apply it to your local database:**

```bash
dotnet ef database update --project src/Modules/<Module>/eMovies.Modules.<Module> --context <Module>DbContext
```

**7. Verify against the database**, not just the command output:

```bash
PGPASSWORD=emovies psql -h localhost -p 5433 -U emovies -d emovies -c '\d catalog.movies'
```

**8. Surface the change through the API** — update the module's DTOs and, if the property
name changed, its AutoMapper profile. AutoMapper maps same-named members automatically, so
a straight addition usually needs no profile edit.

Then commit **both** the migration files and the updated `*DbContextModelSnapshot.cs`. The
snapshot is how EF computes the next diff; leaving it out makes the following migration
wrong for everyone else.

> Running the API in Development applies pending migrations at startup
> (`Database__MigrateOnStartup=true`), so step 6 is optional locally — but run it anyway,
> because that is where you find out the migration fails before the app tries it.

### Worked example: adding a trailer URL to a movie

A movie is a Catalog concept, so this is a Catalog migration.

**1. Change the model** — `src/Modules/Catalog/eMovies.Modules.Catalog/Models/Movie.cs`:

```csharp
[MaxLength(500)]
public string? PosterUrl { get; set; }

[MaxLength(500)]
public string? TrailerUrl { get; set; }   // new
```

**2. Update the EF configuration** — `Persistence/Configurations/MovieConfiguration.cs`.
Data annotations alone would work here, but this project keeps column facts in the
configuration class so the whole table shape reads in one place:

```csharp
builder.Property(m => m.TrailerUrl).HasMaxLength(500);
```

**3. Scaffold the migration:**

```bash
dotnet ef migrations add AddMovieTrailerUrl --project src/Modules/Catalog/eMovies.Modules.Catalog --context CatalogDbContext --output-dir Persistence/Migrations
```

**4. Read the generated file before applying it.** EF is guessing at intent, and this is
where you catch a rename that it interpreted as a drop-and-add (which silently discards
data). The generated `Up` should be:

```csharp
migrationBuilder.AddColumn<string>(
    name: "TrailerUrl",
    schema: "catalog",          // the module's own schema
    table: "movies",
    type: "character varying(500)",
    maxLength: 500,
    nullable: true);
```

**5. Apply it:**

```bash
dotnet ef database update --project src/Modules/Catalog/eMovies.Modules.Catalog --context CatalogDbContext
```

```
Applying migration '20260726012320_AddMovieTrailerUrl'.
Done.
```

**6. Expose it** — add `TrailerUrl` to `MovieDetailDto` and the create/update requests.
AutoMapper maps same-named members automatically, so no profile change is needed; the DTO
records are the only other edit.

Only the `catalog` schema was touched. The other three modules' history tables are
untouched and their migrations remain independently applicable.

### Worked example: adding a boolean flag

Booleans are the more interesting case, because a `bool` is **not nullable** — so every
row that already exists needs a value the moment the column appears.

Say the storefront needs to promote certain titles. Again a Catalog concern.

**1. Add the property** — `Models/Movie.cs`:

```csharp
/// <summary>Promoted on the storefront home page.</summary>
public bool IsFeatured { get; set; }
```

**2. Scaffold:**

```bash
dotnet ef migrations add AddMovieIsFeatured --project src/Modules/Catalog/eMovies.Modules.Catalog --context CatalogDbContext --output-dir Persistence/Migrations
```

**3. Read what EF produced:**

```csharp
migrationBuilder.AddColumn<bool>(
    name: "IsFeatured",
    schema: "catalog",
    table: "movies",
    type: "boolean",
    nullable: false,
    defaultValue: false);   // <- backfills every existing row
```

That `defaultValue: false` is EF solving the not-null problem for you: without it, adding
a non-nullable column to a table with rows would fail outright. It takes the CLR default
(`false`), which is usually what you want — but **not always**, and this is the moment to
decide. If existing titles should start out featured, edit the migration to
`defaultValue: true` before applying. Every current row gets that value once; new rows
follow whatever your C# initialiser says.

**4. Apply and check:**

```bash
dotnet ef database update --project src/Modules/Catalog/eMovies.Modules.Catalog --context CatalogDbContext
```

```bash
PGPASSWORD=emovies psql -h localhost -p 5433 -U emovies -d emovies \
  -c "SELECT column_name, is_nullable, column_default FROM information_schema.columns
      WHERE table_schema='catalog' AND table_name='movies' AND column_name='IsFeatured';"
```

```
 column_name | is_nullable | column_default
-------------+-------------+----------------
 IsFeatured  | NO          | false
```

Note that Npgsql left a permanent `DEFAULT false` on the column, not just a one-off
backfill. Compare with `IsActive`, which was created as part of the original `CreateTable`
and carries no database default at all — its `= true` initialiser lives only in C#.

**5. Surface it** — add `IsFeatured` to `MovieDto` / `MovieDetailDto` and the create and
update requests, and add a filter to `MovieQuery` if the storefront needs one. AutoMapper
picks the property up by name with no profile change.

#### If you later declare the default explicitly

Adding `builder.Property(m => m.IsFeatured).HasDefaultValue(false);` to
`MovieConfiguration` generates **another** migration, even though the database column
already reads `DEFAULT false`:

```csharp
migrationBuilder.AlterColumn<bool>(
    name: "IsFeatured", schema: "catalog", table: "movies",
    type: "boolean", nullable: false, defaultValue: false,
    oldClrType: typeof(bool), oldType: "boolean");
```

This surprises people, and it explains a lot of "why is EF generating an empty migration"
confusion: **`dotnet ef` diffs your model against `CatalogDbContextModelSnapshot.cs`, never
against the live database.** The snapshot did not previously record a declared default, so
declaring one is a model change and gets a migration — regardless of what Postgres already
looks like. It is also why the snapshot must be committed alongside every migration.

### Undoing a migration

If it has **not** been applied anywhere, just delete it:

```bash
dotnet ef migrations remove --project src/Modules/Catalog/eMovies.Modules.Catalog --context CatalogDbContext
```

If it **has** been applied, roll the database back to the previous migration first,
otherwise `remove` refuses to run and your snapshot drifts from the database:

```bash
dotnet ef database update InitialCreate --project src/Modules/Catalog/eMovies.Modules.Catalog --context CatalogDbContext
dotnet ef migrations remove   --project src/Modules/Catalog/eMovies.Modules.Catalog --context CatalogDbContext
```

Once a migration has shipped to an environment you do not control, do not remove it —
write a new migration that corrects it.

### Inspecting state

```bash
dotnet ef migrations list --project src/Modules/Catalog/eMovies.Modules.Catalog --context CatalogDbContext
```

Or straight from the database:

```sql
SELECT * FROM catalog."__ef_migrations_history";
```

### Applying migrations in each environment

| Environment | How |
| --- | --- |
| Local / Docker | `Database__MigrateOnStartup=true` runs every module's migrations at boot (`ModuleExtensions.MigrateModulesAsync`) |
| CI / production | Generate SQL per module and apply it as a deliberate deploy step |

Migrating on startup is convenient but races when several instances start at once and
gives you no chance to review the SQL. For production, script it instead — `--idempotent`
makes the output safe to run against a database at any migration level:

```bash
dotnet ef migrations script --idempotent --project src/Modules/Catalog/eMovies.Modules.Catalog --context CatalogDbContext --output catalog.sql
```

Repeat per module, then apply the scripts in the same order as `ModuleExtensions.Modules`.

### Seed data

Reference data is seeded through `HasData` in the EF configuration, so it travels with the
migration (see the eight starter genres in `GenreConfiguration.SeedStarterGenres`). Ids and
timestamps there are **hard-coded on purpose** — a `Guid.NewGuid()` or `DateTimeOffset.UtcNow`
in seed data makes EF detect a change on every scaffold and generate a pointless migration
each time.

---

## Adding a new module

1. Create `src/Modules/<Name>/eMovies.Modules.<Name>/` with `Models/`, `Dtos/`,
   `Controllers/`, `Services/`, `Mapping/`, `Persistence/`.
2. Implement `IModule`: register the `DbContext` (own schema + history table), services
   and options.
3. Add the project reference to `eMovies.Api.csproj` and one line to
   `ModuleExtensions.Modules`.
4. If other modules need its data, publish an `…​.Contracts` assembly — never a direct
   project reference to the implementation.

---

## Operational endpoints

| Endpoint | Purpose |
| --- | --- |
| `GET /health/live` | Process is up |
| `GET /health/ready` | All four module databases reachable |

Errors are returned as RFC 7807 problem details; domain exceptions map to deliberate
status codes (404 / 409 / 403 / 400) and anything unexpected becomes a 500 with no
internal detail leaked.
