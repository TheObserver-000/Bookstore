# Bookstore — Implementation-Ready Plan (Revised)

## 1. Purpose, Scope, and Assumptions

Build a Persian online bookstore as a modular-monolith ASP.NET Core Web API plus a separate Vite/Vanilla JavaScript frontend. The implementation must deliver only the required customer, administrator, catalog, cart, order, inventory, authentication, and security behavior.

**Priority:** simplicity, correctness, maintainability, testability, completeness. The project must remain appropriate for an intermediate-level .NET academic assignment.

### In scope

- ASP.NET Core Identity registration, login, logout, `Customer` and `Admin` roles, account information.
- Public catalog: list, details, title search, category filter, pagination, availability.
- Admin book and category management, deactivation, and stock adjustment.
- One optional book cover image per book: admin upload/replace/remove at create/edit time, secure local filesystem storage, customer display with a placeholder, and reference-aware cleanup.
- Canonical Iranian Rial backend money values, with exact client-side Toman display and input conversion.
- Authenticated server-side cart with server-calculated totals.
- Atomic order creation, price snapshots, inventory validation, status history.
- Customer order list/details/cancellation; admin order list/details/status transition.
- SQLite development database and MySQL production database selected by configuration.
- Cookie authentication, CSRF protection, authorization, ownership checks.
- Built-in structured application logging, Problem Details errors, tests, documentation, simple deployment.
- Mandatory Persian-only, RTL customer and admin UI with an audited localization pass (Section 6).

### Out of scope

Payment gateway, reviews/ratings, wishlist, coupons/discounts/taxes/shipping, multi-currency support or exchange-rate conversion, email/SMS, newsletters, recommendations, analytics/reporting, multi-vendor, guest carts, cloud/object image storage, image CDNs, image resizing/transcoding pipelines, multiple images or galleries per book, external cover URLs, book downloads, microservices, message brokers, background jobs, event sourcing, hard deletion of catalog data, email confirmation, and password reset by email.

### Decisions and assumptions

1. The canonical backend currency is the **Iranian Rial (`IRR`)**. Every stored, calculated, and API monetary value is a whole integer number of Rials; any integer Rial amount is valid, including amounts not divisible by 10. Use the Domain `Rial` value type backed by `long` (SQLite `INTEGER`, MySQL `BIGINT`), with checked arithmetic and a JavaScript-safe absolute limit of `9_007_199_254_740_991`. Never use `float`, `double`, or `decimal` for money, and never store or accept Toman on the backend. APIs exchange monetary values only as `{ "amountRial": 12300, "currency": "IRR" }`; never bare integers, Toman amounts, or the unofficial code `IRT`. Clients alone convert Rial to Toman for display and Toman input to Rial before sending requests: Toman is exactly Rial divided by 10, shown with at most one decimal place and never rounded. No tax, discounts, shipping, or exchange-rate conversion.
2. A book belongs to exactly one category; categories are flat.
3. Carts require authentication and are created lazily on first add.
4. A customer can cancel only a `Pending` order. An admin can cancel `Pending` or `Confirmed`. Cancellation restores stock exactly once.
5. Books and categories are deactivated, not hard-deleted. Historical orders remain intact.
6. A book has zero or one cover image, uploaded by an administrator through the book create/edit request. The image file is stored locally; `Books.CoverImagePath` stores only a storage-relative generated key and the API returns a derived root-relative URL. External cover URLs and database image data are not accepted. Details are in Sections 2–5.
7. Order creation is a test checkout: no address or payment data.
8. Authentication uses ASP.NET Core Identity cookie auth, not JWT/refresh tokens. Production serves the built frontend and API from the same ASP.NET Core application. Development uses the Vite `/api` proxy.
9. `OrderStatus` is stored and serialized as a string.
10. Timestamps are UTC and returned as ISO-8601 UTC; the UI formats `fa-IR` dates.
11. Keep the existing `net10.0` target. Verify SDK/tool availability and package compatibility in Phase 1. MySQL 8+ with `utf8mb4` is required for MySQL verification.
12. The initial administrator comes only from operator-supplied configuration; no default credentials.
13. Database migrations live inside `Bookstore.Infrastructure`. Separate migration projects are not created unless a verified technical limitation makes them necessary.
14. The planning documents under `docs/` do not yet exist in this workspace. They are created from this approved plan in Phase 1 and kept current in Phase 10.
15. The customer and admin UI is Persian-only, not bilingual. Technical identifiers, API routes/fields/error codes, database fields, and source names remain English; all user-facing and assistive frontend text is Persian. Every page uses `lang="fa" dir="rtl"`, Bootstrap 5 RTL, bundled Vazirmatn, `fa-IR` numerals, Persian-calendar dates in Tehran time, and exact Iranian Toman display/conversion over canonical Rial API values.

### Current workspace baseline

- Root `Bookstore.csproj` (`net10.0`), `Program.cs`, default appsettings/launch settings: disposable Web template. No money types, prices, orders, persistence, client code, or Toman backend logic exists, so there is no legacy currency data to migrate; establish Rial from the first implementation.
- `.gitignore`: keep useful rules; stop ignoring `appsettings.Development.json` (track only non-secret settings); add ignores for database files, frontend dependencies/build output, generated `wwwroot` assets, runtime uploaded covers under `wwwroot/uploads/`, test output, and local env files. Uploaded images are runtime data and are never committed.
- Replace the root placeholder project with the solution structure below; do not leave two API projects.

---

## 2. Target Structure and Architecture

```text
Bookstore/
├── Bookstore.sln
├── src/
│   ├── Bookstore.Api/
│   │   ├── Controllers/
│   │   ├── ErrorHandling/
│   │   ├── Extensions/
│   │   ├── Serialization/            (global Rial JSON converter)
│   │   ├── wwwroot/                  (generated frontend copy plus ignored uploads/)
│   │   │   └── uploads/books/        (runtime cover files; not committed)
│   │   ├── appsettings.json
│   │   └── Program.cs
│   ├── Bookstore.Application/
│   │   ├── Common/
│   │   ├── DTOs/
│   │   ├── Interfaces/               (IBookstoreDbContext, IAuthService, IBookCoverStorage)
│   │   └── Services/                 (Book, Category, Cart, Order)
│   ├── Bookstore.Domain/
│   │   ├── Entities/
│   │   ├── Enums/
│   │   ├── Rules/
│   │   └── ValueObjects/             (Rial)
│   ├── Bookstore.Infrastructure/
│   │   ├── Data/
│   │   │   ├── BookstoreDbContext.cs
│   │   │   ├── SqliteBookstoreDbContext.cs
│   │   │   ├── MySqlBookstoreDbContext.cs
│   │   │   ├── Configurations/
│   │   │   ├── DesignTime/
│   │   │   └── Migrations/{Sqlite,MySql}/
│   │   ├── Identity/
│   │   ├── Storage/                  (BookCoverStorage, BookCoverStorageOptions)
│   │   ├── Services/                 (IdentityAuthService, initializer)
│   │   └── DependencyInjection.cs
├── client/
│   ├── public/
│   ├── src/
│   │   ├── assets/                   (bundled Persian book-cover placeholder)
│   │   ├── css/
│   │   └── js/{core,components,pages,admin}/
│   ├── *.html                        (multi-page entry points)
│   ├── vite.config.js
│   └── package.json
├── tests/
│   ├── Bookstore.UnitTests/
│   └── Bookstore.IntegrationTests/
├── docs/{project-analysis,architecture,database,api,implementation-plan,technical-decisions,deployment}.md
├── .gitignore
└── README.md
```

Both test projects live under `tests/`; do not create duplicate test projects elsewhere.

### Project references

| Project | References |
|---|---|
| `Bookstore.Domain` | none |
| `Bookstore.Application` | Domain, EF Core abstractions needed for `DbSet`/`DatabaseFacade` |
| `Bookstore.Infrastructure` | Application, Domain |
| `Bookstore.Api` | Application, Infrastructure |
| `Bookstore.UnitTests` | Domain, Application |
| `Bookstore.IntegrationTests` | Api, Infrastructure |

No circular references. Domain must not reference EF Core, ASP.NET Core, Identity, or database providers. Application must not reference Infrastructure or provider packages. The frontend communicates only through HTTP.

### Layer responsibilities

- **Domain:** entities, `Rial` value object, `OrderStatus`, pure rules (valid status transitions, customer cancellation eligibility, quantity/stock invariants, order total calculation, order item snapshots). No persistence, HTTP, filesystem, or image-library concerns, and no Toman conversion.
- **Application:** DTOs (using `Rial` for monetary properties), `IBookstoreDbContext`, `IAuthService`, `IBookCoverStorage`, application services, validation, ownership parameters, transactional order/inventory logic, cover lifecycle orchestration, error contracts. Services query EF Core through `IBookstoreDbContext` and map results to DTOs. `BookService` accepts a content stream and original filename hint, not `IFormFile`.
- **Infrastructure:** Identity-aware `BookstoreDbContext`, provider-specific derived contexts, entity configurations (including `Rial`↔`long` conversion), provider selection, design-time factories, migrations, Identity stores/sign-in adapter, database/role/admin initialization, local cover storage/validation behind `IBookCoverStorage`, and public-URL derivation from configuration.
- **Api:** thin controllers, HTTP mapping, multipart transport binding, global JSON serialization (including the `Rial` envelope converter), model-state Problem Details, authorization policies, cookie/CSRF configuration, centralized error handling, Swagger, static frontend and configured upload serving, startup/DI. Controllers delegate uploads to `BookService`; no storage/path/validation logic and no Toman display logic.

### Book cover storage and lifecycle

