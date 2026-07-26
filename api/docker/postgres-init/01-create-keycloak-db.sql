-- Keycloak keeps its own database on the same server. The application schemas
-- (catalog, identity, rentals, reviews) are created by EF Core migrations.
SELECT 'CREATE DATABASE keycloak OWNER emovies'
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'keycloak')\gexec
