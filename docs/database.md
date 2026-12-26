# Database — Bookstore

## Rules

- Integer IDs for business entities (`int` PKs, identity/autoincrement); Identity user/role IDs are standard strings.
- Monetary columns `decimal(18,2)`; Toman only. `Price > 0`; totals/line totals `>= 0`.
- UTC `DateTime` values for all stored timestamps (no DB default time functions; set in services).
- Order status stored as string (`HasConversion<string>()`, max length 20).
- Soft deactivation only for books/categories; no application delete paths for them.
- Foreign keys enforced; SQLite `PRAGMA foreign_keys=ON` (enabled by EF provider) and MySQL InnoDB.
- Check constraints defined in EF configurations; no triggers/stored procedures.
- No custom value objects or provider-specific column types in shared configurations.

## Tables

### Identity (standard ASP.NET Core Identity tables)

`AspNetUsers` extends standard columns with:

- `FullName` — `nvarchar(150)`, required.

Standard tables retained: `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims`. Role names: `Customer`, `Admin`. Identity string key/foreign-key columns are capped at 255 characters (instead of the 450 default) so composite `utf8mb4` indexes stay within MySQL's 3072-byte index limit.

### Categories

| Column | Type | Constraints |
|---|---|---|
| Id | int | PK, identity |
| Name | string(100) | required, unique index |
| IsActive | bool | required, default true |
| CreatedAtUtc | DateTime | required |
| UpdatedAtUtc | DateTime | required |

### Books

| Column | Type | Constraints |
|---|---|---|
| Id | int | PK, identity |
| Title | string(200) | required, indexed |
| Author | string(150) | required |
| Description | string(4000) | required |
| Price | decimal(18,2) | required; check `Price > 0` |
| CategoryId | int | FK → Categories(Id), Restrict; indexed |
| StockQuantity | int | required; check `StockQuantity >= 0` |
| CoverImagePath | string(255) | nullable (relative URL `/uploads/covers/{file}`) |
| IsActive | bool | required, default true, indexed |
| CreatedAtUtc | DateTime | required |
| UpdatedAtUtc | DateTime | required |

### Carts

| Column | Type | Constraints |
|---|---|---|
| Id | int | PK, identity |
| UserId | string | FK → AspNetUsers(Id), Cascade; unique index (one cart per user) |
| CreatedAtUtc | DateTime | required |
| UpdatedAtUtc | DateTime | required |

### CartItems

| Column | Type | Constraints |
|---|---|---|
| Id | int | PK, identity |
| CartId | int | FK → Carts(Id), Cascade; indexed |
| BookId | int | FK → Books(Id), Restrict; indexed |
| Quantity | int | required; check `Quantity > 0` |
| Unique | — | unique (`CartId`, `BookId`) |

### Orders

| Column | Type | Constraints |
|---|---|---|
| Id | int | PK, identity |
| UserId | string | FK → AspNetUsers(Id), Restrict; indexed |
| Status | string(20) | required, indexed; values from `OrderStatus` |
| TotalAmount | decimal(18,2) | required; check `TotalAmount >= 0` |
| CreatedAtUtc | DateTime | required, indexed |
| UpdatedAtUtc | DateTime | required |

### OrderItems

| Column | Type | Constraints |
|---|---|---|
| Id | int | PK, identity |
| OrderId | int | FK → Orders(Id), Cascade; indexed |
| BookId | int | FK → Books(Id), Restrict; indexed |
| BookTitle | string(200) | required; snapshot |
| UnitPrice | decimal(18,2) | required; snapshot; check `UnitPrice >= 0` |
| Quantity | int | required; check `Quantity > 0` |
| LineTotal | decimal(18,2) | required; check `LineTotal >= 0` |

### OrderStatusHistories

| Column | Type | Constraints |
|---|---|---|
| Id | int | PK, identity |
| OrderId | int | FK → Orders(Id), Cascade; indexed |
| FromStatus | string(20) | nullable (null for initial creation) |
| ToStatus | string(20) | required |
| ChangedByUserId | string | required; FK → AspNetUsers(Id), Restrict |
| ChangedAtUtc | DateTime | required |
| Note | string(500) | nullable (admin status change note) |

## Relationships and Delete Behavior

- Category 1 → N Books (Restrict; categories not hard-deleted).
- Book 1 → N CartItems (Restrict), OrderItems (Restrict).
- User 1 → 1 Cart (Cascade), 1 → N Orders (Restrict), 1 → N OrderStatusHistories (Restrict).
- Cart 1 → N CartItems (Cascade).
- Order 1 → N OrderItems (Cascade), OrderStatusHistories (Cascade).
- Deleting users/books/categories is not exposed through the API; restrictions protect history.

## Constraints and Indexes

Unique: `Category.Name`; `Cart.UserId`; `(CartId, BookId)`. Indexes: `Book.CategoryId`/`IsActive`/`Title`; `Order.UserId`/`Status`/`CreatedAtUtc`; `CartItem.CartId`/`BookId`; `OrderItem.OrderId`/`BookId`; `OrderStatusHistory.OrderId`. Checks: `Book.Price > 0`, `Book.StockQuantity >= 0`, `CartItem.Quantity > 0`, `Order.TotalAmount >= 0`, `OrderItem.UnitPrice >= 0`, `OrderItem.Quantity > 0`, `OrderItem.LineTotal >= 0`.