- **Scope:** one optional cover per book. Administrators upload/replace/remove it in the same create/edit operation; customers see it on cards, catalog/search/home listings, details, and cart. There is no separate image table, gallery, media module, cloud bucket, CDN, or processing pipeline.
- **Configuration:** `BookCovers:StorageRoot` defaults to `wwwroot/uploads`; `BookCovers:RequestPath` defaults to `/uploads`. Relative roots resolve from the API content root; an absolute root is allowed for persistent production storage. Validate both at startup, create the directory if needed, and fail clearly if the app cannot write to it. The default files live in `src/Bookstore.Api/wwwroot/uploads/books/`.
- **Stored key and URL:** `Books.CoverImagePath` is nullable and holds `books/<32 lowercase hex characters>.<jpg|png|webp>`, relative to `StorageRoot`. The public URL is derived as `{RequestPath}/books/<generated-name>`, default `/uploads/books/<generated-name>`, and exposed only as nullable `coverImageUrl`. Never persist public URLs or expose `CoverImagePath` in API payloads.
- **Abstraction:** `IBookCoverStorage` exposes stream-based save/validate, safe delete, and public-URL mapping; it does not depend on ASP.NET Core. `BookCoverStorage` in Infrastructure implements it with the filesystem, configuration, and a decoder-only image library, and is registered through DI. The API binds the optional multipart part with `IFormFile`, opens its stream, and passes metadata plus that stream and filename hint to `BookService`; it performs no storage/path/image validation itself. `BookService` orchestrates database plus storage.
- **Validation:** exactly one optional file part named `coverImage`; JPEG/JPG, PNG, and WebP only; maximum 5 MiB (`5,242,880` bytes, inclusive). Buffer at most that many bytes, ignoring client length and MIME type. Allow-list the extension case-insensitively, verify the signature, fully decode the same buffered bytes, compare detected format with the extension, and reject empty, corrupt, truncated, mismatched, multi-frame, images over 8,192 px on either side, or images over 40 megapixels. Store `.jpg` for `.jpg`/`.jpeg`; never use the original filename or client MIME type for the stored name or extension. Decoding is validation only—no resizing, conversion, thumbnails, or re-encoding.
- **Safe filenames/paths:** generate 128-bit random names with a cryptographic RNG, write with create-new semantics, and remove partial writes. Deletion accepts only a previously stored generated key, rejects anything outside the exact key shape, canonicalizes below `StorageRoot`, and verifies the result remains inside that root. Never accept a path from a request.
- **Serving:** map only the configured `RequestPath` to the physical storage root with static-file middleware; disable directory browsing and unknown file types, send `X-Content-Type-Options: nosniff`, and never map uploads to an executable handler. Uploaded files remain image bytes and cannot be executed. Development Vite proxies both `/api` and the configured upload path (default `/uploads`).
- **Create:** validate metadata first. If a file exists, validate and store it, then insert the row with the returned key. On database failure, delete the new file only if the database can be queried and confirms no row references it; if confirmation fails, retain it and log a warning.
- **Keep/replace/remove on edit:** omitted file plus `removeCoverImage: false` keeps the cover. A file replaces it: validate/store the new unique file before saving; on database failure remove the new file under the confirmed-unreferenced rule and leave the old row/file intact. After a successful save, delete an old/removed file only if no `Books` row references that key; a cleanup failure is logged and does not undo the successful edit. Removing sets the column to null and saves before deletion. Sending both a file and `removeCoverImage: true` is a validation error.
- **Deletion/deactivation:** deactivation and removal retain/reactivate as above; deactivation keeps the file for reactivation but hides it publicly. There is no hard-delete endpoint. Any future hard deletion must use the same post-commit reference check. API uploads never share keys, but every deletion rechecks all references to protect manually shared keys.
- **Failure/concurrency policy:** no background cleanup job and no cross-filesystem transaction. A crash, failed cleanup, or concurrent successful edit may leave an unreferenced orphan; it is harmless and must never be removed before confirming it is unreferenced. Prefer retaining data over deleting a possibly referenced file.

### Simplified data access

- Do **not** create a generic repository, a repository per entity, or an independent Unit of Work.
- Define `IBookstoreDbContext` in Application exposing only the Domain `DbSet`s, `SaveChangesAsync`, and EF's `Database` facade. Infrastructure's context implements it.
- Application services use EF Core directly for queries, `SaveChangesAsync`, and transactions. Keep EF Core provider-neutral in Application; provider configuration stays in Infrastructure.
- Do not expose `IQueryable` or `DbSet` to controllers. Controllers call services and return DTOs.
- Put transactional order creation/cancellation and atomic stock/status updates in the clearly named `OrderService` (with stock operations alongside order logic). Use `Database.BeginTransactionAsync`, `ExecuteUpdateAsync`, `SaveChangesAsync`, and commit/rollback explicitly.
- If a later operation genuinely becomes hard to maintain, introduce a focused abstraction for that operation only; no broad repository layer is planned.

Authentication uses a narrow infrastructure adapter: Application defines `IAuthService` and auth DTOs; `IdentityAuthService` in Infrastructure implements registration, credential verification, cookie sign-in, sign-out, and account lookup using `UserManager`/`SignInManager`. `ApplicationUser : IdentityUser` lives in Infrastructure/Identity. Domain rows store `UserId`/`ChangedByUserId` without Identity navigation properties; EF maps their FKs to `AspNetUsers`.

### Deployment architecture

```mermaid
flowchart LR
  DevBrowser[Browser - development] -->|Vite /api proxy| API[Bookstore.Api]
  ProdBrowser[Browser - production HTTPS] --> App[Bookstore.Api]
  App -->|static files| WWW[wwwroot - built Vite output]
  App -->|configured upload route| UPL[Cover storage - wwwroot/uploads/books or external persistent directory]
  App --> APP[Application]
  App --> INF[Infrastructure]
  APP --> DOM[Domain]
  INF --> APP
  INF --> DOM
  INF --> DB[(SQLite dev / MySQL prod)]
```

- **Development:** Vite serves pages and proxies `/api` and the configured cover route (default `/uploads`) to the HTTP API profile (`http://localhost:5117`). No CORS is required.
- **Production:** `npm run build` produces `client/dist`; its contents are copied into `src/Bookstore.Api/wwwroot`. The API serves the frontend via `UseDefaultFiles`/`UseStaticFiles`, exposes `/api/v1`, and maps the configured upload request path to the cover storage root. One origin preserves cookie/CSRF behavior and image URLs. Kestrel provides HTTPS directly or an optional host/reverse proxy terminates TLS. No Kubernetes, message broker, or cloud service is required. Docker is optional and not part of the required setup.
- Build artifact `wwwroot` is not committed; generated frontend files are copied before publishing. Runtime files under `wwwroot/uploads/` are ignored, preserved across frontend copy/clean and publish/redeploy, and preferably moved outside the published app with an absolute `BookCovers:StorageRoot` in production.

---

## 3. Database Design

### Conventions

- Identity user/role keys: default Identity `string` IDs. Business entities use `int` identity keys.
- All timestamps: UTC `DateTime`; property names end in `Utc`; normalize to UTC on read/serialize.
- `OrderStatus` persisted as string (max 20) and serialized as string.
- Money fields use the Domain `Rial` value type (whole Rials) mapped by an EF value converter to `long`: SQLite `INTEGER`, MySQL `BIGINT`. Persisted property/column names include the unit (`PriceRial`, `TotalAmountRial`, `UnitPriceRial`). Never store Toman, decimal, or floating-point money, and do not use bare `long` for monetary fields in Domain or DTOs. Validation bounds values (price `0..10_000_000_000` Rials, i.e. up to 1,000,000,000 Toman; stock `0..1_000_000`; stock delta `-1_000_000..1_000_000`) and all calculations use checked integer arithmetic. `Rial` rejects values outside `±9_007_199_254_740_991`; failed overflow or out-of-bound totals must be rejected, never wrapped. This gives identical exact arithmetic on both providers.
- Soft state: `IsActive` on `Book` and `Category`; no hard-delete endpoint.
- Names/limits: Book `Title` 200, `Author` 150, `Description` 2000, `CoverImagePath` 300 nullable; Category `Name` 100, `Description` 500; FullName 100; Email per Identity 256. MySQL uses `utf8mb4` for Persian text.
- Cover data: `Books.CoverImagePath` is a nullable storage-relative key (never a public URL or binary value), with no default and no index. No image table, BLOB, base64, or cover navigation exists; the API derives `coverImageUrl` from configuration.

### Entities

**Category** — `Id` (PK), `Name` (required, unique), `Description` optional, `IsActive` default true, `CreatedAtUtc`, `UpdatedAtUtc`. Unique index `Name`; index `IsActive`. Deactivation hides its books publicly and makes them non-purchasable; reactivation restores active books.

**Book** — `Id` (PK), `Title`, `Author`, `Description`, `PriceRial` (`Rial`, check `>= 0`), `Stock` (int, check `>= 0`), `CoverImagePath` (nullable, max 300, generated storage key), `CategoryId` (required FK, restrict), `IsActive` default true, `CreatedAtUtc`, `UpdatedAtUtc`. Indexes: `CategoryId`, `(IsActive, CategoryId)`, `Title` (leading-wildcard `Contains` does not use the normal index; acceptable at this scale). Book update never overwrites stock. Cover paths are generated by `IBookCoverStorage`, not accepted in requests; deactivation keeps the value and removal sets it to null.

**Cart** — `Id` (PK), `UserId` (required unique FK to `AspNetUsers`, cascade), `CreatedAtUtc`, `UpdatedAtUtc`. One cart per user.

**CartItem** — `Id` (PK), `CartId` (FK cascade), `BookId` (FK restrict), `Quantity` (int, check `> 0`), unique `(CartId, BookId)`, index `BookId`. No price stored; cart shows the current book Rial price.

**Order** — `Id` (PK), `UserId` (FK to `AspNetUsers`, restrict), `Status` (string, default `Pending`), `TotalAmountRial` (`Rial`, check `>= 0`), `CreatedAtUtc`, `UpdatedAtUtc`. Indexes `(UserId, CreatedAtUtc)`, `(Status, CreatedAtUtc)`. No hard delete.

**OrderItem** — `Id` (PK), `OrderId` (FK cascade), `BookId` (FK restrict), `BookTitle` snapshot, `BookAuthor` snapshot, `UnitPriceRial` snapshot (`Rial`, check `>= 0`), `Quantity` (int, check `> 0`). Indexes `OrderId`, `BookId`. Rial price/author/title are copied from the database book at checkout.

**OrderStatusHistory** — `Id` (PK), `OrderId` (FK cascade), `FromStatus` nullable string (null for initial `Pending`), `ToStatus` string, `ChangedAtUtc`, `ChangedByUserId` nullable FK to `AspNetUsers` (`SetNull`). Index `(OrderId, ChangedAtUtc)`. Append-only; records initial creation and every later transition with the responsible user.

Identity tables remain standard (`AspNetUsers`, `AspNetRoles`, etc.). `ApplicationUser` adds `FullName` (required, 100) and `CreatedAtUtc`. Email is the login name; email confirmation is disabled. Identity enforces unique normalized email.

