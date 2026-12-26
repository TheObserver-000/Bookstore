# Implementation Plan — Bookstore

## Development Workflow (Mandatory for Every Phase)

1. Work on one phase at a time. Never implement all features at once.
2. Inspect existing code before modifying files.
3. Follow the architecture, naming, and folder conventions in this plan.
4. Do not overwrite working code without a reason.
5. Keep each task small and verifiable; do not expand scope.
6. Build the backend after major backend changes (`dotnet build`).
7. Run relevant tests after each feature; fix failures before proceeding.
8. Never claim a feature works without verifying it (build/test/API/browser as applicable).
9. Do not silently skip failed tests; do not commit secrets.
10. Update documentation/decisions when architectural decisions change.
11. Avoid unnecessary dependencies and duplicated functionality.
12. Commit only if the user explicitly authorizes commits; otherwise leave changes for review.

**Phase completion report template (required at end of each phase):**

```text
Phase N — Completion Report
Implemented features:
Modified and created files:
Build results:
Test results:
Known issues:
Remaining tasks:
```

A phase is complete only when all acceptance criteria are met and the report is produced.

## Phase Summary and Dependencies

```text
P1 Foundation
  └─ P2 Domain & Database
       └─ P3 Auth & Authorization
            └─ P4 Books & Categories
                 └─ P5 Shopping Cart
                      └─ P6 Orders & Inventory
                           └─ P7 Admin Order Management & Dashboard
                                └─ P8 Frontend Implementation
                                     └─ P9 Testing & Stabilization
                                          └─ P10 Documentation & Deployment
```

Each phase depends on all earlier phases. Tests are added incrementally in the phase that introduces the behavior; Phase 9 completes gaps and performs full-system/provider/browser verification rather than re-implementing features.

---

### Phase 1 — Project Foundation

**Objective:** Replace the minimal root scaffold with a buildable solution skeleton, two test projects, Vite RTL frontend skeleton, baseline configuration, and documentation structure.

**Dependencies:** None.

**Implementation tasks:**

1. Inspect installed `dotnet --info`, Node/npm versions, existing workspace files, and NuGet/npm connectivity.
2. Verify compatible stable package families for the selected target (`net10.0` baseline): EF Core, SQLite provider, MySQL provider (prefer Pomelo if stable for EF Core 10, else Oracle provider), Identity EF Core, Design, Swashbuckle, xUnit/Mvc.Testing, Vite/Bootstrap/Vazirmatn. Record exact versions in `docs/technical-decisions.md`; stop and document if a required stable MySQL provider cannot be found.
3. Create `Bookstore.sln` at repo root; create `src/Bookstore.{Domain,Application,Infrastructure,Api}` and `tests/Bookstore.{UnitTests,IntegrationTests}`; add all to solution.
4. Set project references per Section 2.2; add only required packages per project; ensure Domain has none and Application references EF Core/logging abstractions only.
5. Remove root scaffold (`Bookstore.csproj`, `Program.cs`, root `appsettings.json`, `appsettings.Development.json`, `Properties/`, stale `bin/`, `obj/`) after the new API project exists; configure API `launchSettings.json` for `http://localhost:5117` and `https://localhost:7002;http://localhost:5117`.
6. Add baseline configuration: `Database:Provider=Sqlite`, `ConnectionStrings:Sqlite`, `Cors:AllowedOrigins`, `Storage:CoversPath=App_Data/covers`, `RateLimiting:Auth`, `Swagger:Enabled`, `SeedData:Enabled`, `Database:ApplyMigrationsOnStartup`, logging; Development file non-secret.
7. Scaffold `client/` with Vite Vanilla ES-module template; add `bootstrap`, `bootstrap-icons`, `vazirmatn`; configure package scripts (`dev`, `build`, `preview`); import `bootstrap/dist/css/bootstrap.rtl.min.css`, Bootstrap JS bundle, Bootstrap Icons, Vazirmatn, and `src/css/main.css`; set `index.html` `lang="fa" dir="rtl"` and a minimal Persian shell.
8. Configure Vite dev server port 5173 and proxy `/api` and `/uploads` to `http://localhost:5117`; configure build `outDir: '../src/Bookstore.Api/wwwroot'`, `emptyOutDir: true`; verify `npm run build` output location.
9. Create minimal `Program.cs` wiring controllers/OpenAPI placeholders and a health endpoint `GET /api/v1/health` (`{ status: "ok" }`); confirm API starts on 5117 and Vite dev server proxies health.
10. Create `docs/` by materializing Appendices A–G and Section 6; update `README.md` from Appendix G.
11. Update `.gitignore`: `bin/`, `obj/`, IDE, `node_modules/`, `client/dist/`, `src/Bookstore.Api/wwwroot/`, `App_Data/`, `*.db`, `*.db-shm`, `*.db-wal`, `logs/`, `.env`, `appsettings.*.local.json`; stop ignoring non-secret `appsettings.Development.json`; keep `.kilo/` decision explicit (ignored or tracked, consistent).
12. Add `src/Bookstore.Api/wwwroot/.gitkeep` only if needed before build (build output ignored).

