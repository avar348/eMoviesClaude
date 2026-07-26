using eMovies.Api.Extensions;
using eMovies.Api.Infrastructure;
using eMovies.Modules.Catalog.Persistence;
using eMovies.Modules.Identity.Persistence;
using eMovies.Modules.Rentals.Persistence;
using eMovies.Modules.Reviews.Persistence;
using eMovies.Shared.Abstractions;
using eMovies.Shared.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// Cross-cutting services shared by every module
// ---------------------------------------------------------------------------
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<AuditableEntityInterceptor>();

builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddKeycloakAuthentication(builder.Configuration);

// ---------------------------------------------------------------------------
// Modules: each registers its own DbContext, services, controllers and mappings
// ---------------------------------------------------------------------------
builder.Services.AddModules(builder.Configuration);

builder.Services.Configure<ApiBehaviorOptions>(options =>
    options.SuppressMapClientErrors = false);

builder.Services.AddOpenApiWithKeycloak(builder.Configuration);

builder.Services.AddHealthChecks()
    .AddDbContextCheck<CatalogDbContext>("catalog-db", tags: ["ready"])
    .AddDbContextCheck<IdentityDbContext>("identity-db", tags: ["ready"])
    .AddDbContextCheck<RentalsDbContext>("rentals-db", tags: ["ready"])
    .AddDbContextCheck<ReviewsDbContext>("reviews-db", tags: ["ready"]);

builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
    .AllowAnyHeader()
    .AllowAnyMethod()));

var app = builder.Build();

// ---------------------------------------------------------------------------
// Pipeline
// ---------------------------------------------------------------------------
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseOpenApiWithKeycloak();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false })
    .AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") })
    .AllowAnonymous();

// Opt-in so a container start can bring the schema up to date; off by default elsewhere.
if (app.Configuration.GetValue("Database:MigrateOnStartup", false))
{
    await app.Services.MigrateModulesAsync();
}

await app.RunAsync();

/// <summary>Exposed so integration tests can spin the host up with <c>WebApplicationFactory</c>.</summary>
public partial class Program;