Constraints: FKs enforced; `Stock >= 0`; `PriceRial >= 0`; `Order.TotalAmountRial >= 0`; `OrderItem.UnitPriceRial >= 0`; cart/order `Quantity > 0`; unique cart item; unique category name; one cart per user. No triggers. Use application/domain rules plus atomic conditional updates and check constraints.

```mermaid
erDiagram
    AspNetUsers ||--o| Carts : owns
    Carts ||--o{ CartItems : contains
    Categories ||--o{ Books : classifies
    Books ||--o{ CartItems : referenced_by
    AspNetUsers ||--o{ Orders : places
    Orders ||--|{ OrderItems : contains
    Books ||--o{ OrderItems : referenced_by
    Orders ||--o{ OrderStatusHistories : records
    AspNetUsers ||--o{ OrderStatusHistories : changed_by
    Books {
        int Id PK
        string CoverImagePath "nullable; generated storage-relative key"
    }
```

### Order status policy

| From | Allowed to | Who |
|---|---|---|
| `Pending` | `Confirmed`, `Cancelled` | Admin (`Confirmed`); Admin or owning customer (`Cancelled`) |
| `Confirmed` | `Shipped`, `Cancelled` | Admin only |
| `Shipped` | `Delivered` | Admin only |
| `Delivered` | none | — |
| `Cancelled` | none | — |

No self-transition. Every accepted transition updates status, appends history, and (only for cancellation) restores inventory in one transaction. Customer cancellation also requires ownership and current status `Pending`.

### Atomic checkout and concurrency

Checkout in one database transaction inside `OrderService`:

1. Load the authenticated user's cart with items and fresh book/category data as no-tracking. Reject empty cart (`409 cart_empty`), inactive book/category, or invalid quantities.
2. Calculate each line and total from **database Rial prices** using checked `Rial` arithmetic within the JavaScript-safe bound. Create `Order` (`Pending`), `OrderItem` snapshots, and initial history row (null → `Pending`).
3. Process items in ascending `BookId` order to reduce deadlocks. For each, execute an atomic conditional update equivalent to `UPDATE Books SET Stock = Stock - @qty, UpdatedAtUtc = @now WHERE Id = @id AND IsActive = 1 AND Stock >= @qty`. If affected rows != 1, throw a conflict (`insufficient_stock` or `book_unavailable`) and roll back.
4. Remove all cart items, save, and commit. Return order details.

Prechecking stock improves messages, but the conditional update is authoritative. Any failure rolls back order, items, history, stock, and cart changes. No provider-specific row versions are required.

**Stock adjustment:** a separate admin operation with non-zero signed `delta`, executed atomically (`Stock = Stock + delta WHERE Stock + delta >= 0`), returning `409 stock_would_be_negative` when no row updates. Book create sets initial stock; book edit excludes stock. This avoids lost updates from an admin overwriting customer purchases.

**Cancellation/status race:** load order/items, validate the domain transition, then execute `UPDATE Orders SET Status = @new ... WHERE Id = @id AND Status = @expected`; zero affected rows → rollback with `409 invalid_status_transition`. Only the winner appends history and, on cancellation, increments stock per item. A second cancellation cannot double-restore. Admin transitions use the same pattern. Do not enable provider retry strategies around these user transactions.

### Migrations, provider selection, and seeding

Configuration keys (environment-overridable):

```json
{
  "Database": { "Provider": "Sqlite" },
  "ConnectionStrings": {
    "Sqlite": "Data Source=App_Data/bookstore.db",
    "MySql": ""
  }
}
```

`Database:Provider` accepts only `Sqlite` or `MySql`; unknown values fail fast. Infrastructure registers `IBookstoreDbContext` as the selected concrete context using `AddDbContext<IBookstoreDbContext, SqliteBookstoreDbContext>` or the MySQL equivalent.

**Provider-specific migrations inside Infrastructure:** use a shared abstract base Identity-aware `BookstoreDbContext` containing the model, and two thin derived contexts (`SqliteBookstoreDbContext`, `MySqlBookstoreDbContext`) with no business logic. Each derived context has its own `IDesignTimeDbContextFactory<T>` and migrations folder (`Data/Migrations/Sqlite`, `Data/Migrations/MySql`). EF associates each migration with its concrete context, so `Database.MigrateAsync` applies only that provider's set. Migrations remain in `Bookstore.Infrastructure`; no migration projects.

Both initial migration sets include nullable `Book.CoverImagePath`; there is no existing application schema or cover data to migrate in this workspace. Run commands from the repository root. Design-time factories read `ConnectionStrings__Sqlite`/`ConnectionStrings__MySql` when applying migrations and configure provider options without opening a connection for migration generation. The Infrastructure project includes EF Design tooling as a private development dependency.

```powershell
# Generate SQLite migrations
dotnet ef migrations add InitialCreate `
  --project src/Bookstore.Infrastructure `
  --startup-project src/Bookstore.Infrastructure `
  --context SqliteBookstoreDbContext `
  --output-dir Data/Migrations/Sqlite

# Generate MySQL migrations
dotnet ef migrations add InitialCreate `
  --project src/Bookstore.Infrastructure `
  --startup-project src/Bookstore.Infrastructure `
  --context MySqlBookstoreDbContext `
  --output-dir Data/Migrations/MySql

# Apply SQLite migrations (run from repo root; ensure App_Data exists)
$env:ConnectionStrings__Sqlite = "Data Source=src/Bookstore.Api/App_Data/bookstore.db"
dotnet ef database update `
  --project src/Bookstore.Infrastructure `
  --startup-project src/Bookstore.Infrastructure `
  --context SqliteBookstoreDbContext

# Apply MySQL migrations (provide real credentials via environment/user-secrets)
$env:ConnectionStrings__MySql = "Server=localhost;Port=3306;Database=bookstore;User=bookstore_app;Password=<secret>;CharSet=utf8mb4"
dotnet ef database update `
  --project src/Bookstore.Infrastructure `
  --startup-project src/Bookstore.Infrastructure `
  --context MySqlBookstoreDbContext
```

If EF tooling cannot reliably isolate the two migration sets in one assembly, stop, document the verified limitation, and obtain approval before adding separate migration assemblies. Do not silently create extra projects.

Do not auto-apply migrations in production. On startup, an idempotent initializer ensures `Customer`/`Admin` roles. If both `Seed:AdminEmail` and `Seed:AdminPassword` are supplied (optional `Seed:AdminFullName`), it creates the initial confirmed admin and assigns `Admin`; partial configuration fails clearly. If the email already exists without `Admin`, fail safely rather than promoting an unknown account. Never log the password; recommend unsetting bootstrap secrets after creation.

Add an idempotent Persian demo-catalog seeder for local development and frontend smoke tests. It runs only when `Seed:DemoData=true` **and** the environment is Development (it refuses to run in Production), is off by default, and creates only categories/books — never users or roles. Seed realistic Persian data — for example categories «ادبیات داستانی»، «شعر فارسی»، «تاریخ ایران»، «کودک و نوجوان» and books such as «سووشون» (سیمین دانشور)، «کلیدر» (محمود دولت‌آبادی)، «حافظ به سعی سایه» (حافظ شیرازی) — with Persian descriptions, distinct Rial prices (for example 1,850,000 Rials, displayed by clients as 185,000 Toman), and stock values including an out-of-stock example. It must be safe to run repeatedly. Production catalog content is created through the admin UI.

---

## 4. API Contract

### Conventions

- Base route `/api/v1`; JSON camelCase; enums as strings; UTC ISO timestamps. Every monetary property in requests and responses uses the Rial envelope defined below.
- Admin book create/update use `multipart/form-data`: a required `metadata` part whose body is JSON using the same DTO/JSON/validation rules (including the Rial envelope), plus zero or one optional `coverImage` file part. No cover path/URL is accepted in metadata. Use a 6 MiB request ceiling so a 5 MiB file plus metadata fits; reject larger requests as 413 `payload_too_large`. Document the multipart parts explicitly in OpenAPI.
- Book responses expose nullable root-relative `coverImageUrl` derived from `CoverImagePath` and configuration; they never expose the storage key. Missing files on disk still return the stored URL, and the client displays its placeholder on image failure.
- Cookie auth for browser clients. Every state-changing request (`POST`/`PUT`/`PATCH`/`DELETE`), including login/register/logout, requires antiforgery validation. Client obtains a request token from `GET /api/v1/auth/csrf` and sends `X-CSRF-TOKEN`; antiforgery cookie is HttpOnly. CSRF failure → `400` Problem Details with `antiforgery_failed`.
- Identity cookie: HttpOnly, `SameSite=Lax`, `SecurePolicy=Always` in production / `SameAsRequest` in development. No authentication tokens in LocalStorage/sessionStorage.
- Pagination query: `page` default 1 (>= 1), `pageSize` default 12 (1..50); response `{ items, page, pageSize, totalCount, totalPages }`. Deterministic ordering: newest first for books/orders (`CreatedAtUtc desc, Id desc`); categories by name.
- Public catalog exposes only active books in active categories. Admin endpoints use policy `AdminOnly`. Cart/order endpoints require authentication and derive the user from claims.
- Errors use RFC 7807 Problem Details: `type`, `title`, `status`, `detail`, `instance`, `traceId`, optional `code`, and `errors` for validation. `code` values remain stable English identifiers; human-readable `title`, `detail`, and `errors` messages returned to clients are Persian, including DataAnnotations, Identity errors (duplicate email, password policy, lockout), and model-binding/JSON errors. Service checks also return Persian messages. Production never returns stack traces or default English framework messages.
- Status codes: `200`, `201`, `204`, `400` validation/CSRF, `401`, `403`, `404` absent or non-owned, `409` business-state conflict, `413` request exceeds the multipart ceiling, `423` locked account, `500` unexpected.

### Money representation (Rial backend, Toman display)

Every API monetary property is serialized through one global `Rial` JSON converter:

```json
{ "amountRial": 12300, "currency": "IRR" }
```

- `amountRial` is a whole-number JSON integer representing Rials. `currency` is required and must be exactly `"IRR"`. Missing currency, `IRT`, unsupported currencies, fractional numbers, strings, NaN/Infinity, and values outside `±9_007_199_254_740_991` are rejected as field-level validation errors, never coerced or echoed as valid amounts.
- Do not expose bare numeric money properties, bare `amount` properties, or any Toman field in the API. All bookstore prices and totals are non-negative; the general `Rial` value type may support signed values for future credits/refunds, but current features reject negative money.
- Requests contain canonical Rial only. A client editing a Toman value must parse exact Toman input and convert it by multiplying by 10 before sending the request: `{ "price": { "amountRial": 12300, "currency": "IRR" } }`.
- Clients render Toman only from `amountRial`: compute `wholeToman = |amountRial| / 10` and `tenth = |amountRial| % 10` with exact integer/string or `BigInt` arithmetic; show `.` plus `tenth` only when nonzero, then add the sign and «تومان». Never round, never use floating-point money arithmetic, and never send the displayed Toman value back to the API. For example, 12,300 Rials display as 1,230 Toman, and 123 Rials display exactly as 12.3 Toman.
- The backend contains no Toman parser, formatter, field, or stored value. Display/input details are specified in Section 6.

