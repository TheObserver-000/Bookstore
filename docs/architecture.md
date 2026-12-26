# Architecture — Bookstore

## Selected Architecture

Simple Layered Architecture with a Modular Monolith backend (`Bookstore.Api`, `Bookstore.Application`, `Bookstore.Domain`, `Bookstore.Infrastructure`) and a separate Vanilla JS SPA (`client/`). REST API at `/api/v1`. No additional backend projects.

## Layer Responsibilities

- **Domain:** entities, `OrderStatus`, core rules (`OrderStatusRules`, `PricingRules`, `InventoryRules`). No EF Core, database providers, or ASP.NET Core dependencies.
- **Application:** application services, DTOs/request models, `IBookstoreDbContext`, genuinely necessary interfaces (`IAuthService`, `IBookCoverStorage`), input validation, application workflows. Uses EF Core LINQ directly via the abstraction; no repositories/UoW; no provider branches.
- **Infrastructure:** EF Core DbContext and configurations, SQLite/MySQL contexts and migrations, Identity persistence (`ApplicationUser`), Identity stores, `AuthService` implementation, local cover storage, seeding/initializer, `DependencyInjection.cs`.
- **Api:** thin controllers, API/DI configuration, Identity cookie/CSRF/CORS/rate limiting, middleware/exception handling, Swagger, static files/uploads, SPA fallback, startup.

## Project References and Dependency Rules

- Domain → none.
- Application → Domain, EF Core abstractions, logging abstractions.
- Infrastructure → Application, Domain, EF Core/providers, Identity EF Core.
- Api → Application, Infrastructure.
- UnitTests → Domain, Application. IntegrationTests → Api, Application, Infrastructure, Domain.
- No circular dependencies; Domain never references infrastructure/ASP.NET.

## Data Access and Provider Switching

`IBookstoreDbContext` exposes business `DbSet`s and `SaveChangesAsync` (plus minimal transaction capability). `BookstoreDbContext` base in Infrastructure derives from `IdentityDbContext<ApplicationUser, IdentityRole, string>` and implements the interface. `SqliteBookstoreDbContext` and `MySqlBookstoreDbContext` derive from it solely to keep separate migrations/snapshots (`Data/Migrations/Sqlite`, `Data/Migrations/MySql`). `Database:Provider` selects the context, `IBookstoreDbContext` mapping, and Identity store registration in `DependencyInjection.cs`; invalid values fail fast. Application/domain code contains no provider conditionals.

## Frontend/Backend Communication

- REST JSON under `/api/v1`; cookie authentication with CSRF header `X-CSRF-TOKEN`; token endpoint `/api/v1/auth/csrf`.
- Development: Vite dev server (5173) proxies `/api` and `/uploads` to API `http://localhost:5117`, keeping browser requests same-origin. CORS is configured for allowed dev origins as a controlled fallback.
- Production: API serves built SPA from `wwwroot` with History API fallback; covers served from `Storage:CoversPath` (default `App_Data/covers`) at `/uploads/covers/*` outside `wwwroot`.
- Response DTOs only; no EF entities exposed.

## Application Structure

```text
Bookstore/
├── Bookstore.sln
├── src/
│   ├── Bookstore.Api/{Controllers,Middleware,Extensions,wwwroot,Properties}
│   ├── Bookstore.Application/{Common,DTOs,Interfaces,Services,Validators}
│   ├── Bookstore.Domain/{Entities,Enums,Rules}
│   └── Bookstore.Infrastructure/{Data/{Configurations,Migrations},Identity,Services}
├── client/{public,src/{assets,css,js/{core,components,pages,admin}},index.html,package.json,vite.config.js}
├── tests/{Bookstore.UnitTests,Bookstore.IntegrationTests}
├── docs/
├── App_Data/ (runtime, gitignored)
├── README.md
└── .gitignore
```

## Frontend Modules

`core/api.js` (fetch, CSRF refresh/retry, errors), `core/auth.js` (session/user/roles), `core/router.js` (History API, guards), `core/format.js` (Toman/Persian dates/labels), `core/ui.js` and components (layout, book card, pagination, states), pages for customer/admin features, `main.js` bootstrap. Vanilla ES modules only; no state library or framework.

## Cross-Cutting Conventions

Thin controllers; async/await; DTO records; DataAnnotations + small business validators; manual mapping; Problem Details errors; typed application exceptions; centralized middleware; UTC timestamps; decimal money; ILogger structured logs without secrets; scope and architecture rules in `project-analysis.md` and `technical-decisions.md`.
