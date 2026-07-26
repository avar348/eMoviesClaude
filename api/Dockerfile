# Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so the layer caches until a project file actually changes.
COPY Directory.Build.props Directory.Packages.props eMovies.slnx ./
COPY src/Shared/eMovies.Shared/*.csproj src/Shared/eMovies.Shared/
COPY src/Modules/Catalog/eMovies.Modules.Catalog.Contracts/*.csproj src/Modules/Catalog/eMovies.Modules.Catalog.Contracts/
COPY src/Modules/Catalog/eMovies.Modules.Catalog/*.csproj src/Modules/Catalog/eMovies.Modules.Catalog/
COPY src/Modules/Identity/eMovies.Modules.Identity/*.csproj src/Modules/Identity/eMovies.Modules.Identity/
COPY src/Modules/Rentals/eMovies.Modules.Rentals/*.csproj src/Modules/Rentals/eMovies.Modules.Rentals/
COPY src/Modules/Reviews/eMovies.Modules.Reviews/*.csproj src/Modules/Reviews/eMovies.Modules.Reviews/
COPY src/Api/eMovies.Api/*.csproj src/Api/eMovies.Api/
RUN dotnet restore src/Api/eMovies.Api/eMovies.Api.csproj

COPY . .
RUN dotnet publish src/Api/eMovies.Api/eMovies.Api.csproj -c Release -o /app --no-restore

# Run
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

EXPOSE 8080
USER $APP_UID

ENTRYPOINT ["dotnet", "eMovies.Api.dll"]