**Expected files/components:** `Bookstore.sln`, six `.csproj` files, `src/Bookstore.Api/Program.cs` + config + launch settings, `src/Bookstore.Infrastructure/DependencyInjection.cs` stub, `client/{index.html,package.json,vite.config.js,src/css/main.css,src/js/main.js}`, `docs/*`, `README.md`, `.gitignore`.

**Acceptance criteria:**

- `dotnet build Bookstore.sln` succeeds; solution contains exactly four backend + two test projects.
- Domain has no project/package references to EF/ASP.NET; no circular references.
- `dotnet run --project src/Bookstore.Api` starts; `GET /api/v1/health` returns 200.
- `npm install` and `npm run dev` in `client/` serve a Persian RTL page; proxied health call works.
- `npm run build` writes to `src/Bookstore.Api/wwwroot`.
- Docs and README exist and match this plan; no secrets committed.

**Required tests:** Build verification; smoke check of health endpoint and Vite proxy. Add one passing placeholder unit test and one passing integration smoke test (or defer integration test content to Phase 2/3 only if project compiles with a single basic test) so both test projects run.

**Risks and mitigations:**

- .NET/MySQL provider version mismatch → Phase 1 verification gate; document exact supported combination before Phase 2.
- Vite output wiping files → covers stored in `App_Data/covers`, not `wwwroot`; `wwwroot` is generated only.
- Root scaffold leftovers causing build ambiguity → remove root csproj/Program/Properties after new project creation.

---

### Phase 2 — Domain and Database

**Objective:** Implement business entities, rules, EF Core model, SQLite/MySQL contexts and migrations, identity persistence model, and seed infrastructure.

**Dependencies:** Phase 1.

**Implementation tasks:**

1. Implement Domain entities under `Domain/Entities`: `Book`, `Category`, `Cart`, `CartItem`, `Order`, `OrderItem`, `OrderStatusHistory`; `Domain/Enums/OrderStatus`.
2. Implement Domain rules:
   - `OrderStatusRules`: `CanTransition(from, to)`, `CanCustomerCancel(status)`, `CanAdminCancel(status)`.
   - `PricingRules`: validate quantity > 0/price > 0; `CalculateLineTotal`, `CalculateOrderTotal` using decimal.
   - `InventoryRules`: `CanReduce(stock, quantity)` / guard for non-negative stock.
3. Add `ApplicationUser : IdentityUser` with `FullName` in Infrastructure/Identity.
4. Implement `IBookstoreDbContext` in Application and `BookstoreDbContext` base in Infrastructure/Data deriving from `IdentityDbContext<ApplicationUser, IdentityRole, string>`; add DbSets and apply configurations in `OnModelCreating`.
5. Add EF configurations in `Data/Configurations`: tables, keys, relationships/delete behaviors, unique indexes, check constraints, decimal precision, string lengths, status string conversion, UTC values.
6. Implement `SqliteBookstoreDbContext` and `MySqlBookstoreDbContext` derived contexts; implement `DependencyInjection.cs` provider selection and validation, register selected context + `IBookstoreDbContext` + Identity stores; add `DatabaseInitializer` hosted service.
7. Configure SQLite default connection and MySQL connection/provider branch; verify DI resolution with both provider settings without requiring MySQL at design time for SQLite.
8. Create SQLite migration (`InitialCreate`) in `Data/Migrations/Sqlite`; create MySQL migration in `Data/Migrations/MySql`; verify SQLite `database update` creates all tables/constraints; verify MySQL migration applies to a real MySQL instance when available (or record as Phase 9 gate with migration script inspection).
9. Implement role/admin/development seeding logic in `DatabaseInitializer` (roles always; admin from config if set; dev categories/books only in Development with `SeedData:Enabled=true`); ensure idempotency and no password logging.
10. Add `dotnet-ef` usage notes; ensure `Microsoft.EntityFrameworkCore.Design` in API startup project and tooling works without running the app.

**Expected files/components:** `Domain/Entities/*.cs`, `Domain/Enums/OrderStatus.cs`, `Domain/Rules/*.cs`, `Application/Interfaces/IBookstoreDbContext.cs`, `Infrastructure/Identity/ApplicationUser.cs`, `Infrastructure/Data/BookstoreDbContext.cs`, `Infrastructure/Data/{Sqlite,MySql}BookstoreDbContext.cs`, `Infrastructure/Data/Configurations/*.cs`, migration folders/snapshots, `Infrastructure/DependencyInjection.cs`, `Infrastructure/Identity/DatabaseInitializer.cs`, updated `Program.cs` DI.