## Soft Deactivation Semantics

- Inactive book: excluded from public list/details; cannot be added to cart; existing cart items marked unavailable and checkout rejects; existing orders remain valid.
- Inactive category: all its books are excluded from public catalog/filtering; books remain stored; reactivation restores visibility. Public `/categories` returns active categories only.
- Book create/update requires the target category to be active; an edit may retain the book's current inactive category unchanged, but switching to an inactive category is rejected.
- Admin lists include inactive records for management.

## Providers and Migrations

Configuration keys:

```json
"Database": { "Provider": "Sqlite" },
"ConnectionStrings": {
  "Sqlite": "Data Source=bookstore.dev.db",
  "MySql": ""
}
```

- `Database:Provider` accepts `Sqlite` or `MySql` (case-insensitive); unknown values fail startup.
- SQLite default for development; MySQL for production via environment variables `Database__Provider=MySql` and `ConnectionStrings__MySql=...`.
- Migrations are provider-specific:
  - `SqliteBookstoreDbContext` → `src/Bookstore.Infrastructure/Data/Migrations/Sqlite` (namespace `Bookstore.Infrastructure.Data.Migrations.Sqlite`)
  - `MySqlBookstoreDbContext` → `src/Bookstore.Infrastructure/Data/Migrations/MySql`
- Commands (full list in `deployment.md`):
  - `dotnet ef migrations add InitialCreate --project src/Bookstore.Infrastructure --startup-project src/Bookstore.Api --context SqliteBookstoreDbContext --output-dir Data/Migrations/Sqlite`
  - `dotnet ef migrations add InitialCreate --project src/Bookstore.Infrastructure --startup-project src/Bookstore.Api --context MySqlBookstoreDbContext --output-dir Data/Migrations/MySql`
  - `dotnet ef database update --project src/Bookstore.Infrastructure --startup-project src/Bookstore.Api --context SqliteBookstoreDbContext`
  - `dotnet ef database update ... --context MySqlBookstoreDbContext` with `Database__Provider=MySql`.
- `Microsoft.EntityFrameworkCore.Design` is added to `Bookstore.Api` (startup project) with `PrivateAssets=all`; `dotnet-ef` global/local tool recorded in docs.
- `DatabaseInitializer` hosted service (runs on app start, never during EF design-time): if `Database:ApplyMigrationsOnStartup` is true (Development default true; Production default false), calls `Database.MigrateAsync()` on the selected context; then seeds roles, optional admin from configuration, and Development sample catalog when `SeedData:Enabled` is true and environment is Development. Seeding is idempotent.
- MySQL strings use `utf8mb4` and case-insensitive-compatible collation; search/filter behavior verified in Phase 9.

## Inventory and Transaction Rules

**Order creation (`POST /orders`)** — one transaction:

1. Load current user's cart with items and referenced books/categories; reject empty cart (400).
2. Validate every item: book active, category active, quantity > 0, stock ≥ quantity; reject with 409 and rollback.
3. Compute prices/totals from current `Book.Price`; build `Order` (`Pending`, total) and `OrderItems` snapshots (`BookId`, `BookTitle`, `UnitPrice`, `Quantity`, `LineTotal`).
4. For each item execute conditional decrement: `Books.Where(b => b.Id == id && b.StockQuantity >= qty).ExecuteUpdateAsync(s => s.SetProperty(b => b.StockQuantity, b => b.StockQuantity - qty))`; if affected rows ≠ 1 → throw conflict/rollback.
5. Add initial `OrderStatusHistory` (`null → Pending`, user ID, UTC now), remove cart items, `SaveChangesAsync`, commit.
6. Any failure rolls back order, items, history, stock, and cart changes; no partial checkout.

**Customer cancellation / admin transitions** — one transaction:

1. Load order with items; verify existence and ownership (customer) or admin role (controller policy); verify transition with `OrderStatusRules` and actor rules (customer only `Pending`; admin cancel only `Pending`/`Confirmed`).
2. Execute conditional status update: `Orders.Where(o => o.Id == id && o.Status == expectedOldStatus)` set new status/`UpdatedAtUtc`; affected rows must be 1 else conflict (prevents double restore under concurrency).
3. If new status is `Cancelled`, restore each item's quantity via conditional-free increment inside the transaction (guarded by the single successful transition); insert history row with actor ID and optional note.
4. `SaveChangesAsync`, commit. A second cancellation attempt sees `Cancelled` and returns 409 without restoring stock.

**Cart** operations validate active book/category and resulting quantity `1..available stock`; backend computes line totals/total from current DB prices.

## Seed Data

- Roles: `Customer`, `Admin` (always ensured).
- Admin: if `Admin:Email` and `Admin:Password` configured and no user with that email exists, create Admin identity with `FullName` from `Admin:FullName` (default `مدیر فروشگاه`). If only one of email/password is set, log warning and skip; never log the password.
- Development sample data (`SeedData:Enabled=true` only): 4 Persian categories (e.g., رمان، شعر، تاریخ، کودک و نوجوان) and 6–8 Persian sample books with varied prices (Toman), stock, descriptions, no covers. No sample customers.