### Endpoints

| Method | Route | Auth | Purpose / Request / Response | Key errors |
|---|---|---|---|---|
| GET | `/auth/csrf` | anonymous | Sets antiforgery cookie; `{ token }` | — |
| POST | `/auth/register` | anonymous | `RegisterRequest { fullName, email, password }` → `201 UserDto`, signs in as `Customer` | 400, 409 `email_already_registered` |
| POST | `/auth/login` | anonymous | `LoginRequest { email, password }` → `200 UserDto`, sets cookie | 400, 401 `invalid_credentials`, 423 `account_locked` |
| POST | `/auth/logout` | authenticated | clears cookie → `204` | 401 |
| GET | `/auth/me` | authenticated | `UserDto { id, email, fullName, roles }` | 401 |
| GET | `/books` | anonymous | query `page,pageSize,search,categoryId` → paged `BookSummaryDto` | 400 |
| GET | `/books/{id}` | anonymous | active book in active category → `BookDetailsDto` | 404 |
| GET | `/categories` | anonymous | active categories with optional book count | — |
| GET | `/cart` | authenticated | current cart; empty `CartDto` if none | 401 |
| POST | `/cart/items` | authenticated | `{ bookId, quantity }`; add/increment → `200 CartDto` | 400, 404, 409 `book_unavailable`/`insufficient_stock` |
| PUT | `/cart/items/{bookId}` | authenticated | `{ quantity }` sets exact quantity → `200 CartDto` | 400, 404, 409 |
| DELETE | `/cart/items/{bookId}` | authenticated | remove item; idempotent → `200 CartDto` | 401 |
| POST | `/orders` | authenticated | no body; create from cart → `201 OrderDetailsDto` | 409 `cart_empty`/`insufficient_stock`/`book_unavailable` |
| GET | `/orders` | authenticated | paged own orders → `OrderSummaryDto` | 400 |
| GET | `/orders/{id}` | authenticated | own order only → `OrderDetailsDto` | 404 for absent/other user's order |
| POST | `/orders/{id}/cancel` | authenticated | own `Pending` order → `200 OrderDetailsDto`; restores stock once | 404, 409 `order_not_cancellable` |
| GET | `/admin/books` | AdminOnly | query `page,pageSize,search,categoryId,includeInactive` → paged `AdminBookDto` | 400 |
| GET | `/admin/books/{id}` | AdminOnly | any book → `AdminBookDto` | 404 |
| POST | `/admin/books` | AdminOnly | multipart: `metadata` JSON `{ title, author, description, price: { amountRial, currency }, stock, categoryId }` + optional `coverImage` file → `201 AdminBookDto`; CSRF required | 400, 404, 409 `category_inactive`, 413 |
| PUT | `/admin/books/{id}` | AdminOnly | multipart: `metadata` JSON `{ title, author, description, price: { amountRial, currency }, categoryId, removeCoverImage? }` + optional `coverImage`; omitted file + false keeps, file replaces, true without file removes, both is 400; no stock → `200 AdminBookDto`; CSRF required | 400, 404, 409, 413 |
| PATCH | `/admin/books/{id}/status` | AdminOnly | `{ isActive }` → `200` | 404 |
| POST | `/admin/books/{id}/stock-adjustments` | AdminOnly | `{ delta }` non-zero → `200 AdminBookDto` | 400, 404, 409 `stock_would_be_negative` |
| GET | `/admin/categories` | AdminOnly | query `includeInactive` (default true) | 400 |
| POST | `/admin/categories` | AdminOnly | `{ name, description }` → `201` | 400, 409 `duplicate_category` |
| PUT | `/admin/categories/{id}` | AdminOnly | `{ name, description }` → `200` | 400, 404, 409 |
| PATCH | `/admin/categories/{id}/status` | AdminOnly | `{ isActive }` → `200` | 400, 404 |
| GET | `/admin/orders` | AdminOnly | query `page,pageSize,status` → paged `AdminOrderSummaryDto` | 400 |
| GET | `/admin/orders/{id}` | AdminOnly | order, items, history, customer info → `AdminOrderDetailsDto` | 404 |
| PATCH | `/admin/orders/{id}/status` | AdminOnly | `{ status }`; valid transition only → `200`; cancellation restores stock | 400, 404, 409 `invalid_status_transition` |

Do not accept `userId`, `role`, price, stock, or totals in cart/order checkout requests. Only admin book create/update accepts a price, as a Rial envelope.

### DTO essentials

All monetary properties listed below are Rial envelopes, never integers or Toman values.

- `BookSummaryDto`: id, title, author, `price`, stock, nullable `coverImageUrl` (root-relative derived URL), category `{ id, name }`, `isAvailable` (`isActive && categoryActive && stock > 0`).
- `BookDetailsDto`: summary fields plus description; availability is server-derived; same nullable `coverImageUrl`.
- `AdminBookDto`: book fields including nullable `coverImageUrl` (never `CoverImagePath`), categoryId, isActive, timestamps.
- `CategoryDto`: id, name, description, isActive, optional book count. Public output only active categories.
- `CartDto`: `{ items, itemCount, subtotal, total, hasUnavailableItems }`; `CartItemDto`: bookId, title, author, nullable `coverImageUrl`, current `unitPrice`, quantity, `lineTotal`, availableStock, isAvailable. `subtotal`, `total`, `unitPrice`, and `lineTotal` are Rial envelopes. Totals use current database Rial prices and checked arithmetic; stale items remain visible but block checkout. Order snapshots deliberately do not store covers.
- `OrderSummaryDto`: id, status, `totalAmount` (Rial envelope), itemCount, createdAtUtc.
- `OrderDetailsDto`: summary fields, items (bookId, title/author snapshots, `unitPrice`, quantity, `lineTotal`; monetary fields are Rial envelopes), history (from/to/timestamp; customer view omits internal actor identities).
- `AdminOrderDetailsDto`: adds customer email/full name and history actor display/email.
- `UserDto`: id, email, fullName, roles.

Validation: trimmed non-empty strings; database length limits; `price.amountRial` integer `0..10_000_000_000` Rials (0..1,000,000,000 Toman, any whole Rial accepted) with `currency == "IRR"`; stock `0..1_000_000`; cart quantity >= 1 and <= available stock; stock delta non-zero and bounded; Rial totals must stay within the safe-integer bound or the operation is rejected; unique category name; password minimum 8 with digit, lowercase, uppercase, non-alphanumeric not required; safe duplicate-registration conflict. Admin book multipart validation requires one valid `metadata` part and zero or one `coverImage` part; only JPEG/JPG, PNG, and WebP with matching extension/signature/decoded content, at most `5,242,880` bytes, safe decoder limits, and no simultaneous file plus `removeCoverImage: true`. File errors are associated with field `coverImage` using Persian messages; library details are never exposed. Over-limit file parts return 400 `cover_image_too_large` when within the 6 MiB request ceiling; a larger whole request returns 413 `payload_too_large`.

Canonical Persian file messages for `fa.js` and server field errors: unsupported type → «فرمت تصویر مجاز نیست؛ فقط JPG، PNG یا WebP انتخاب کنید.»; too large → «حجم تصویر جلد نباید بیشتر از ۵ مگابایت باشد.»; invalid/corrupt/mismatched content or unreadable file → «فایل انتخاب‌شده تصویر معتبری نیست.»; simultaneous file and removal → «جایگزینی و حذف هم‌زمان تصویر جلد ممکن نیست.»; request ceiling → «حجم درخواست بیش از حد مجاز است.»

Error codes: `validation_failed`, `invalid_credentials`, `account_locked`, `email_already_registered`, `forbidden`, `not_found`, `duplicate_category`, `category_inactive`, `book_unavailable`, `insufficient_stock`, `cart_empty`, `invalid_status_transition`, `order_not_cancellable`, `stock_would_be_negative`, `unsupported_cover_image_type`, `cover_image_too_large`, `invalid_cover_image`, `payload_too_large`, `antiforgery_failed`, `internal_error`.

Application exceptions and model-state errors map through one middleware/exception-handler path. Cookie events return JSON `401`/`403`; `traceId` appears in Problem Details and logs.

---

## 5. Security, Logging, and Configuration

- **Authorization:** registration assigns only `Customer`; no role-elevation API. Admin endpoints, including cover upload/replace/remove, require `AdminOnly`; startup bootstrap is the only admin path. Self-service endpoints query by the current user ID. Non-owned orders return `404`.
- **CSRF/CORS:** antiforgery on all unsafe requests, including multipart book create/update. Same-origin deployment and Vite proxy for `/api` and uploads; no wildcard CORS. Never log passwords, hashes, cookies, antiforgery/auth tokens, or sensitive request bodies. Never trust client prices/stock/totals.
- **Input/output:** EF parameterization prevents SQL injection; validate lengths/enums and reject arbitrary URLs/paths; frontend uses `textContent`, not untrusted HTML; generic production 500 responses.
- **Cover upload hardening:** enforce administrator authorization and CSRF; accept only one optional file with an allow-listed extension, matching signature and decoded format, 5 MiB limit, and server-side random generated names. Ignore client MIME type and original filename for trust/storage; use bounded buffering and decoder dimension/frame guards; map malformed multipart and validation failures to Persian Problem Details. Prevent traversal with generated keys and canonical containment checks on delete. Store outside executable handlers, serve only via mapped static files with `nosniff`, no directory browsing, no unknown types, and never execute uploaded content. Do not accept client paths, URLs, or binary data in JSON.
- **HTTPS/secrets:** production HTTPS; HSTS when HTTPS is directly served; forwarded headers only when explicitly configured for a trusted proxy. Use `dotnet user-secrets` in development and environment variables in production; no committed credentials. `appsettings.Development.json` contains no secrets.
- **Logging:** start with built-in `ILogger<T>` and structured message templates. Log startup (environment/provider, never secrets), initialization outcomes, storage configuration/permission failures, order created, order cancelled, admin status changes (order ID, actor user ID, old/new status), inventory conflicts, cover upload/replace/remove outcomes and cleanup warnings (book ID, generated key or old-key outcome; never original filenames or file bytes), and unexpected errors. Use Information/Warning/Error/Critical appropriately. `OrderStatusHistories` is the business/audit record and remains separate from application logs. Serilog is optional and added only if file-based structured logging is required; no logging package is required initially.
- **Configuration:** `Database:Provider`, provider connection strings, `BookCovers:StorageRoot` and `BookCovers:RequestPath`, seed keys during bootstrap, optional Development-only `Seed:DemoData`, Swagger enabled in Development (disabled in Production by default), no CORS by default. `appsettings.json` holds safe defaults/placeholders only.