**Acceptance criteria:**

- SQLite migration applies from an empty database; all expected tables, FKs, unique indexes, and check constraints exist.
- MySQL migration applies to a real MySQL 8+ instance (or Phase 9 verified; migration generated without provider errors).
- Provider switch changes only configuration; Domain/Application contain no provider references.
- `IBookstoreDbContext` resolves for both configured providers; invalid provider fails clearly.
- Seeding runs once, creates roles and configured admin, and creates Development sample data only when enabled.
- Domain rules compile without EF/ASP.NET dependencies.

**Required tests:**

- Unit tests: all valid/invalid transitions, customer/admin cancel eligibility, order total/line total calculations, quantity/price/inventory validation.
- Integration check: SQLite migration + seed run against a temp database; provider selection test for `Sqlite`/`MySql` (MySQL connection attempt can be gated); persistence round-trip of a seeded book/category.
- MySQL gated check: apply migrations and query tables (can be finalized in Phase 9 against configured instance).

**Risks and mitigations:**

- EF migration discovery mixing providers → separate derived contexts and namespaces/output dirs; always pass `--context`.
- Check constraints/utf8mb4 differences → verify generated SQL; run real MySQL test.
- Design-time host executing seed/migrate → hosted service runs only on app start, not EF tooling.
- Decimal precision loss → explicit `HasPrecision(18,2)` and decimal tests.

---

### Phase 3 — Authentication and Authorization

**Objective:** Deliver cookie-based Identity authentication, roles, CSRF, rate limiting, and admin bootstrap endpoints/configuration.

**Dependencies:** Phase 2.

**Implementation tasks:**

1. Configure `AddIdentityCore<ApplicationUser>` (or `AddIdentity` without UI) with `AddRoles<IdentityRole>`, EF stores for selected context, `AddSignInManager`, and cookie authentication; configure password policy and cookie `HttpOnly`, `SameSite=Lax`, `SecurePolicy` by environment, expiry/remember-me, and cookie events returning 401/403 Problem Details (no redirects).
2. Configure authorization policies/roles (`Customer`, `Admin`); ensure role seeding runs before admin creation.
3. Implement Application DTOs/interface (`RegisterRequest`, `LoginRequest`, `UserDto`, `IAuthService`) and Infrastructure `AuthService` using `UserManager`/`SignInManager`: register (assign `Customer`, sign in, log failures without secrets), login (rate-limit aware, log failed attempts), logout, current user, roles retrieval.
4. Add `AuthController` endpoints `/auth/csrf`, `/auth/register`, `/auth/login`, `/auth/logout`, `/auth/me`; keep controller thin.
5. Configure Antiforgery (`X-CSRF-TOKEN` header, cookie name `Bookstore.Antiforgery`, `HttpOnly`, SameSite Lax) and apply global auto-validation for unsafe methods; exempt only `GET` requests and ensure `/auth/csrf` issues token via `IAntiforgery.GetAndStoreTokens`.
6. Configure built-in rate limiter for login/register per IP with configurable `RateLimiting:Auth`; return 429 Problem Details.
7. Configure CORS policy from `Cors:AllowedOrigins` with credentials and allowed headers (`Content-Type`, `X-CSRF-TOKEN`); ensure dev proxy is primary path.
8. Add authentication/authorization middleware order, request logging/no-sensitive logging, and verify admin seeding from `Admin:Email`/`Admin:Password`.
9. Add basic exception handling middleware/Problem Details baseline early so auth errors are consistent; full mapping refined as services appear.

**Expected files/components:** `Application/DTOs/Auth/*.cs`, `Application/Interfaces/IAuthService.cs`, `Infrastructure/Services/AuthService.cs`, `Infrastructure/Identity/DatabaseInitializer.cs` updates, Api `Extensions/IdentityExtensions.cs` + `Extensions/AntiforgeryExtensions.cs`, `Controllers/AuthController.cs`, `Program.cs` pipeline updates, config keys.

**Acceptance criteria:**

- Register creates a Customer, signs in, sets cookie; duplicate email rejected.
- Login/logout/me work; auth persists across requests; CSRF token required for unsafe requests.
- Anonymous access to protected endpoints returns 401 Problem Details; customer accessing admin endpoints returns 403; admin access works.
- Failed logins are logged without password; rate limiting returns 429 after configured threshold.
- Admin seeded from config; no admin self-registration path exists.

**Required tests (integration, SQLite temp DB + cookie/CSRF helper):**

- Registration success/duplicate/validation; login success/failure; logout; `/me` auth/anonymous.
- CSRF missing/invalid returns 400; valid header succeeds.
- Customer cannot call admin endpoint (403); anonymous gets 401.
- Seeded admin can call an admin-only placeholder/protected route.
- Auth rate limit test with low configured limit returns 429.
- Failed login does not expose whether email exists beyond generic 401 (document behavior).

