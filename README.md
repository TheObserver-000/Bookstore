# Bookstore

Persian online bookstore built as a simple layered .NET modular monolith with a Vanilla JS RTL frontend. Intermediate-level project focused on clean, verifiable, sequential implementation.

## Stack

- **Backend:** ASP.NET Core Web API, C# on `.NET 10` (verified SDK `10.0.405`, runtime `10.0.16`), EF Core `10.0.16`, ASP.NET Core Identity, REST `/api/v1`, Swagger/OpenAPI (`Swashbuckle.AspNetCore` `11.0.1`), `ILogger`, xUnit `2.9.3`.
- **Database:** SQLite (development) via `Microsoft.EntityFrameworkCore.Sqlite` `10.0.16` and MySQL 8+ (production) via `MySql.EntityFrameworkCore` `10.0.12`, switchable via `Database:Provider`; separate provider migration sets in Infrastructure.
- **Frontend:** HTML5, CSS3, Vanilla JavaScript ES Modules, Vite `8.4.6`, Bootstrap `5.3.9` (RTL), Bootstrap Icons `1.13.2`, Vazirmatn `33.0.3`; fully Persian and RTL.
- **Tools:** `.NET` SDK `10.0.405`, Node.js `24.19.0`, npm `11.17.0`, `dotnet-ef` `10.0.11`, Git; cover images stored locally under `App_Data/covers` (served at `/uploads/covers`).

## Structure

```text
Bookstore.sln
src/Bookstore.Api, Bookstore.Application, Bookstore.Domain, Bookstore.Infrastructure
client/                    # Vite RTL SPA
tests/Bookstore.UnitTests, Bookstore.IntegrationTests
docs/                      # analysis, architecture, database, API, plan, decisions, deployment
```

## Quick Start (planned; verify exact commands/versions in docs after Phase 1/10)

```powershell
dotnet restore Bookstore.sln
dotnet build Bookstore.sln
dotnet ef database update --project src/Bookstore.Infrastructure --startup-project src/Bookstore.Api --context SqliteBookstoreDbContext
dotnet user-secrets --project src/Bookstore.Api set "Admin:Email" "admin@example.com"
dotnet user-secrets --project src/Bookstore.Api set "Admin:Password" "<strong-password>"
dotnet run --project src/Bookstore.Api

cd client
npm install
npm run dev
```

API: `http://localhost:5117` (HTTPS `https://localhost:7002`); client: `http://localhost:5173` with Vite proxy for `/api` and `/uploads`.

## Features

Public catalog/search/filter/pagination/details; cookie authentication with CSRF and roles; admin book/category/inventory/optional-cover management; database cart with backend pricing; transactional checkout with order snapshots; customer order viewing and Pending cancellation; admin order management with status transitions/history/restock; simple admin dashboard; Persian RTL responsive UI.

## Documentation

- [Project Analysis](docs/project-analysis.md)
- [Architecture](docs/architecture.md)
- [Database](docs/database.md)
- [API](docs/api.md)
- [Implementation Plan](docs/implementation-plan.md)
- [Technical Decisions](docs/technical-decisions.md)
- [Deployment and Setup](docs/deployment.md)

## Tests

```powershell
dotnet test Bookstore.sln
```

MySQL verification uses environment-gated integration tests against a real MySQL instance (see `docs/deployment.md`). Default suite uses temp-file SQLite databases.

## Security Notes

Never commit secrets, connection strings with passwords, or admin credentials; use user-secrets/environment variables. Production requires HTTPS, secure cookies, HSTS, and `Database__Provider=MySql`.
