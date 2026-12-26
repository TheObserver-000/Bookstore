# Technical Decisions — Bookstore

| Area | Decision | Rationale / Trade-off |
|---|---|---|
| Target framework | `net10.0`, matching baseline `Bookstore.csproj`; Phase 1 verifies installed SDK and stable package versions | Avoid unverified version guesses. If EF Core 10-compatible stable MySQL provider is unavailable, stop and document the verified latest stable supported combination across `.NET`/EF/provider before continuing; never use prerelease packages. |
| Backend architecture | Layered Modular Monolith, 4 projects | Matches requirements, simple dependency direction, easy for one agent. |
| Application data access | EF Core LINQ via `IBookstoreDbContext` | No repository/UoW boilerplate; provider-neutral services; still testable via integration tests. |
| Provider switching | `Database:Provider` = `Sqlite` (default) or `MySql`; two derived contexts and migration folders in Infrastructure | Separate migrations without adding projects; one configuration switch, zero business-logic change. Trade-off: two sets of migration files and provider-branched DI. |
| MySQL provider | Prefer `Pomelo.EntityFrameworkCore.MySql` if a stable release supports the chosen EF Core major; otherwise use Oracle `MySql.EntityFrameworkCore` stable release. Phase 1 records the verified package and version. | Both are EF Core MySQL providers; selection is a Phase 1 verification gate, not a reason to introduce abstractions. |
| Authentication | ASP.NET Core Identity (`IdentityDbContext`, `UserManager`, `SignInManager`) with cookie authentication; roles `Customer`, `Admin` | Fixed requirement; no JWT/refresh tokens. Cookie events return 401/403 Problem Details instead of redirects. |
| Password policy | Identity configured: required length 8, digit required, lowercase required, uppercase and non-alphanumeric not required; unique email; default Identity hashing | Reasonable usability without custom password infrastructure. |
| CSRF | ASP.NET Core Antiforgery, cookie + `X-CSRF-TOKEN` header; `GET /api/v1/auth/csrf` issues token; global auto-validation for unsafe HTTP methods; token refreshed after login/logout/register | Works with cookie auth and SPA without hand-rolled tokens. Vite proxy keeps dev same-origin. |
| Dev cross-origin | Vite proxy `/api` and `/uploads` → `http://localhost:5117`; CORS policy for configured `Cors:AllowedOrigins` (default `http://localhost:5173`) with credentials as a controlled fallback | Avoids SameSite=None Secure cookie requirements in local HTTP dev; production is same-origin. |
| Cookies | HttpOnly, SameSite=Lax, SecurePolicy `Always` in production / `SameAsRequest` in development; HSTS + HTTPS redirection in production | Essential cookie security without custom token scheme. |
| Rate limiting | Built-in ASP.NET Core rate limiter, fixed window per IP on login/register (default 10/min), configurable; 429 Problem Details | No external dependency; tests override limit. |
| Money | `decimal`, EF precision `(18,2)`, unit Toman everywhere; no float/double; UI formats via `fa-IR` | Matches requirement; no multi-currency or money value objects. |
| Timestamps | Store UTC `DateTime`; API returns ISO UTC; client formats Persian calendar | Consistent across SQLite/MySQL and time zones. |
| Order status | Stored as string via EF conversion, max length 20; enum `OrderStatus`; transitions in Domain `OrderStatusRules` | Requirement; readable data; single rule source. |
| Inventory consistency | Transactions + `ExecuteUpdateAsync` with predicates `StockQuantity >= qty` (decrement) and `Order.Status == expected` (transitions), checking affected rows | Prevents negative stock and double-restore without provider-specific rowversion. MySQL InnoDB and SQLite transactions supported. |
| History | Initial `null → Pending` row at order creation; every later accepted transition inserts `OrderStatusHistory` in the same transaction | Full status audit within scope. |
| Deactivation | `IsActive` flags on Book/Category; no delete endpoints; deactivated books/categories hidden publicly; categories flat; `CategoryId` required | Preserves order history and avoids dangling references. |
| Cover storage | Local filesystem `Storage:CoversPath` default `App_Data/covers`; URL `/uploads/covers/{guid}.{ext}`; max 2 MB; JPEG/PNG/WebP with extension, content-type, and basic magic-byte check; replace removes old file after successful save; DELETE cover supported | Simple, no media subsystem; outside `wwwroot` so builds do not wipe uploads. |
| Error handling | Problem Details (`application/problem+json`); DataAnnotations → 400 ValidationProblemDetails; typed app exceptions → 400/404/409; unexpected → 500 generic; no stack traces in production | Standard API behavior with minimal custom code. |
| Logging | Built-in `ILogger<T>` (console); no Serilog | Meets requirement with zero extra dependency. Log startup/shutdown, failed login, order create, status change, exceptions, DB errors; never passwords/tokens/CSRF. |
| Frontend | Vite + Vanilla JS ES modules SPA, History API router, Bootstrap 5 RTL, Bootstrap Icons, Vazirmatn via npm; Vite build `outDir ../src/Bookstore.Api/wwwroot` with `emptyOutDir` | No framework; SPA fallback in ASP.NET Core. Covers outside `wwwroot` stay safe. |
| Frontend state | Module-level auth state + per-page DOM rendering; no store library | Small scope; easy debugging. |
| Testing | xUnit domain unit tests; integration via `WebApplicationFactory<Program>` with temp-file SQLite and real migrations; MySQL verification gated by env vars against a real instance | Fast default suite; real provider verification. No mocking framework needed. |
| Swagger | Swashbuckle/OpenAPI in Development (or `Swagger:Enabled=true`), cookie + CSRF documented | Requirement; package version verified Phase 1. |
| Admin bootstrap | Seeder creates roles; if `Admin:Email` and `Admin:Password` configured, creates admin if absent; sample catalog seeded only in Development when `SeedData:Enabled=true` | No admin UI; secrets via user-secrets/env. |
| Existing scaffold | Delete root Web project files after new solution builds | Removes duplicate/conflicting project. |
| Explicit non-features | No email confirmation, password reset, lockout, user admin, payment, address, notifications, reviews, wishlist, discounts, etc. | Scope control. |