**Risks and mitigations:**

- Antiforgery identity binding invalidates token after login/logout → client refresh rule and integration helper; document in API/frontend.
- Cross-origin cookie issues → Vite proxy; cookie config verified in dev browser.
- Rate limiter interfering with tests → configurable permit limit in test factory.

---

### Phase 4 — Books and Categories

**Objective:** Implement public catalog/search/filter/pagination and admin book/category/inventory/cover management.

**Dependencies:** Phase 3.

**Implementation tasks:**

1. Implement DTOs/requests/validators for public and admin books/categories, `PagedResult<T>`, common exceptions (`NotFoundException`, `ValidationException`, `ConflictException`).
2. Implement `CategoryService`: list active (public), list all (admin), create/update with trimmed unique name, activation toggle; preserve at least no application deletes.
3. Implement `BookService`: public list (active + active category, title `Contains`, category filter, pagination, stable ordering), public details (404 inactive/inactive category), admin list/details, create/update rules (active category; retain current inactive category only on update), inventory set, activation toggle.
4. Implement `IBookCoverStorage` + `LocalBookCoverStorage`: directory creation under `Storage:CoversPath`; validate ≤ 2 MB, extension/content-type JPEG/PNG/WebP, basic magic bytes, non-empty; generate GUID filename; save/replace/delete; return `/uploads/covers/{file}`; clean up orphan on failure.
5. Add `BookService` cover operations: upload/replace/remove (DB update + file cleanup after successful save; ignore missing old file).
6. Add controllers: `BooksController` (public GET list/details), `CategoriesController` (public GET), `AdminBooksController`, `AdminCategoriesController` with role authorization and thin actions.
7. Configure static file provider in API mapping `/uploads/covers` to `Storage:CoversPath` (with safe content types, no directory browsing), separate from SPA static files.
8. Update exception middleware to map common exceptions/validation to Problem Details and status codes; ensure production hides internals.
9. Verify deactivated book/category visibility and cart-related invariants at service boundaries (cart implementation follows in Phase 5).

**Expected files/components:** Application `DTOs/Books/*`, `DTOs/Categories/*`, `DTOs/Common/PagedResult.cs`, `Services/BookService.cs`, `Services/CategoryService.cs`, `Interfaces/IBookCoverStorage.cs`, `Validators/*`, `Common/Exceptions/*`; Infrastructure `Services/LocalBookCoverStorage.cs`; Api controllers and static-file extension/config.

**Acceptance criteria:**

- Public catalog returns only active books in active categories; search/filter/pagination work and validate inputs.
- Admin can create/edit/activate/deactivate books and categories, set inventory, upload/replace/remove valid covers; invalid files rejected with 400 and no file saved.
- Inactive category hides its books publicly; inactive book hidden and cannot be fetched publicly.
- Inventory never negative; price/category/name validations enforced server-side.
- No hard delete endpoints for books/categories.

**Required tests (integration + unit/validators):**

- Public listing/search (Persian title substring)/category filter/pagination validation and empty results.
- Inactive book/category hidden from public endpoints; admin sees them.
- Admin book create/update/inventory/activation; category create/update/duplicate/activation.
- Cover upload JPEG/PNG/WebP success, invalid type/size/magic failure, replace removes old file, delete clears path.
- Authorization: anonymous 401, customer 403 on admin endpoints.
- Unit/validator tests for request rules where useful (lengths, price, stock).

**Risks and mitigations:**

- File upload spoofing/path traversal → generated names, extension+MIME+magic checks, storage outside webroot, size limit.
- SQLite/MySQL string search differences for Persian → use `Contains` (LIKE) verified on both providers; document collation behavior.
- Orphan files on DB failure → save DB first/track old file, cleanup after commit; best-effort delete old; tests cover normal paths.

---

### Phase 5 — Shopping Cart

**Objective:** Implement persistent per-user cart with server-calculated prices and stock validation.

**Dependencies:** Phase 4.

**Implementation tasks:**

1. Implement cart DTOs and `CartService`: get-or-create cart for current user, retrieve cart (empty result if none), add item (increment existing), set quantity, remove item; compute line totals/total/current availability from DB prices and stock.
2. Enforce rules: book exists, book active, category active, quantity > 0, resulting quantity ≤ current stock; reject invalid with 404/409/400 as appropriate; never accept client prices/user IDs/totals.
3. Implement cart retrieval mapping including `isAvailable` and current stock; leave unavailable items visible but flagged; do not silently mutate quantities.
4. Add `CartController` with `[Authorize]`; all methods use claims user ID only.
5. Log relevant cart failures at appropriate level without sensitive data (not required to log normal cart operations).

