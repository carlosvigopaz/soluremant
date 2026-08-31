# Soluremant

Soluremant is a maintenance and general-services estimating application for a small business in Chorrillos, Lima, Peru. The MVP manages customers, workers, materials, tools, projects, and `Presupuestos` with backend-authoritative cost, overhead, profit, tax, and final-price calculations.

## Stack

- .NET SDK 10.0.302 / ASP.NET Core 10 / EF Core 10.0.11
- PostgreSQL 18
- React 19.2.8, TypeScript 6.0.2, Vite 8.2.2
- MUI 9.4.0, TanStack Query 5.102.8, React Hook Form 7.87.0, Zod 4.5.4
- Keycloak 26.4
- Aspire AppHost
- Docker Compose with nginx and Caddy

Monetary values use `decimal` in the backend and PostgreSQL `numeric(18,4)`. Currency display rounds to 2 decimals using `MidpointRounding.AwayFromZero`. The estimate aggregate snapshots catalog rates when lines are added.

## Quick Start With Aspire

Requirements: .NET 10 SDK, Node.js 22 LTS/current LTS, npm, Docker Desktop running Linux containers.

```powershell
dotnet restore soluremant.slnx
npm ci --prefix src/frontend/soluremant-web
dotnet run --project src/backend/soluremant.AppHost/soluremant.AppHost.csproj
```

Local URLs:

- Frontend: `http://localhost:5173`
- API health: `http://localhost:5000/health` when launched through the documented local URL mapping, or the URL shown by Aspire
- OpenAPI: `/openapi/v1.json` on the API URL
- Keycloak: `http://localhost:8080`
- Aspire Dashboard: shown in the `dotnet run` output

Development mode uses `Authentication:Mode=DevelopmentBypass` for the API and `VITE_AUTH_MODE=development` for the frontend. The Keycloak realm is still provided for real OIDC smoke testing.

## Docker Compose

Local Docker-only stack:

```powershell
copy .env.example .env
docker compose up --build
```

Local URLs:

- Frontend: `http://localhost:5173`
- API: `http://localhost:5000`
- Keycloak: `http://localhost:8080`
- PostgreSQL: `localhost:5432`

## Keycloak Development Users

Realm import: `infrastructure/keycloak/soluremant-realm.json`

Development-only users:

- `admin` / `admin123` with `Administrator`, `Manager`, `Viewer`
- `manager` / `manager123` with `Manager`, `Viewer`
- `viewer` / `viewer123` with `Viewer`

Replace all development passwords before production use.

## Migrations

Migration files live in `src/backend/soluremant.Infrastructure/Persistence/Migrations`.

Create a migration:

```powershell
dotnet ef migrations add Name --project src/backend/soluremant.Infrastructure --startup-project src/backend/soluremant.Api --output-dir Persistence/Migrations
```

Apply migrations through the API startup project:

```powershell
dotnet run --project src/backend/soluremant.Api/soluremant.Api.csproj -- --migrate-only --Database:AutoMigrate=true --Database:SeedDevelopmentData=false
```

Development can auto-migrate and seed. Production should run the migration-only step before starting API instances.

## Testing

```powershell
dotnet restore soluremant.slnx
dotnet build soluremant.slnx --configuration Release
dotnet test soluremant.slnx --configuration Release
npm ci --prefix src/frontend/soluremant-web
npm run lint --prefix src/frontend/soluremant-web
npm run test --prefix src/frontend/soluremant-web
npm run build --prefix src/frontend/soluremant-web
docker compose config
```

The PostgreSQL integration test uses Testcontainers and runs when Docker is available. If Docker is not running, that test is explicitly skipped while API in-memory integration tests still run.

## Production Docker

```powershell
powershell -ExecutionPolicy Bypass -File scripts/render-production-config.ps1
docker build -f src/backend/soluremant.Api/Dockerfile -t soluremant-api:latest .
docker build -f src/frontend/soluremant-web/Dockerfile -t soluremant-web:latest .
docker compose --env-file secrets/oracle-production.env -f docker-compose.production.yml --profile migrate run --rm migrate
docker compose --env-file secrets/oracle-production.env -f docker-compose.production.yml up -d --build
```

Images used are official multi-architecture images suitable for x64 and ARM64, including OCI Ampere A1: `mcr.microsoft.com/dotnet/*:10.0-alpine`, `node:22-alpine`, `nginx:1.29-alpine`, `postgres:18-alpine`, `quay.io/keycloak/keycloak:26.4`, and `caddy:2.10-alpine`.

Production uses one PostgreSQL container with two separate databases: `SOLUREMANT_DB_NAME` for the .NET API and `KEYCLOAK_DB_NAME` for Keycloak. Production Keycloak import uses `secrets/keycloak/soluremant-realm.json`, generated from `infrastructure/keycloak-templates/soluremant-realm.production.template.json`. The `secrets/` directory is ignored by git.

## OCI Always Free Deployment

See `docs/oracle-always-free.md` for the full deployment runbook.

1. Provision an Oracle Cloud Infrastructure Always Free Ampere A1 Linux VM.
2. Open ports `80` and `443`; restrict SSH.
3. Install Docker Engine and the Compose plugin.
4. Clone this repository or copy built images.
5. Create `secrets/oracle-production.env` and set strong production values.
6. Render `secrets/keycloak/soluremant-realm.json` with `scripts/render-production-config.ps1`.
7. Point DNS for `APP_DOMAIN`, `API_DOMAIN`, and `AUTH_DOMAIN` to the VM.
8. Run `docker compose --env-file secrets/oracle-production.env -f docker-compose.production.yml --profile migrate run --rm migrate`.
9. Run `docker compose --env-file secrets/oracle-production.env -f docker-compose.production.yml up -d --build`.
10. Confirm Caddy obtains certificates and the API `/health` endpoint responds.

DNS records and OCI account provisioning require your cloud/DNS credentials.

## Environment Variables

- `POSTGRES_ADMIN_USER`, `POSTGRES_ADMIN_PASSWORD`
- `SOLUREMANT_DB_NAME`, `SOLUREMANT_DB_USERNAME`, `SOLUREMANT_DB_PASSWORD`
- `KEYCLOAK_DB_NAME`, `KEYCLOAK_DB_USERNAME`, `KEYCLOAK_DB_PASSWORD`
- `KEYCLOAK_ADMIN`, `KEYCLOAK_ADMIN_PASSWORD`
- `APP_DOMAIN`, `API_DOMAIN`, `AUTH_DOMAIN`
- `Authentication__Authority`, `Authentication__Audience`
- `ConnectionStrings__DefaultConnection`
- `Database__AutoMigrate`, `Database__SeedDevelopmentData`
- `Cors__AllowedOrigins__0`
- Frontend build args: `VITE_API_BASE_URL`, `VITE_AUTH_MODE`, `VITE_KEYCLOAK_URL`, `VITE_KEYCLOAK_REALM`, `VITE_KEYCLOAK_CLIENT_ID`

## Security Notes

The backend enforces role policies. Viewer can read; Manager and Administrator can write; only Administrator can change application settings. Frontend controls are convenience only. Production must use HTTPS, strong secrets, production Keycloak hostnames, restrictive CORS, and no development bypass mode.

Keycloak documentation:

- `docs/keycloak-primer.md`
- `docs/keycloak-development-production.md`

## Alternative Hosting Later

The architecture can be split later without changing Domain/Application code: React can move to static hosting, PostgreSQL can become a managed database, the API can run in any container host, and Keycloak can be externally hosted. The current repository keeps the deployment provider-agnostic.