---

## 6. Frontend Plan

Use a Vite **multi-page application** with semantic HTML, CSS, Vanilla JavaScript, Bootstrap 5 RTL, Bootstrap Icons, and bundled Vazirmatn. No React/Vue/Angular. Use relative `/api/v1` requests. Vite dev proxy target is configurable (default `http://localhost:5117`) and proxies both `/api` and the configured cover request path (default `/uploads`) so API and images are same-origin.

### Persian UI and localization (mandatory, release-blocking)

- **Document shell and typography:** Every HTML entry starts with `<html lang="fa" dir="rtl">`; every `<title>` and meta description is Persian. Import Bootstrap's RTL build (`bootstrap.rtl.min.css`) and bundle Vazirmatn (for example `@fontsource/vazirmatn`, weights 400/500/700) so the UI does not depend on a runtime CDN. Set Vazirmatn as `--bs-body-font-family` and inherit it in all controls. Layouts, nav, forms, tables, icons, and pagination must be RTL: use logical utilities (`ms-*`, `me-*`, `text-start`, `text-end`), avoid hard-coded `left`/`right`, and mirror directional icons (for example next/previous chevrons). Wrap only intrinsically LTR technical values (such as an email address) in `dir="ltr"`; never use that for Persian labels.
- **Single Persian copy source:** Keep shared UI copy in `client/src/js/core/fa.js`: site name (one Persian name, e.g. «کتابفروشی»), navigation/footer, common actions, statuses, error-code messages, validation messages, empty/loading states, confirmations, and page-title suffixes. Page-specific copy may live with its page module but must remain Persian. No English fallback, lorem ipsum, or default Bootstrap labels. Use Persian «ی»/«ک» and one consistent term per concept.
- **Status and role labels:** API values stay English in requests, responses, and filters; render Persian labels only.

| API value | Persian label |
|---|---|
| `Pending` | در انتظار تأیید |
| `Confirmed` | تأیید شده |
| `Shipped` | ارسال شده |
| `Delivered` | تحویل شده |
| `Cancelled` | لغو شده |
| `Customer` / `Admin` | مشتری / مدیر |