**Expected files/components:** `Application/DTOs/Cart/*`, `Services/CartService.cs`, `Validators/CartValidators.cs`; Api `Controllers/CartController.cs`.

**Acceptance criteria:**

- Cart persists in DB across requests and is unique per user.
- Add/increment/update/remove/get work; totals always recalculated by backend.
- Users access only their own cart; no API input for user/cart ownership.
- Inactive/out-of-stock/invalid quantity requests rejected or flagged; quantities never exceed stock.

**Required tests (integration):**

- Add new item, increment existing, update quantity, remove item, empty cart retrieval.
- Invalid quantity (0/negative/non-int), nonexistent/inactive book, inactive category, quantity > stock rejected.
- Two users have independent carts; one cannot affect the other.
- Price change in DB immediately reflected in cart response total; client-supplied extra fields ignored.
- Authorization: 401 anonymous.

**Risks and mitigations:**

- Race between add/update and stock change → checkout revalidates under transaction; cart only pre-validates.
- Cart item referencing deactivated book → flagged unavailable; checkout rejects; tests cover.

---

### Phase 6 — Orders and Inventory

**Objective:** Implement transactional checkout, order snapshots, customer order viewing/cancellation, inventory reduction/restoration, and status history.

**Dependencies:** Phase 5.

**Implementation tasks:**

1. Implement order DTOs (`OrderSummaryDto`, `OrderDetailsDto`, `OrderItemDto`, status history DTO) and `OrderService` creation/listing/details/cancel methods.
2. Implement order creation transaction exactly as Section 4.6: load cart; validate all items; calculate totals from current prices; conditional stock decrements; create Order/OrderItems/initial history; clear cart; save/commit. Use `IBookstoreDbContext.Database.BeginTransactionAsync` (via EF abstraction exposing `DatabaseFacade` or a small `BeginTransactionAsync` method on `IBookstoreDbContext` to keep provider-neutral; choose the smallest interface method).
3. Implement order queries: own list paginated newest first; own details with items/history, 404 for other users; include item cover URL from current Book.
4. Implement customer cancel: ownership + `Pending` + `OrderStatusRules.CanCustomerCancel`; conditional status update; restore inventory once; insert history with note null; transaction/rollback semantics.
5. Log order creation and status changes with order ID/user ID/status (no sensitive data).
6. Add `OrdersController` endpoints (`POST /`, `GET /`, `GET /{id}`, `POST /{id}/cancel`) with `[Authorize]`.
7. Ensure order item snapshots survive book deactivation/price changes; existing orders remain readable.

**Expected files/components:** `Application/DTOs/Orders/*`, `Services/OrderService.cs`, `Application/Interfaces/IBookstoreDbContext.cs` transaction support, Api `Controllers/OrdersController.cs`, logging.

**Acceptance criteria:**

- Order creation is atomic; failed item validation/stock conflict leaves no order, no stock change, cart unchanged.
- Stock decremented by exact quantities; no overselling under guarded update; totals correct with decimal/Toman.
- Order items preserve snapshot title/price; deactivating/repricing book later does not change past orders.
- Customers view only own orders (404 otherwise); cancel only own Pending; cancellation restores stock exactly once and records history; second cancel rejected.
- Every status change has history (including initial Pending).

**Required tests (unit + integration):**

- Integration: successful checkout from cart clears cart, creates order/items/history, decrements stock, total matches prices.
- Empty cart 400; inactive/unavailable item 409 with rollback; quantity > stock 409; concurrent/last-copy guard test (sequential/guarded assertion; MySQL concurrency in Phase 9).
- Order list/details ownership 404; anonymous 401.
- Cancellation: Pending succeeds/restores stock once/history row; second cancel 409/no second restore; Confirmed/Shipped/Delivered cancel rejected for customer.
- Persistence: order/items/history/stock stored in DB; deactivation/price change does not alter snapshots.
- Unit tests already cover pricing/transition rules; add service-level edge tests as needed.

**Risks and mitigations:**

- `ExecuteUpdateAsync` inside transaction and change tracker staleness → perform conditional updates deliberately, avoid relying on stale tracked stock; integration tests verify persisted values.
- SQLite locking under parallel checkouts → keep transactions short; map DB concurrency failure to 409/500 safely; test MySQL concurrency in Phase 9.
- Double-restore race → conditional status update guard + single transaction; test double cancel.
- Provider-neutral transaction API → minimal method on `IBookstoreDbContext` or expose EF `DatabaseFacade` from the interface; no separate UoW abstraction.

---

### Phase 7 — Admin Order Management and Dashboard

**Objective:** Complete admin order listing/details/status transitions and simple dashboard summary with authorization and history.

**Dependencies:** Phase 6.

**Implementation tasks:**