## Explicit Trade-offs and Limitations

- Cover storage is local-disk only and assumes a single application instance; not suitable for shared multi-node storage (out of scope).
- No automatic migrations in Production by default; operators run CLI migration (configurable startup migration exists for Development/tests).
- SQLite is development/test only; MySQL is the production target.
- Conditional inventory updates protect against overselling; SQLite may surface busy/locking errors under heavy parallel writes, which map to a conflict/500 and can be retried by the user. Integration tests cover the guarded logic; MySQL concurrency is verified in Phase 9.
- No refresh tokens/JWT; browser sessions rely on Identity cookie lifetime (persistent only when "remember me" is chosen).
- Order contact/shipping/payment data is intentionally absent (simplified checkout).
- The documentation in the plan states package families (`10.0.x`) rather than exact patch versions; Phase 1 records exact verified versions in this file and `README.md`.

## Phase 1 Verified Toolchain and Package Versions

Verified on 2026-12-26 against NuGet.org and the local toolchain:

| Component | Verified Version | Notes |
|---|---|---|
| .NET SDK | `10.0.405` | Additional SDKs installed; latest selected for `net10.0` |
| .NET / ASP.NET Core runtime | `10.0.16` | Host and shared framework |
| Node.js / npm | `24.19.0` / `11.17.0` | Vite 8 requires Node 20.19+ or 22.12+; Node 24 satisfies |
| `dotnet-ef` | `10.0.11` | Global tool already installed; compatible with EF Core 10 |
| `Microsoft.EntityFrameworkCore` | `10.0.16` | Used in Application and Infrastructure |
| `Microsoft.EntityFrameworkCore.Sqlite` | `10.0.16` | SQLite provider |
| `Microsoft.EntityFrameworkCore.Design` | `10.0.16` | Api startup project, `PrivateAssets=all` |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | `10.0.16` | Identity persistence |
| `Microsoft.Extensions.Logging.Abstractions` | `10.0.16` | Application logging abstraction |
| `MySql.EntityFrameworkCore` (Oracle) | `10.0.12` | **Selected MySQL provider.** Latest stable Pomelo `Pomelo.EntityFrameworkCore.MySql` is `9.0.0` (targets EF Core 9/net8 only), so it cannot be used with EF Core 10. Oracle provider `10.0.12` targets net10.0 and requires EF Core `10.0.12` minimum, satisfied by `10.0.16`; no prerelease packages used. |
| `MySql.Data` | `26.10.0` | Transitive dependency of Oracle MySQL provider |
| `Swashbuckle.AspNetCore` | `11.0.1` | Supports `net10.0` and `net11.0` |
| `xunit` | `2.9.3` | Unit and integration tests |
| `xunit.runner.visualstudio` | `4.0.2` | Supports xUnit v2 and net8+ |
| `Microsoft.NET.Test.Sdk` | `18.13.0` | Test host |
| `Microsoft.AspNetCore.Mvc.Testing` | `10.0.16` | Integration test host |
| `vite` | `8.4.6` | Frontend dev server and build |
| `bootstrap` | `5.3.9` | Bootstrap RTL CSS + JS bundle |
| `bootstrap-icons` | `1.13.2` | Icon font |
| `vazirmatn` | `33.0.3` | Persian variable font |

Phase 1 verification gate result: a stable EF Core 10-compatible MySQL provider is available (`MySql.EntityFrameworkCore` `10.0.12`), so implementation may proceed to Phase 2.

## Phase 2 Additions

| Component | Verified Version | Notes |
|---|---|---|
| `Microsoft.Extensions.Hosting.Abstractions` | `10.0.16` | `IHostedService`/`IHostEnvironment` for `DatabaseInitializer` in Infrastructure |

- Identity string key/FK columns are capped at 255 characters to keep `utf8mb4` composite indexes under MySQL's 3072-byte limit (`AspNetUserRoles` PK).
- Both provider migration sets were generated from the same shared EF configurations with explicit `--context`; MySQL migration application against a real instance remains a Phase 9 gate.

## Phase 3 Additions

