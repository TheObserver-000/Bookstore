# Deployment and Development Setup — Bookstore

## Prerequisites

- .NET SDK matching the verified target (baseline `net10.0`; check `dotnet --info`).
- Node.js LTS + npm.
- MySQL 8+ for production/MySQL verification.
- `dotnet-ef` tool compatible with the verified EF Core version (`dotnet tool install --global dotnet-ef --version <verified>`).
- Git.

## Local Setup

```powershell
dotnet restore Bookstore.sln
dotnet build Bookstore.sln

# Apply SQLite migrations (or start API in Development with ApplyMigrationsOnStartup=true)
dotnet ef database update --project src/Bookstore.Infrastructure --startup-project src/Bookstore.Api --context SqliteBookstoreDbContext

# Admin bootstrap (do not commit secrets)
dotnet user-secrets --project src/Bookstore.Api set "Admin:Email" "admin@example.com"
dotnet user-secrets --project src/Bookstore.Api set "Admin:Password" "<strong-password>"
dotnet user-secrets --project src/Bookstore.Api set "Admin:FullName" "مدیر فروشگاه"

dotnet run --project src/Bookstore.Api          # http://localhost:5117, https://localhost:7002

cd client
npm install
npm run dev                                     # http://localhost:5173, proxies /api and /uploads
```

Default SQLite config: `Database:Provider=Sqlite`, `ConnectionStrings:Sqlite=Data Source=bookstore.dev.db`; Development seeding creates roles, configured admin, and sample catalog when `SeedData:Enabled=true`. Non-secret `appsettings.Development.json` may be committed; secrets use user-secrets/env variables.

## MySQL Configuration

1. Create database/user (example): database `bookstore` with `utf8mb4`, dedicated user with required privileges.
2. Set configuration:
   - Environment: `Database__Provider=MySql`, `ConnectionStrings__MySql=Server=...;Port=3306;Database=bookstore;User=...;Password=...`
   - (Or user-secrets in development; never commit production credentials.)
3. Apply MySQL migrations:

```powershell
$env:Database__Provider = "MySql"
$env:ConnectionStrings__MySql = "Server=localhost;Port=3306;Database=bookstore;User=bookstore;Password=***;"
dotnet ef database update --project src/Bookstore.Infrastructure --startup-project src/Bookstore.Api --context MySqlBookstoreDbContext
```

4. Verify startup and critical workflow; switching back requires only config change. Migration creation commands:

```powershell
dotnet ef migrations add InitialCreate --project src/Bookstore.Infrastructure --startup-project src/Bookstore.Api --context SqliteBookstoreDbContext --output-dir Data/Migrations/Sqlite
dotnet ef migrations add InitialCreate --project src/Bookstore.Infrastructure --startup-project src/Bookstore.Api --context MySqlBookstoreDbContext --output-dir Data/Migrations/MySql
```

## Configuration and Environment Variables

| Setting | Development default | Production |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Development` | `Production` |
| `Database__Provider` | `Sqlite` | `MySql` |
| `ConnectionStrings__Sqlite` | `Data Source=bookstore.dev.db` | unused |
| `ConnectionStrings__MySql` | empty | secret connection string |
| `Database__ApplyMigrationsOnStartup` | `true` | `false` (run CLI before deploy) |
| `SeedData__Enabled` | `true` | `false` |
| `Admin__Email` / `Admin__Password` / `Admin__FullName` | user-secrets | env vars for first-run bootstrap; never commit |
| `Storage__CoversPath` | `App_Data/covers` | absolute writable persistent path |
| `Cors__AllowedOrigins__0` | `http://localhost:5173` | empty/same-origin (or explicit origin) |
| `RateLimiting__Auth__PermitLimit` / `WindowSeconds` | `10` / `60` | as required |
| `Swagger__Enabled` | `true` | `false` |
| `ASPNETCORE_URLS` | launchSettings | e.g. `https://0.0.0.0:5001` behind TLS/reverse proxy |

Production: HTTPS redirection + HSTS, cookies `Secure`, no stack traces in errors, no secrets/logging of passwords/tokens.

## Production Build and Deployment

```powershell
cd client
npm ci
npm run build          # outputs to src/Bookstore.Api/wwwroot (emptyOutDir)
cd ..

dotnet publish src/Bookstore.Api -c Release -o publish
```

- `wwwroot` contains the SPA; API serves static files and falls back to `index.html` for non-API/non-upload client routes; unknown `/api/*` returns Problem Details 404.
- Ensure `Storage__CoversPath` directory exists, is writable, and persists across deployments/backups; it is outside `wwwroot`.
- Run MySQL migrations before starting production (or set startup migration intentionally). Verify `/api/v1/health`, Swagger disabled in Production, login/cookie/CSRF over HTTPS, catalog, cart, checkout, admin status change, upload serve, deep-link refresh.
- Reverse proxy (if used): forward HTTPS headers and configure forwarded headers; keep uploaded covers and DB backed up consistently.

## Backup and Restore

- **SQLite (dev):** stop API before copying `bookstore.dev.db` or use SQLite backup tooling; copy database and `App_Data/covers` together.
- **MySQL (prod):** back up before every migration: `mysqldump --single-transaction --routines --triggers -u <user> -p bookstore > bookstore-YYYYMMDD.sql`; restore into an empty database (`mysql -u <user> -p bookstore < backup.sql`) and verify migrations/status. Do not restore over a live database without maintenance.
- **Covers:** back up/restore the configured `Storage:CoversPath` directory together with the database so cover paths and files stay consistent.

## Verification Checklist

Build succeeds; SQLite and MySQL migrations apply; provider switch works by config; app runs via docs from clean checkout; SPA production build works with deep links; admin seeded; tests pass; no secrets in repo; backup/restore and migration steps verified.