1. Implement `AdminOrderService`/extend `OrderService` with admin list (status filter/pagination, newest first, customer name/email), details (customer, items, full history), and status change.
2. Implement admin status change: validate target enum; enforce `OrderStatusRules.CanTransition`; enforce admin cancel restriction (Pending/Confirmed); use same transactional conditional update + history + inventory restoration (only for cancellation); optional `note` ≤ 500; return updated details; 409 invalid transition/conflict.
3. Implement `DashboardService` counts (books active/total, categories active/total, customers count, orders total/by status) using EF queries; no analytics.
4. Add `AdminOrdersController` and `AdminDashboardController` with `[Authorize(Roles = "Admin")]`.
5. Verify customer cannot call admin status endpoints (403); admin can view all orders and change statuses; log status changes.
6. Add frontend-needed admin DTO fields consistently (customer, history actor/note).

**Expected files/components:** `Application/DTOs/Admin/*`, `Services/AdminOrderService.cs` (or admin methods in OrderService), `Services/DashboardService.cs`, Api `Controllers/AdminOrdersController.cs`, `Controllers/AdminDashboardController.cs`.

**Acceptance criteria:**

- Admin sees all orders with filtering/pagination and full details/history.
- Valid transitions succeed and are recorded; invalid transitions/terminal changes return 409 with no data change.
- Admin cancellation restores stock exactly once and records history; only Pending/Confirmed cancellable.
- Customers cannot access any admin endpoint or change order status.
- Dashboard counts match database state.

**Required tests (integration):**

- Admin order list pagination/status filter; details include items/history/customer.
- Valid transition chain (`Pending→Confirmed→Shipped→Delivered`), invalid jumps rejected, terminal transitions rejected, history row per accepted change with admin ID/note.
- Admin cancel Pending/Confirmed restores stock once; Shipped/Delivered cancel rejected.
- Concurrency/double transition guard: second request returns 409 without duplicate history/restock.
- Authorization: customer 403, anonymous 401 on all admin order/dashboard endpoints.
- Dashboard counts after seeded/created data.

**Risks and mitigations:**

- Duplicate transition logic between customer cancel/admin change → share one private transactional helper in OrderService to avoid drift; tests cover both paths.
- Status filter invalid enum → 400 validation.

---

### Phase 8 — Frontend Implementation

**Objective:** Build the complete Persian RTL SPA for all customer and admin pages connected to the API.

**Dependencies:** Phases 3–7 (all required APIs).

**Design/styling:** Follow the approved **UI Design Direction — Bookstore** section in `docs/technical-decisions.md` (palette tokens, radius, shadow, typography, RTL, accent rules, admin density) for all layout, page, component, and verification work.

**Implementation tasks:**

1. Finalize shared RTL layout (`index.html`, layout component): header with brand, nav links (خانه، کتاب‌ها، سبد خرید، سفارش‌های من، حساب کاربری، مدیریت for admin), login/logout/register links, cart item count badge, responsive mobile collapse, footer; Vazirmatn/Bootstrap RTL/Icons styling per the UI Design Direction tokens.
2. Implement core modules: `api.js` (base `/api/v1`, credentials, JSON/multipart, CSRF cache/refresh/retry, Problem Details parsing, 401/403 handling), `auth.js` (`/me` bootstrap, login/register/logout, role helpers, CSRF refresh), `router.js` (routes, History API, guards, not-found), `format.js` (Toman/Persian dates/status labels), `ui.js` (alerts/toasts/confirmation).
3. Implement shared components: `bookCard.js` (cover placeholder, title, author, price, category, availability, details link), `pagination.js`, `states.js` (loading spinner, empty, error+retry).
4. Customer pages:
   - Homepage: hero/intro, category links, featured/new books from public API.
   - Catalog: search input, category filter, pagination, loading/empty/error states, URL query sync.
   - Book details: cover, title, author, category, price, availability, description, add-to-cart (auth-aware: prompt login if anonymous; quantity/stock feedback).
   - Login/Register: client validation, Persian errors, redirect/return URL.
   - Cart: item list with cover/title/price/quantity controls/remove, backend totals, unavailable warnings, proceed to checkout.
   - Checkout: summary, test-checkout notice (no payment/address), place order, disable while submitting, success → order details.
   - My Orders: paginated list with status badges and details link; Order Details: items/snapshots, totals, history, cancel button for Pending with confirmation.
   - Account: full name, email, roles, member info available, logout.
5. Admin pages:
   - Dashboard: summary cards/counts from API.
   - Book management: paginated table/filter/search, status/inventory/price, activate/deactivate, edit, cover status.
   - Create/Edit book: fields + validation, category select (active), create then optional cover upload; edit metadata, inventory section (separate endpoint), cover upload/replace/remove, activation.
   - Category management: list incl. inactive, create/edit modal/form, activation toggle, duplicate error display.
   - Order management: list with status filter/pagination, customer, total, details link.
   - Order details: customer/items/history, valid next-status actions only (derived from current status: valid transitions; cancel restriction for Pending/Confirmed), optional note, confirmation, refresh after change, conflict error display.