- Infrastructure references the `Microsoft.AspNetCore.App` shared framework (`FrameworkReference`) so `SignInManager` and Identity cookie infrastructure are available; the explicit `Microsoft.Extensions.Hosting.Abstractions` package was removed as redundant under that framework reference.
- Identity options: password length ≥ 8 with digit and lowercase required, uppercase and non-alphanumeric not required, unique email; roles `Customer` and `Admin` seeded before admin creation; registration always assigns `Customer`.
- Authentication cookie: `HttpOnly`, `SameSite=Lax`, `SecurePolicy=SameAsRequest` in Development and `Always` otherwise, 14-day sliding expiry, persistent only when `rememberMe` is requested; cookie events return 401/403 Problem Details instead of redirects.
- Antiforgery: cookie `Bookstore.Antiforgery` (`HttpOnly`, `SameSite=Lax`, secure outside Development), header `X-CSRF-TOKEN`; global authorization filter validates all non-safe methods (GET/HEAD/OPTIONS/TRACE exempt) and returns 400 Problem Details; `GET /api/v1/auth/csrf` issues tokens via `GetAndStoreTokens`; tokens are identity-bound and refreshed after login/register/logout.
- Rate limiting: named policy `auth` (fixed window per IP, `RateLimiting:Auth:PermitLimit`/`WindowSeconds`, default 10/60) applied to login and register; rejections return 429 Problem Details with `Retry-After` when available.
- CORS: named policy `Frontend` from `Cors:AllowedOrigins` with credentials and allowed headers `Content-Type`, `X-CSRF-TOKEN`; Vite proxy remains the primary development path.
- Error baseline: typed application exceptions (`ValidationException`, `UnauthorizedException`, `NotFoundException`, `ConflictException`) map to Problem Details; unexpected exceptions return a generic 500 Problem Details and are logged with trace ID, never including passwords or tokens.

## Phase 4 Additions

- Catalog services live in Application (`BookService`, `CategoryService`) and use `IBookstoreDbContext` with manual DTO mapping; public queries require `Book.IsActive && Category.IsActive`; public details return 404 for missing/inactive books or inactive categories; admin book listings default to active books and include inactive records when `includeInactive=true`; admin book details and admin category lists always include inactive records. Stable ordering is newest first (`CreatedAtUtc` descending) then `Id`; category names are trimmed and checked for case-insensitive uniqueness before saving (DB unique violations map to 409).
- Request validation combines DataAnnotations with `BookValidators`/`CategoryValidators`: trimmed title/author/description/category lengths, price `> 0` and within `decimal(18,2)` precision, non-negative stock, page defaults 1/12 with max 50, search trimmed max 100, category filter `> 0`.
- Cover storage: `IBookCoverStorage` implemented by `LocalBookCoverStorage` using `Storage:CoversPath` (relative paths resolved from the content root); GUID filenames; non-empty files up to 2 MB with matching extension, content type, and magic bytes for JPEG/PNG/WebP; returns `/uploads/covers/{file}`. Uploads save the file first then update the DB, cleaning up the new file if DB save fails; old files are deleted best-effort after a successful update and missing old files are ignored.
- Upload serving: a separate `PhysicalFileProvider` maps `/uploads/covers` to `Storage:CoversPath` outside `wwwroot`, with explicit safe content types, `ServeUnknownFileTypes=false`, `nosniff`, and caching; no directory browsing.
- Admin probe placeholder removed; authorization integration tests target the real admin catalog endpoints.

## UI Design Direction — Bookstore

Single source of truth for the Phase 8 frontend look and feel. The design tokens live in `client/src/css/main.css` and apply to every customer and admin page; no raw hex values are used outside the token block.

| Token | Value | Usage |
|---|---|---|
| Cream | `#F6F2EA` | Page background (`--bs-body-bg`) |
| Surface | `#FFFFFF` | Cards, tables, forms, header/footer |
| Primary | `#293D33` | Primary actions (forest green), links, focus ring |
| Accent (clay) | `#B98255` | Icons, borders, highlights, secondary treatments |
| Text | `#292B28` | Body text (`--bs-body-color`) |
| Sand | `#E9E1D4` | Borders, secondary backgrounds, muted surfaces |

- **Typography:** Vazirmatn variable font (`--bs-font-sans-serif`); RTL (`dir="rtl"`, `lang="fa"`) is mandatory for every page.
- **Radius:** `--radius-sm: 10px`, `--radius-md: 12px`, `--radius-lg: 14px`.
- **Shadows:** one subtle elevation shadow; no heavy or layered shadows, no gradients.
- **Icons:** Bootstrap Icons only.
- **Primary actions:** forest green buttons with light text. Clay is only for accents, icons, borders, and highlights — never behind small text (insufficient contrast).
- **Semantic states:** alerts/badges derive from the palette plus muted success/danger/warning tints; no bright bootstrap blues.
- **Admin:** same palette, typography, radius, and components as the storefront, with denser tables/forms and less decorative whitespace.
- **Motion:** minimal, and respect `prefers-reduced-motion`.

This section is referenced by Phase 8 (layout, styling, and manual browser verification tasks) in `docs/implementation-plan.md`.