- **Error and validation messages:** Map every Problem Details `code` (`validation_failed`, `invalid_credentials`, `account_locked`, `email_already_registered`, `forbidden`, `not_found`, `duplicate_category`, `category_inactive`, `book_unavailable`, `insufficient_stock`, `cart_empty`, `invalid_status_transition`, `order_not_cancellable`, `stock_would_be_negative`, `unsupported_cover_image_type`, `cover_image_too_large`, `invalid_cover_image`, `payload_too_large`, `antiforgery_failed`, `internal_error`) plus 401/403/404/413, network failure, and unknown errors to Persian in `fa.js`. Never render raw `title`, `detail`, `error.message`, HTTP status text, stack traces, or JSON; use `code` and `errors` for logic/field mapping and show Persian fallbacks. Forms use `novalidate` with JS validation (not browser-locale bubbles), show field errors beside inputs, focus the first invalid field, map nested money errors such as `price.amountRial` or `price.currency` to the Toman price input, map cover errors to the file input, and display server field messages (already Persian) in place. Normalize Persian (`۰-۹`) and Arabic-Indic (`٠-٩`) digits to ASCII before validating numeric input; editable numeric controls keep ASCII values, while display-only previews use Persian digits.
- **Numbers, money, and dates:** Centralize formatting and money conversion in the shared core module and use it everywhere. The API supplies only Rial envelopes; the client derives Toman only for display and sends only Rial. Convert with exact integer arithmetic in one helper, using `BigInt` (or decimal-string digits) rather than floating-point division: convert the safe-integer `amountRial` to `BigInt`, derive `whole = abs / 10n` and `tenth = Number(abs % 10n)`, group `whole` with `Intl.NumberFormat('fa-IR')`, append the Persian decimal separator `٫` and `tenth` only when nonzero, prepend a minus sign when negative, and append «تومان». Never round or use floating-point money calculations/`toFixed`. Examples: `12300` Rials → «۱٬۲۳۰ تومان»; `123` Rials → «۱۲٫۳ تومان»; `1` Rial → «۰٫۱ تومان»; `0` → «۰ تومان». Label Toman values as Toman, never with `IRR`/ریال. Format other displayed integers with `Intl.NumberFormat('fa-IR')`: stock, quantities, item counts, pagination («صفحه ۲ از ۵»), and displayed order numbers («سفارش #۱۲»). Admin book price inputs are entered in Toman, accept Persian/Arabic digits and separators, allow at most one fractional Toman digit, and convert to integer Rials by shifting the decimal point one place right on the digit string (`۱۲٫۳` Toman → `123` Rials; `۱٬۲۳۰` Toman → `12300` Rials) without floating point; check the aligned API bound/price bound and reject extra fractional precision or negative/invalid input instead of rounding. Send the price as `{ amountRial, currency: "IRR" }`. Format UTC timestamps with one helper using `Intl.DateTimeFormat('fa-IR-u-ca-persian-nu-arabext', { timeZone: 'Asia/Tehran', ... })` for Persian-calendar dates/times in Tehran time; do not call `toLocaleString()` without a locale. Apply the same formatting in `aria-label`s, toasts, and table controls.
- **Realistic Persian content:** All sample, seed, fixture, placeholder, and empty-state content uses realistic Persian titles, authors, categories, descriptions, and cover `alt` text («جلد کتاب …»). Use the Development-only `Seed:DemoData` catalog from Section 3 for local/smoke testing (never in Production), and admin-created Persian data otherwise. No English sample book titles, "Book Title"/"Author Name" placeholders, or English placeholder images.
- **Cover selection and display:** The reusable admin image selector uses a labelled RTL file input accepting `.jpg`, `.jpeg`, `.png`, and `.webp` as a convenience while the server remains authoritative. Validate type and the 5 MiB limit on selection with Persian field messages, show an immediate preview through a created object URL (revoked on change/reset/unload), and retain a clearable selection. On edit, show the current cover (or placeholder), allow selecting a replacement, and offer a separate “remove current cover” action; replacement and removal are mutually exclusive. Submit `FormData` with a JSON `metadata` blob and, only when selected, the `coverImage` file; send the CSRF header and do not set the multipart content type manually. Clear previews/errors when switching actions.
- **Customer covers:** Book cards, home/search/catalog listings, details, and cart items render `coverImageUrl` in a fixed book-cover aspect ratio with `object-fit` and responsive sizing, meaningful Persian `alt` («جلد کتاب {title}»), and `loading="lazy"` except where eager loading is appropriate. When `coverImageUrl` is null, or the image fails to load, show the bundled local Persian/neutral placeholder once without a reload loop; never show a broken image or an external fallback service. Order history is text-only.
- **Assistive and transient text:** `aria-label`, `title`, `alt`, `aria-live` announcements, loading indicators, validation summaries, toasts, confirmations, disabled-submit reasons, and error pages are all Persian. Verify keyboard use and focus order in RTL.

### Pages

- Public: home, catalog (`books.html`), book details (`book.html?id=`), login, register.
- Customer: cart, orders, order details, account.
- Admin under `client/admin/`: books list (thumbnails/placeholder) and create/edit forms with the cover selector (price entered in Toman, submitted as a Rial envelope; metadata and optional cover submitted as multipart), categories, orders list, order details. Pages call `/auth/me` before rendering admin data and redirect unauthorized users; server authorization remains authoritative.
- Every page has a Persian tab title, header/nav, footer, and document-level `lang="fa" dir="rtl"`.

### Modules and components

- `core`: API client (`credentials: 'include'`, CSRF fetch/header, Problem Details parsing, 401 redirect with validated local `returnUrl`, 403/network handling), auth/current user, `fa.js` copy/status/error catalog, central exact Rial↔Toman conversion plus `fa-IR` number/Toman/date formatting, DOM helpers.
- `components`: header/nav with auth and cart count, footer, reusable book-cover image with placeholder/error fallback, book card, pagination, alerts, loading/empty/error states, form/error helper, admin cover picker/preview, status badge, confirmations — all Persian and RTL.
- `pages`: one entry script per HTML page; page-specific rendering and events.
- Shared CSS: design tokens, mobile-first responsive layout, accessible focus and contrast. Customer flow: browse → details → add to cart (login redirect if needed) → cart → checkout → order details. Admin: book/category CRUD, stock delta adjustment, order filtering and valid status actions.
- States/accessibility: loading indicators, Persian validation/API errors, empty states, disabled submits, 401/403 views, confirmations; semantic headings/labels, `aria-live`, keyboard controls, no unsafe HTML injection.

### Production static integration

- Vite builds HTML/CSS/JS/assets into `client/dist` using root base `/`.
- After `npm run build`, copy `client/dist/*` into `src/Bookstore.Api/wwwroot/` without deleting `wwwroot/uploads/`; publish/run the API so static frontend files, uploaded covers under the configured route, and `/api` are same-origin. Never ship local uploaded images as part of a clean build.
- No SPA history-fallback router is required; pages are direct HTML entries. API routes remain under `/api` and are not shadowed by static files. The app maps `BookCovers:RequestPath` only to `BookCovers:StorageRoot` for covers. Document the copy/build/publish sequence, preservation of runtime uploads, and external persistent storage recommendation in `docs/deployment.md`.

### Mandatory localization acceptance audit

Before Phase 8 is complete, inspect every HTML page and rendered state in a browser using realistic Persian data, and fix every finding. Record the page/state results.

- Coverage: public home, catalog (loading, loaded, empty, search/filter, validation, pagination, error), book details (available/unavailable/not found, add-to-cart success/error), login/register (labels, placeholders, validation, wrong credentials, locked/duplicate errors), account, cart (empty, populated, unavailable item, stock conflict, update/remove), checkout success/conflict, orders (empty/loaded/pagination), order details, cancellation (confirm/success/error), 403/404/error states, admin books (loading/empty/filters/pagination, create/edit validation and success/error, whole and fractional Toman input, cover selection/preview/replace/remove and all cover validation errors), admin categories (empty/duplicate/deactivate), admin orders (status filters/empty/pagination), and admin order details/status actions (invalid transition, cancellation/restock confirmation and error). Include catalog/cart/order fixtures with both a multiple-of-10 Rial price and a non-multiple-of-10 Rial price to verify whole and fractional Toman display. Include books with no cover, a valid uploaded cover, and a URL whose file is missing to verify placeholder/fallback once across listings, details, cart, and admin forms.
- Shared checks on every page and state: `<title>`, nav/footer, headings, labels, placeholders, helper text, buttons, validation, toasts, confirmations, loading/empty/error text, pagination, table headers, badges, cover `alt` and fallback text, `title`, `aria-label`, `aria-live`, and JS-generated text.
- Verify in the browser: `lang="fa"`/`dir="rtl"` on `<html>`, Bootstrap RTL active, Vazirmatn computed on body and controls, Persian-calendar dates, Persian digits, exact Toman prices both with and without one decimal (no rounding; e.g. 12,300 Rials → «۱٬۲۳۰ تومان» and 123 Rials → «۱۲٫۳ تومان»), admin Toman input converted exactly to Rials before the API request (including Persian digits and one decimal; extra precision rejected), cover previews/fallbacks and cover aspect ratio in RTL at mobile and desktop widths, and RTL alignment of nav/forms/tables/icons. Inspect network requests to confirm monetary payloads contain only `amountRial`/`currency: "IRR"`, never Toman fields, and that create/edit send multipart `metadata` plus a correctly named optional `coverImage` and use the `/uploads` route for images.
- Supplement with a static scan of `client` HTML/JS for English UI literals (allowlisting code identifiers, routes, API fields, CSS, and comments). The scan is a safety net; browser inspection is authoritative.
- **Completion gate:** zero unintended English user-facing or assistive text anywhere in customer or admin pages, and every page meets all RTL/typography/formatting requirements above.

---

## 7. Testing Plan

### Unit tests (xUnit, no database)

- `Rial` value construction, sign/zero handling, arithmetic, checked overflow, and safe-integer boundary using `0`, `1`, `9`, `10`, `123`, `9_007_199_254_740_991`, and one beyond each bound.
- Order line/total calculations with integer Rials, checked overflow/safe-bound rejection, snapshots.
- Cart quantity positive/increment/stock limits and removal.
- Inventory checks (`CanFulfill`, non-negative stock, adjustment boundaries).
- Order creation starts `Pending`; ownership and total rules.
- Exhaustive valid/invalid status transitions; no self-transition.
- Customer cancellation only `Pending`; admin only `Pending`/`Confirmed`.
- Cart/order request DTOs cannot carry price, stock, user ID, or totals; admin price requests accept only whole Rials.
- Admin book metadata DTOs cannot carry a cover path, cover URL, or image binary; multipart metadata still uses the Rial envelope and edit action rules reject a simultaneous file and removal.
- No backend Toman conversion/formatting exists in production code.

### Integration tests (`WebApplicationFactory`, real HTTP and database schema)

- SQLite: fresh temp database per fixture; apply the SQLite migration set before requests. Disable parallelization across fixtures sharing a provider.
- MySQL: fixture enabled by `BOOKSTORE_TEST_MYSQL`/configuration; apply MySQL migrations; run the critical suite and concurrency test. Do not silently skip MySQL as a pass—record unavailable environment as a blocker.
- Use real cookie authentication, CSRF helper, and seeded users/books. Cover registration/login/logout/me, admin seed, 401/403, catalog search/filter/pagination/order, inactive filtering, book/category CRUD/validation, cart add/update/remove/totals, stock conflicts, checkout, server price preservation, ownership, cancellation/restock, status history, admin transitions, error shapes.
- Configure each integration fixture with a unique temporary `BookCovers:StorageRoot` and a request path; clean it after the fixture. Use real multipart requests and small in-memory JPEG/PNG/WebP fixtures plus invalid variants. Verify stored bytes, DB key, response URL, static serving, and filesystem outcomes rather than mocking storage for lifecycle tests.
- Verify the configured JSON converter through real HTTP: every monetary response property is `{ amountRial, currency: "IRR" }`; non-multiple-of-10 Rial values (such as `123`) round-trip exactly; price input and calculations accept whole Rials; missing/unsupported currency, `IRT`, fractional amounts, strings, and out-of-range values produce `400` field-level validation errors; negative prices are rejected; no Toman field is accepted or emitted.
- Upload validation/security tests: JPEG/JPG/PNG/WebP accepted up to exactly 5,242,880 bytes and 5,242,881 rejected; empty, unsupported extension, MIME/extension mismatch, wrong magic bytes, corrupt/truncated, multi-frame, and decoder-limit inputs rejected with Persian `coverImage` errors and no file left; MIME lies alone never grant acceptance; missing/duplicate file parts and file-plus-remove combination handled; original filename such as `../../x.jpg` never affects the generated key; generated names match the exact pattern and never collide; stored keys with traversal/absolute/invalid shapes are refused by deletion; only admin with CSRF can upload; over-ceiling requests return 413; static responses have the image content type, `nosniff`, and no directory browsing/execution.
- Lifecycle tests: create without/with cover; keep, replace, and remove; old file remains until DB success and is deleted afterward only with no references; pre-commit DB failure removes the new file only after confirming no reference while preserving the old row/file; if cleanup/reference confirmation fails, the file is retained and a warning is logged; a manually shared key is not deleted while another row references it; deactivation retains and hides the cover; concurrent edits may leave only unreferenced orphans, never delete a referenced file. Assert response DTOs never include `CoverImagePath`.

Mandatory named scenarios:

1. Customer B cannot read/cancel customer A's order (404); list contains only own orders.
2. Customer cannot call any admin endpoint (403); anonymous protected endpoints return 401.
3. Extra price/stock fields in cart/order requests are ignored/rejected; checkout uses database prices and snapshots them.
4. Requesting more than stock fails with 409 and creates no order.
5. Stock cannot become negative via checkout, cancellation, admin adjustment, or DB constraint.
6. Every invalid status transition is rejected; valid transitions append history.
7. Cancelling an eligible order restores each quantity exactly once; repeat cancel fails without restocking.
8. Failed multi-item checkout leaves all stock, cart, orders, items, and history unchanged.
9. Search, category filter, and pagination return stable results; inactive data is hidden publicly.
10. SQLite and MySQL migrations apply, core operations and checkout succeed on both.
11. Concurrent last-item checkout on MySQL: one succeeds, one gets 409, final stock is 0.
12. Money contract: every monetary request/response uses `{ amountRial, currency: "IRR" }`; `123` Rial round-trips unconverted; Toman input fields/currencies and fractional Rials are rejected; totals are exact Rial sums; client audit verifies exact Toman display and Toman→Rial input.
13. Cover lifecycle/security: only an authorized admin with CSRF can create/replace/remove one validated local cover; create/update return only the derived `coverImageUrl`; DB stores only the generated key and no binary; invalid/spoofed/corrupt/oversize files leave no file or row change; replacement writes the new file first, preserves the old file on failed DB work, and deletes an unreferenced old file only after commit; removal saves null before cleanup; shared references are protected; deactivation retains the file; failed cleanup is logged without undoing a valid edit.

Also test CSRF rejection, malformed multipart handling, 413 responses, deactivation effects, category uniqueness, password/registration validation, admin seed safety, Rial overflow rejection, and production error redaction.

### Frontend verification

Run the mandatory localization acceptance audit from Section 6 on every page/state, then complete the flow smoke checklist: catalog/search/pagination, register/login/logout, add/update/remove cart, checkout, order list/details/cancel, admin book/category/order actions, responsive layout, and keyboard use. Exercise the cover picker through selection, preview, clear, replacement, cancel, removal, server validation errors, and image reload after save; verify covers and placeholder fallback on every customer surface and in the admin list/form. Explicitly verify whole/fractional Toman display without rounding, exact Toman input-to-Rial conversion (including Persian digits and rejection of more than one fractional digit), and that network requests contain Rial envelopes with no Toman values and send multipart metadata/file parts correctly. Use realistic Persian demo data. Playwright may supplement the audit if browser installation is low-friction; it is optional and never replaces the mandatory browser inspection.

---

## 8. Sequential Implementation Phases

Each phase must build and leave tests runnable. Complexity is relative.

### Phase 1 — Project Foundation

**Objectives:** replace placeholder with solution, projects, baseline config, frontend skeleton, docs.

**Dependencies:** none. **Complexity:** Medium.

**Tasks:**
1. Verify `.NET 10` SDK, Node/npm, and compatible stable packages (EF Core SQLite, Pomelo MySQL, Identity EF, EF Design tooling, Swashbuckle/OpenAPI, xUnit, `Microsoft.AspNetCore.Mvc.Testing`, a pinned decoder-only image library such as ImageSharp, Vite/Bootstrap/Vazirmatn). Confirm the decoder supports JPEG/PNG/WebP inspection and guards on the target runtime and has acceptable licensing; pin versions. Serilog is not required initially.
2. Create solution and exactly these projects: `Bookstore.Api`, `Bookstore.Application`, `Bookstore.Domain`, `Bookstore.Infrastructure`, `Bookstore.UnitTests`, `Bookstore.IntegrationTests`. Add references per matrix. Remove root placeholder project/files after moving safe baseline into Api. Update `.gitignore`, including runtime uploads while retaining the frontend placeholder asset.
3. Add API configuration/DI baseline, Problem Details/OpenAPI placeholders, database provider settings, provider selection skeleton, JSON serialization extension point for the Phase 2 `Rial` converter, logging baseline, and HTTPS/static-file setup placeholders.
4. Scaffold Vite MPA client with Bootstrap RTL, icons, Vazirmatn, RTL shell, `/api` proxy, and a configurable proxy for the default `/uploads` cover route; no real feature pages yet.
5. Create the seven docs from this plan (they are currently absent), documenting the Rial backend/Toman client money contract and the cover-storage design from Sections 2–5; add README skeleton.

**Expected files:** solution/projects, `Program.cs`, `DependencyInjection.cs`, appsettings, Vite config/package files, seven docs, `.gitignore`.

**Acceptance:** solution/client build; no cycles; Domain has no forbidden references; API runs in Development; Swagger placeholder works; docs match decisions.

**Testing/risks:** baseline builds. Risks: .NET 10 package gaps, Vite/RTL import issues, accidental secret tracking.

### Phase 2 — Domain, EF Core, Migrations, Seeding

**Objectives:** entities/rules, schema, both providers, migration workflow, initial data.

**Dependencies:** Phase 1. **Complexity:** High.

**Tasks:** implement the Domain `Rial` value type (whole Rials, checked arithmetic, safe-integer bounds, no Toman conversion) and global API `Rial` JSON converter/serializer using `{ amountRial, currency: "IRR" }`; implement Domain entities/enums/rules using `Rial` (never bare `long` for money), including nullable Book `CoverImagePath` (max 300, no image data); Identity-aware base DbContext and SQLite/MySQL derived contexts; `IBookstoreDbContext`; EF value conversions and configurations, checks/indexes/FKs, UTC/string-enum mapping; provider registration; design-time factories; migrations in `Data/Migrations/{Sqlite,MySql}`; role seeding and safe admin bootstrap; optional Development-only idempotent Persian `Seed:DemoData` catalog seeder with Rial prices and no uploaded covers (Sections 2–3); built-in logging baseline; money/domain/schema/serialization tests.

**Expected files:** Domain value object/entities/rules; API serialization converter; Infrastructure Data/Configurations/DesignTime/Identity/Migrations/Services; `DependencyInjection.cs`; initial migrations; seeders; tests.

**Acceptance:** `Rial` enforces whole-Rial safe bounds and its JSON converter emits/accepts only the Rial envelope with `currency: "IRR"` while rejecting fractional/out-of-range/invalid-currency input; both migration sets apply to their providers and produce compatible schemas/checks/indexes with integer Rial columns and nullable `Books.CoverImagePath` (no binary/image table); roles seed; admin bootstrap is safe; the optional demo seed is off by default, Development-only, idempotent, refused in Production, and inserts realistic Persian catalog data with Rial prices; Domain/Application remain provider-agnostic; migration commands documented and working.

**Testing/risks:** money boundary/converter tests, migration apply + constraint/nullability checks including `CoverImagePath`. Risks: EF value-converter/check-constraint mapping on both providers, EF migration isolation with derived contexts in one assembly, MySQL charset/version, UTC normalization, seeding safety. If migration isolation fails, verify and escalate before adding projects.

### Phase 3 — Authentication and Authorization

**Dependencies:** Phase 2. **Complexity:** Medium.

**Tasks:** `IAuthService`/`IdentityAuthService`; register/login/logout/me; cookie events returning JSON 401/403; CSRF endpoint/validation; Persian DataAnnotations, Identity error mapping, and model-binding/JSON error messages; exception middleware/Problem Details; `AdminOnly` policy; current-user helper; admin seed integration; auth/CSRF integration tests.

**Expected files:** auth controller/DTO/service, policy/auth config, error mapping, integration fixtures.

**Acceptance:** register→auto sign-in→me→logout works; invalid/locked login correct; unauthenticated 401; customer admin access 403; unsafe requests without CSRF fail; cookies/errors configured safely.

**Testing/risks:** auth integration. Risks: cookie/CSRF with Vite proxy, dev vs prod secure cookies, antiforgery token refresh.

### Phase 4 — Books and Categories

**Dependencies:** Phase 3. **Complexity:** Medium.

**Tasks:** application services using `IBookstoreDbContext` directly (no repositories); public list/details/search/category filter/pagination/inactive filtering with nullable derived `coverImageUrl`; admin category CRUD/status/uniqueness; admin book CRUD/status; atomic stock adjustment; validation including whole-Rial price bounds and Rial envelope/currency validation; category deactivation semantics. Add `IBookCoverStorage`, configured/validated `BookCoverStorage` (stream-based local save, image signature+decode validation, generated keys, containment-safe delete, public-URL mapping), DI/options/static route mapping, and startup directory/write/read checks. Bind admin book create/update as multipart `metadata` JSON + optional `coverImage`; parse metadata with the existing JSON/money validation; implement keep/replace/remove and all Section 2 lifecycle/cleanup/reference rules in `BookService`; map the new validation codes/413 to Persian Problem Details and configure request/form limits. Never accept a client URL/path or expose `CoverImagePath`. Tests cover storage, authorization/CSRF, validation, static serving, lifecycle, and cleanup.

**Expected files:** Book/Category controllers, services, DTOs; Application interfaces; Infrastructure Storage/options; API static/upload configuration and error mapping; tests/fixtures.

**Acceptance:** public endpoints expose only active/available data, Rial envelopes for prices, and nullable root-relative `coverImageUrl`; deterministic search/filter/paging; admin operations protected; invalid/fractional/Toman price input rejected; stock adjustment cannot go negative/lose updates; inactive category hides books and blocks assignment; no hard delete. Only authorized admins with CSRF can attach one JPEG/JPG/PNG/WebP file up to 5 MiB; original names/MIME types are untrusted; invalid or corrupt images leave no file or row change; valid keys are generated and stored under the configured root; create/edit/remove/replace honor file-before-commit and confirmed-unreferenced cleanup; old files are never deleted prematurely or while still referenced; static files are safely served at the configured route and cannot execute.

**Testing/risks:** catalog/CRUD integration including money and multipart contracts, plus the upload security/lifecycle tests in Section 7. Risks: Rial/Toman unit confusion at API boundary, Persian search collation differences between SQLite/MySQL, multipart/OpenAPI binding and request-size limits, image-decoder compatibility/resource use, filesystem/DB partial failures and concurrent edits, static-route configuration, deactivation effects to enforce in cart/order.

### Phase 5 — Shopping Cart

**Dependencies:** Phases 3, 4. **Complexity:** Medium.

**Tasks:** cart service/controller/DTOs; lazy creation; add/increment, exact quantity update, remove; server totals with checked Rial arithmetic; all cart/item monetary outputs as Rial envelopes; availability flags; reject inactive/out-of-stock; ownership; tests.

**Expected files:** Cart service/controller, DTOs, tests.

**Acceptance:** own cart only; subtotal/total/unitPrice/lineTotal are exact Rial envelopes derived from current DB Rial prices; quantity positive and within stock; stale items visible/flagged; no client price/user ID accepted.

**Testing/risks:** cart integration including Rial totals and non-multiple-of-10 values. Risks: Rial/Toman unit confusion, cart state after deactivation/price changes, unique item races.

### Phase 6 — Orders and Inventory

**Dependencies:** Phase 5. **Complexity:** High.

**Tasks:** `OrderService` transaction using DbContext directly; conditional stock decrements in ascending BookId order; order/order-item snapshots and initial history using checked Rial totals; cart clear; own order list/details with Rial envelopes; customer cancellation with `Pending` rule, conditional transition, restock; transition rules; logging; rollback/snapshot/ownership/cancellation/MySQL concurrency tests.

**Expected files:** Order service/controller, domain rules, DTOs, tests.

**Acceptance:** server Rial prices snapshotted and totals exact, no overselling, atomic rollback, initial history, ownership, single restock, terminal-state enforcement. API outputs remain Rial regardless of display currency.

**Testing/risks:** mandatory scenarios 3-8/11. Risks: Rial total overflow at safe bound, transaction scope, provider locking/deadlocks, `ExecuteUpdate` vs tracked state, SQLite serialization limits.

### Phase 7 — Admin Order Management and Authorization Review

**Dependencies:** Phase 6. **Complexity:** Medium.

**Tasks:** admin order paged/filtered list/details with customer info and Rial envelopes; status endpoint with transition validation, conditional transition, history, restock on cancellation; admin policy tests across all admin routes; verify thin controllers and log redaction; edge cases.

**Expected files:** admin order endpoints/services/DTOs, policy tests.

**Acceptance:** valid transitions only; invalid/raced transitions return 409 with no duplicate history/restock; all admin monetary DTO fields use Rial envelopes; all admin routes 403 for customers; customer routes ownership-scoped.

**Testing/risks:** transition/race tests. Risks: concurrent admin/customer actions, DTO overexposure.

### Phase 8 — Frontend

**Dependencies:** Phases 3-7. **Complexity:** High.

**Tasks:** shared core/API/auth/`fa.js` copy/error/formatting/components, including one exact integer Rial→Toman display helper, Toman→Rial input parser (at most one decimal, no float/rounding), reusable cover image/fallback, and admin cover picker; Persian RTL shell with Bootstrap RTL and bundled Vazirmatn; public home/catalog/details; login/register/account; cart/checkout; order list/details/cancel; admin books/categories/orders with Toman price input submitted as a Rial envelope. Admin book create/edit sends multipart (`metadata` JSON + optional `coverImage`), shows the current cover when editing, supports preview, clear selection, replace, and remove as mutually exclusive actions, validates file type/5 MiB with Persian errors, and revokes object URLs. Customer listings, details, cart, and admin list use `coverImageUrl` with a bundled local placeholder and one-time load-error fallback. Proxy `/uploads` (or configured path) in Vite; preserve `wwwroot/uploads/` during build/copy. Include Persian validation/API errors, loading/empty/confirm states; fa-IR numerals/Persian-calendar dates/exact Toman display; responsive RTL/accessibility; returnUrl and safe DOM rendering; production build served from `wwwroot`; browser smoke; execute and fix all findings from the Section 6 localization/cover audit.

**Expected files:** HTML entries, Vite CSS/JS modules (including `core/fa.js`, money conversion helper, cover component/picker), bundled placeholder asset, page scripts, Vite config, audit checklist/results.

**Acceptance:** all required flows work; every monetary request/response uses Rial envelopes and clients never send Toman; displayed Toman values are exact with at most one decimal and no rounding (including non-multiple-of-10 Rial fixtures); admin Toman input converts exactly to whole Rials and rejects extra precision. Admin image selection/preview/current/replace/remove works in RTL and sends correct multipart parts; server file errors display in Persian beside the picker; covers and placeholder/fallback render correctly across every customer listing/details/cart and admin surface. Every customer/admin page and state is Persian-only, `lang="fa" dir="rtl"`, Vazirmatn, Bootstrap RTL, fa-IR numerals/Persian-calendar dates, and Toman labels; realistic Persian sample data; page-by-page audit finds zero unintended English user-facing/assistive text; server authorization enforced; production build served same-origin from `wwwroot` without deleting runtime uploads; no token storage or unsafe HTML.

**Testing/risks:** mandatory browser audit plus flow smoke checklist (Playwright optional), including all cover states. Risks: Rial/Toman inversion or rounding in display/input, multipart metadata/file assembly and proxy path, stale or revoked object URLs, broken-image fallback loops, RTL image/form layout, MPA paths/assets, cookie/CSRF via proxy, stale cart/stock display, mobile forms, English leaking through dynamic errors/validation, Persian digit/date/input mismatches, RTL icon/table alignment.

### Phase 9 — Testing and Stabilization

**Dependencies:** Phases 1-8. **Complexity:** High.

**Tasks:** complete unit/integration suites and mandatory scenarios; run both provider migrations and critical suites; verify MySQL concurrency; test CSRF/cookie/401/403/IDOR/rollback/races; verify Rial envelope contract and exact whole/fractional Toman display and input conversion across the UI. Complete the Section 7 upload validation/security tests (allowed/denied types, spoofed MIME, signatures, corrupt/truncated/multi-frame/decoder-limit files, exact size bounds, empty/duplicate parts, generated names, traversal-safe deletion, admin/CSRF, 413, static headers/non-execution) and lifecycle tests (file-before-commit, DB-failure cleanup with reference confirmation, post-commit old/removed deletion, shared-reference protection, deactivation retention, cleanup-failure logging, concurrent-edit orphans). Inspect error redaction/logs; repeat the Section 6 Persian localization audit plus manual frontend/RTL/responsive/a11y checks, including preview/replace/remove/fallback; fix defects without scope expansion.

**Expected files:** expanded tests/fixtures, fixes, smoke checklist.

**Acceptance:** unit/integration pass on SQLite; MySQL schema, critical suite, and concurrency test pass; if MySQL is unavailable, record the phase as blocked rather than claiming provider compatibility; mandatory scenario 13 and all upload security/lifecycle checks pass; no referenced image is deleted and failed operations leave no avoidable file; manual browser flows pass; no high-severity security/consistency issue.

**Testing/risks:** full matrix. Risks: unavailable MySQL/browser, provider collation/locking differences, flaky shared state, filesystem timing/permission differences, image fixtures that accidentally satisfy the decoder, cleanup tests leaking temp files.

### Phase 10 — Documentation and Deployment Preparation

**Dependencies:** Phases 1-9. **Complexity:** Low/Medium.

**Tasks:** finalize all seven docs, including `docs/deployment.md`; README setup/run/test; document provider switch, connection-string env vars/user-secrets, exact migration commands for both providers, admin bootstrap/unsetting secrets, Development-only `Seed:DemoData`, the canonical Rial JSON envelope and exact client-side Toman display/input contract, Persian UI/localization rules, the cover multipart contract and lifecycle, and production build→`wwwroot`→publish sequence. Document `BookCovers:StorageRoot`/`RequestPath`, default and external persistent storage, directory read/write permissions, static mapping, Vite/reverse-proxy routing, preserving uploads across builds/deployments, backup/restore as a database+media set, safe manual unreferenced cleanup, HTTPS, environment variables, Swagger/CORS decisions, logging, troubleshooting; sample non-secret config; final scope/security review.

**Expected files:** seven finalized docs, README, sample config.

**Acceptance:** a new developer can configure, migrate, seed, run, and test SQLite and MySQL from docs; docs specify the canonical Rial JSON envelope, no-Toman backend rule, exact client Toman display/input conversion, and the complete cover storage/security/deployment contract; frontend built assets and configured cover route are served same-origin from `Bookstore.Api/wwwroot` (or configured persistent root) with API; uploads survive republish and missing files fall back safely; no hardcoded production secrets; deployment needs only the published ASP.NET Core app, MySQL, and a persistent cover directory.

**Testing/risks:** follow docs on clean SQLite setup and MySQL commands, then verify an external cover root, file permissions, replace/remove/restart persistence, republish preservation, missing-file fallback, and backup/restore. Risks: stale docs, path mismatch for static assets/uploads, deleting uploads during build, overly broad write/execute permissions, secret leakage.

---

## 9. Risks and Mitigations

| Risk | Mitigation |
|---|---|
| .NET 10 package incompatibility | Verify/pin compatible packages in Phase 1; pause rather than mix incompatible versions. |
| Provider migrations conflict in one Infrastructure project | Use derived contexts + per-context folders/factories; test both; escalate only with verified evidence if isolation fails. |
| MySQL server unavailable | SQLite remains fully developable; MySQL migrations/suite are a release gate and environment blocker must be recorded. |
| SQLite concurrency/locking differs from MySQL | Conditional atomic updates; SQLite dev/tests; MySQL concurrency gate. |
| Integer overflow or precision loss in totals | Bounded price/stock/quantity validation + `Rial` type with checked integer arithmetic and JavaScript-safe limit + tests. |
| Rial/Toman unit mismatch or wrong conversion | Single `Rial` value type and API envelope; no Toman backend fields; one client conversion helper using exact `BigInt`/string arithmetic; reject Toman API input and >1 Toman decimal; contract and browser audit tests. |
| Fractional Toman display silently rounded | Never round; show exact one-decimal Toman when Rial is not divisible by 10; include non-multiple-of-10 fixtures in tests and browser audit. |
| Overselling/duplicate restock | Transactions + conditional stock/status updates + ascending book IDs + race tests. |
| Cookie/CSRF issues with Vite or production `wwwroot` | Same-origin dev proxy for `/api` and uploads and production static serving; explicit token endpoint/header including multipart; integration tests; environment-specific secure cookie settings. |
| IDOR/price tampering | Claims-derived ownership, 404 for non-owned orders, no price/user ID in checkout, server snapshots, tests. |
| Malicious or corrupt cover upload | Admin+CSRF; one allow-listed file; 5 MiB bounded buffering; signature+full-decode validation with dimension/frame limits; decoder library pinned; Persian errors; generated extension from detected format; no execution; security fixtures for spoofing/corruption/traversal/413. |
| Path traversal or execution through uploads | Random server keys, strict stored-key validation and canonical containment on delete; static-only mapping, no unknown types/directory browsing/script handlers, `nosniff`; original filenames never become paths. |
| Filesystem/database partial failure or shared-file deletion | Store new file first; delete old only after successful commit and an all-book reference check; confirm before cleaning a new file after DB failure, otherwise retain/log; no background cleanup; test failure/shared-reference/concurrency cases. |
| Lost covers or broken permissions after deployment | Configurable external persistent production root; preserve/ignore runtime uploads during build and publish; startup write check; least-privilege directory permissions; backup/restore database+media together; test republish preservation and missing-file fallback. |
| Misconfigured static deployment | Document exact build→copy→publish sequence; preserve `wwwroot/uploads/`; map only the configured cover route; verify `/`, cover URLs, and `/api/v1` same-origin; no SPA fallback needed. |
| English text leaks into dynamic UI, validation, or errors | Single `fa.js` catalog; map every API code/status; Persian server messages; `novalidate` + JS validation; static scan plus mandatory page/state audit. |
| Persian digits, dates, or Toman formatting inconsistent | One conversion/formatting module over canonical Rial envelopes; exact whole/fractional Toman display; normalize typed Persian/Arabic digits/separators and reject excess precision in Toman inputs; `fa-IR`/Persian-calendar helpers; verify on every page. |
| RTL layout, tables, or icons misaligned | Bootstrap RTL, logical utilities, mirrored directional icons, mobile/desktop browser audit. |
| Scope creep | Reject out-of-scope features; every addition must serve a listed requirement. |
| Sensitive logging/secrets | No bodies/tokens/passwords; user-secrets/env vars; ignored local files; review. |

## 10. Planning Review Checklist

- [x] All required features and security/business rules remain.
- [x] Out-of-scope features excluded.
- [x] Layered references are acyclic; Domain is provider/framework independent.
- [x] Frontend is separate in source and built into API `wwwroot` for production.
- [x] SQLite/MySQL selected by configuration; migrations stay in Infrastructure with provider-specific generation/application.
- [x] No generic repository; no per-entity repositories; no separate Unit of Work.
- [x] Money uses exact whole Rial (`Rial` value type backed by `long`) on both providers; APIs exchange only `{ amountRial, currency: "IRR" }`; clients display/input exact Toman without rounding and never send Toman to the API.
- [x] Checkout/cancellation/status transitions are transactional and concurrency-safe.
- [x] Cookie auth, CSRF, roles, ownership, validation, IDOR, and secret rules are explicit.
- [x] One optional cover per book uses local configurable storage; the database stores only nullable generated `CoverImagePath` (no binary/URL), API responses expose only derived nullable `coverImageUrl`, and no cloud/CDN/processing/gallery subsystem is introduced.
- [x] Admin create/edit uses multipart `metadata`+optional `coverImage` with authorization, CSRF, type/size/signature/decode validation, safe generated names, traversal prevention, static-only non-executable serving, Persian errors, and file-before-commit/reference-aware cleanup; deactivation retains covers and no release is deleted while referenced.
- [x] Frontend cover selection/preview/current/replace/remove and customer cover/placeholder/fallback display are included across admin and customer surfaces in Persian RTL, with development proxy and production persistence rules documented.
- [x] Persian-only UI is release-blocking: `lang="fa" dir="rtl"` on every page, Bootstrap 5 RTL, bundled Vazirmatn, Persian copy/statuses/validation/errors/assistive text, `fa-IR` numerals, Persian-calendar dates, exact whole/fractional Toman display and input conversion over Rial, realistic Persian sample data, and a page-by-page localization audit with zero unintended English user-facing text.
- [x] Testing prioritizes auth, catalog/search/pagination, cart, orders, inventory, transitions, ownership, Rial/JSON money contract, Toman conversion edge cases, cover upload validation/security/lifecycle, and both providers; Playwright optional.
- [x] Seven documentation files and simple deployment instructions are specified for creation/update, including the Rial backend/Toman client money contract and cover storage/upload/deployment contract.
- [x] The cover feature is integrated into existing Phases 2, 4, 8, 9, and 10; no separate major phase is added.

## 11. Recommended First Task

Start **Phase 1, Tasks 1-2**: verify toolchain/package compatibility (including the decoder and WebP support), create the solution and six projects, move safe baseline settings into `src/Bookstore.Api`, update `.gitignore` including runtime uploads, remove the root placeholder project, and confirm the baseline builds. Then implement the `Rial` value type, JSON converter, and nullable `Book.CoverImagePath` at the start of Phase 2 before any endpoints. Do not implement features until foundation and Phase 2 migration isolation are verified.