6. Wire all pages through `api.js`; no direct `fetch`, no price/total calculations in JS; all user-facing text Persian; RTL spacing/alignment checked.
7. Implement loading/empty/error/success states consistently; basic client validation for required/length/price/stock/quantity/password confirmation; server validation errors mapped into forms/alerts.
8. Ensure auth state updates layout (login/register ↔ logout/account/admin links); after login/register/logout refresh CSRF token and current user; handle 401 by clearing state and redirecting to login with return URL; 403 shows access-denied message.
9. Verify Vite build (`npm run build`) outputs to API `wwwroot`; verify production SPA fallback in Phase 10 (or API fallback route prepared).
10. Manual responsive check at desktop and mobile widths; RTL forms/tables/cards, and confirm UI conformance to the UI Design Direction tokens (no default Bootstrap blue, gradients, or heavy shadows).

**Expected files/components:** all files under `client/src/js/{core,components,pages,admin}`, `client/index.html`, `client/src/css/main.css`, `client/vite.config.js`, `client/package.json`, Vite build output.

**Acceptance criteria:**

- All 16 required pages render and function: customer 10 (home, catalog, book details, login, register, cart, checkout, my orders, order details, account), admin 6 (dashboard, books, create/edit book, categories, orders, order details/status).
- All user-facing text is Persian; every page is RTL; responsive on desktop/mobile.
- Frontend communicates only through backend APIs; prices/totals/statuses are server-authoritative.
- Full browser workflows work: browse/search/filter → login/register → add to cart → checkout → view order → cancel; admin login → manage book/category/inventory/cover → manage orders/status.
- Loading, empty, error, success states present; network/validation errors show Persian messages; no unhandled console errors.
- `npm run build` succeeds.

**Required tests:** No JS test framework is added (scope control). Required verification: manual browser checklist covering every page/workflow, auth guards, CSRF refresh, unavailable cart item, stock errors, 403/404 handling, desktop/mobile RTL; Vite production build succeeds. Record results in phase report; Phase 9 repeats end-to-end checks.

**Risks and mitigations:**

- CSRF token invalidation after auth changes → explicit refresh + one-time retry in `api.js`; test in browser.
- Router/SPA refresh 404 in production → API fallback configured in Phase 10; Vite dev handles fallback; use consistent route paths.
- Persian date/number formatting/browser support → `Intl` with `fa-IR` tested; fallback labels if format unavailable.
- Scope creep toward UI framework → strict vanilla modules/Bootstrap only.

---

### Phase 9 — Testing and Stabilization

**Objective:** Complete unit/integration coverage, verify SQLite and real MySQL behavior, perform end-to-end browser and security checks, and fix defects.

**Dependencies:** Phase 8.

**Implementation tasks:**

1. Review and complete unit tests for Domain rules and important service/validator logic: totals, quantities, inventory, all transitions, customer/admin cancellation, pricing decimal behavior.
2. Complete integration tests using `WebApplicationFactory<Program>` with temp-file SQLite and real migrations; implement test helpers for authenticated clients, cookie handling, CSRF token fetch/header, multipart uploads, DB scoping/assertions.
3. Cover required integration workflows: registration/login/logout/me, role authorization, public listing/search/filter/pagination, admin book/category management, cover validation, cart operations, order creation, inventory reduction, order cancellation/restoration once, ownership, status transitions/history, dashboard counts, persistence, CSRF, rate limiting, provider selection.
4. Add/verify provider-switching test: run the critical workflow suite against MySQL using env-gated configuration (`BOOKSTORE_TEST_PROVIDER=MySql`, `BOOKSTORE_TEST_MYSQL_CONNECTION=...`), apply MySql migrations, verify catalog/cart/order/cancel persistence and constraints on a real MySQL 8+ instance. If no MySQL instance is available, document the exact command and leave the verification unchecked until run; do not claim it passed.
5. Verify SQLite and MySQL migrations both apply cleanly from empty databases; verify MySQL provider configuration works with only config changes.
6. Run security checks: anonymous/customer/admin matrix, CSRF missing/valid, rate limiting, upload rejection, production error responses hide stack traces, no sensitive logs, secure cookie settings in production config (inspect/log config), HTTPS redirection/HSTS configured.
7. Manual end-to-end browser verification of all Phase 8 workflows on desktop and mobile widths; check RTL, Persian labels, loading/empty/error/success states, console/network errors.
8. Run full `dotnet test` and `dotnet build`; fix all failures; do not skip failing tests. Record test counts/results in the report.
9. Review code for duplicated logic, unused abstractions/dependencies, architecture violations, and scope creep; refactor minimally where needed and re-run tests.

**Expected files/components:** tests under both test projects (`AuthTests`, `CatalogTests`, `AdminBookTests`, `CartTests`, `OrderTests`, `AdminOrderTests`, `ProviderTests`, helpers/factory), fixes in src/client as needed, docs updates for verified test commands/results.

**Acceptance criteria:**

- All unit and integration tests pass on SQLite.
- MySQL migrations and critical workflow tests pass against a real MySQL instance (verified, not assumed).
- Critical business rules and security checks have passing tests.
- No known high-severity security issues or major business logic defects remain.
- All required browser workflows work end to end; build is clean.

**Required tests:** The complete suites above; final commands recorded: `dotnet test Bookstore.sln`, provider-specific MySQL run command, manual browser checklist, optional `npm run build`.

**Risks and mitigations:**

- SQLite-only confidence → explicit MySQL gated suite and real-instance verification.
- Flaky concurrency tests → deterministic guarded-update tests; isolate parallelism; document MySQL concurrency check.
- Test pollution/seeding → temp DB per factory/collection, unique admin config, configurable rate limit.
- Time pressure causing scope cuts → prioritize business/security tests; do not add unrelated features.

---

### Phase 10 — Documentation and Deployment

**Objective:** Finalize documentation, production build/static hosting, provider switching instructions, HTTPS/security configuration, and backup/restore guidance.

**Dependencies:** Phase 9.

**Implementation tasks:**

1. Update `README.md` (overview, stack, structure, quick start, docs links, verified versions/commands from Phase 1/9).
2. Update all `docs/*.md` to match final implementation: verified package versions, actual commands/paths, API details, database/provider/migration notes, test counts/commands, decisions/trade-offs. Remove planning-only notes such as unverified placeholders.
3. Configure API production static hosting and SPA fallback: `UseStaticFiles` for `wwwroot`; fallback `MapFallbackToFile("index.html")` excluding `/api` and `/uploads`; ensure API 404s for unknown `/api/*` remain Problem Details; map `/uploads/covers` static provider from `Storage:CoversPath`.
4. Verify production frontend build: `cd client && npm ci && npm run build` → `src/Bookstore.Api/wwwroot`; `dotnet publish src/Bookstore.Api -c Release -o publish`; test serving SPA and deep-link refresh; confirm covers remain in `App_Data/covers` outside build output.
5. Configure production settings: `Database__Provider=MySql`, `ConnectionStrings__MySql`, `Admin__Email`/`Admin__Password` (first run only), `Storage__CoversPath` absolute/writable persistent path, `ASPNETCORE_ENVIRONMENT=Production`, HTTPS/HSTS/HTTPS redirection, CORS allowed origins if cross-origin, `Database__ApplyMigrationsOnStartup=false` default; ensure production error responses hide internals; verify no secrets committed and `.gitignore` covers local secrets/data.
6. Document migration commands for SQLite/MySQL, admin setup, user-secrets for development, environment variable table, production deployment steps (Kestrel or reverse proxy with forwarded headers if applicable), and verification checklist.
7. Document backup/restore: stop/consistent copy for SQLite or backup command; `mysqldump`/restore for MySQL; backup/restore of covers directory; backup before migrations.
8. Verify a new developer can follow README/docs from a clean checkout to run backend/client/tests; run production build and MySQL configuration check; record results.
9. Final plan checklist review and completion report.

**Expected files/components:** updated `README.md`, all `docs/*.md`, `src/Bookstore.Api/Program.cs` static/fallback/production config, config files/env examples/docs, deployment verification notes.

**Acceptance criteria:**

- Documentation is internally consistent and sufficient for setup, development, database switching, migrations, admin setup, testing, production build, deployment, and backup/restore.
- Production build serves the SPA with working deep links and API/uploads; no production secrets committed.
- Application runs against MySQL using only configuration/environment changes; migrations documented and verified.
- Backup/restore and migration command instructions exist and are accurate.
- All final review checklist items satisfied.

**Required tests/verification:** Clean setup walkthrough; `dotnet build -c Release`/`dotnet publish`; `npm ci && npm run build`; production-mode smoke test (SPA, API, auth cookie/CSRF over HTTPS or documented local equivalent, upload serve, deep links, MySQL startup); verify no secrets in git status/diff; documentation command accuracy.

**Risks and mitigations:**

- Build output overwriting runtime files → covers outside `wwwroot`; `App_Data` persistent path documented.
- Production config drift → env var table and smoke test; `appsettings.Production.json` contains no secrets.
- Stale docs → Phase 10 is a mandatory consistency pass, not optional.
- SPA fallback swallowing API 404s → exclude `/api`/`uploads`, test unknown API route returns Problem Details 404 not `index.html`.
