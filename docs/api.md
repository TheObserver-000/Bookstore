# API — Bookstore

Base path `/api/v1`; JSON camelCase; enums as declared strings; UTC ISO timestamps; decimal Toman values; no envelope; `PagedResult<T>` shape `{items,page,pageSize,totalCount,totalPages}` with defaults page 1 / pageSize 12 (max 50); Problem Details errors (`ValidationProblemDetails` for 400). Auth via Identity cookie; unsafe methods require antiforgery cookie + `X-CSRF-TOKEN` header; `GET /auth/csrf` issues token; refresh token after login/logout/register. Status codes 200/201/204/400/401/403/404/409/429/500. Customer ownership violations return 404. Admin routes require `Admin` role. Swagger in Development/configured.

## Conventions

- Base path: `/api/v1`; JSON camelCase; requests/responses `application/json` except multipart cover upload.
- Enums in JSON as strings with declared names (`"Pending"`, `"Confirmed"`, `"Shipped"`, `"Delivered"`, `"Cancelled"`); query enum binding is case-insensitive.
- Monetary values: JSON numbers (decimal) in Toman; client formats display.
- Timestamps: UTC ISO-8601 (`createdAtUtc`).
- Pagination response: `{ items, page, pageSize, totalCount, totalPages }`; defaults `page=1`, `pageSize=12` (max 50); invalid values → 400.
- No response envelope. Errors are Problem Details (`application/problem+json`), validation errors are `ValidationProblemDetails` with `errors` dictionary.
- Auth: Identity cookie (`credentials: 'include'`/same-origin). Unsafe methods (`POST`, `PUT`, `PATCH`, `DELETE`) require antiforgery cookie + `X-CSRF-TOKEN` header; `GET /api/v1/auth/csrf` returns `{ token }` and sets the cookie. Token must be refreshed after login/logout/register.
- Status codes: 200 OK, 201 Created (with `Location` where useful), 204 No Content for cart item removal, 400 validation/CSRF, 401 unauthenticated, 403 wrong role, 404 not found or not owned, 409 business conflict (duplicate, stock, invalid transition), 429 rate limit, 500 unexpected.
- Ownership hiding: customer requests for another user's order return 404.
- Admin endpoints require role `Admin` (`[Authorize(Roles = "Admin")]`); authenticated customer endpoints require any authenticated user (`[Authorize]`).
- Swagger UI includes cookie auth and CSRF header documentation; enabled in Development or `Swagger:Enabled=true`.

## Endpoint Groups

### Auth (`/api/v1/auth`)

| Method | Path | Auth | Request | Response / Notes |
|---|---|---|---|---|
| GET | `/csrf` | Anonymous | — | 200 `{ token }`; sets antiforgery cookie |
| POST | `/register` | Anonymous, CSRF, rate-limited | `{ fullName, email, password }` | 200 `UserDto`; creates `Customer`, signs in; 400 validation, 409 duplicate email |
| POST | `/login` | Anonymous, CSRF, rate-limited | `{ email, password, rememberMe? }` | 200 `UserDto`; sets auth cookie; 401 invalid credentials; failed attempt logged |
| POST | `/logout` | Authenticated, CSRF | — | 204; clears auth cookie |
| GET | `/me` | Authenticated | — | 200 `UserDto`; 401 if anonymous |

`UserDto`: `{ id, fullName, email, roles: string[] }`.

### Public Books and Categories

| Method | Path | Auth | Query | Response |
|---|---|---|---|---|
| GET | `/api/v1/books` | Anonymous | `search?`, `categoryId?`, `page?`, `pageSize?` | `PagedResult<BookSummaryDto>`; only active books in active categories; title `Contains` search (trimmed, max 100); stable order newest first then Id |
| GET | `/api/v1/books/{id}` | Anonymous | — | `BookDetailsDto`; 404 if missing/inactive/inactive category |
| GET | `/api/v1/categories` | Anonymous | — | `CategoryDto[]` active only, ordered by name |

`BookSummaryDto`: `{ id, title, author, price, coverUrl, category: { id, name }, stockQuantity, isAvailable }` (`isAvailable = stockQuantity > 0`).
`BookDetailsDto`: summary fields + `description`, `createdAtUtc` optional not required; no admin fields.

### Cart (`/api/v1/cart`, authenticated)

| Method | Path | Request | Response / Rules |
|---|---|---|---|
| GET | `/` | — | 200 `CartDto` (empty structure if no cart) |
| POST | `/items` | `{ bookId, quantity }` | 200 `CartDto`; validates active book/category, quantity > 0, resulting quantity ≤ stock; existing item increments |
| PUT | `/items/{bookId}` | `{ quantity }` | 200 `CartDto`; sets absolute quantity; validates > 0 and ≤ stock; 404 item not in cart |
| DELETE | `/items/{bookId}` | — | 204; 404 if not in cart |

`CartDto`: `{ items: CartItemDto[], totalAmount, totalItems }`; `CartItemDto`: `{ bookId, title, author, coverUrl, unitPrice, quantity, lineTotal, stockQuantity, isAvailable }` (`isAvailable` reflects active book + active category + stock ≥ quantity). Totals always computed from current DB prices. Cart is per authenticated user; no cart ID is accepted from clients.

### Orders (`/api/v1/orders`, authenticated, own data only)

| Method | Path | Request | Response / Rules |
|---|---|---|---|
| POST | `/` | empty body | 201 `OrderDetailsDto` + `Location`; creates `Pending` order from current cart in transaction; 400 empty cart; 409 stock/availability conflict |
| GET | `/` | `page?`, `pageSize?` | 200 `PagedResult<OrderSummaryDto>` own orders only, newest first |
| GET | `/{id}` | — | 200 `OrderDetailsDto`; 404 if missing or not owned |
| POST | `/{id}/cancel` | — | 200 `OrderDetailsDto`; own `Pending` only; 409 invalid state/transition; restores stock once |

`OrderSummaryDto`: `{ id, status, totalAmount, itemCount, createdAtUtc }`.
`OrderDetailsDto`: `{ id, status, totalAmount, createdAtUtc, updatedAtUtc, items: [{ bookId, bookTitle, unitPrice, quantity, lineTotal, coverUrl }], statusHistory: [{ fromStatus, toStatus, changedAtUtc, changedBy, note }] }`. `changedBy` is display name/email; no sensitive data.

### Admin (`/api/v1/admin`, role `Admin`)

#### Dashboard

| Method | Path | Response |
|---|---|---|
| GET | `/dashboard` | `{ totalBooks, activeBooks, totalCategories, activeCategories, totalCustomers, totalOrders, ordersByStatus: { Pending, Confirmed, Shipped, Delivered, Cancelled } }` |

#### Books

| Method | Path | Request | Response / Rules |
|---|---|---|---|
| GET | `/books` | `search?`, `categoryId?`, `includeInactive?`, `page?`, `pageSize?` | `PagedResult<AdminBookDto>` |
| GET | `/books/{id}` | — | `AdminBookDto`; 404 |
| POST | `/books` | `{ title, author, description, price, categoryId, stockQuantity }` | 201 `AdminBookDto`; active category required; price > 0; stock ≥ 0 |
| PUT | `/books/{id}` | `{ title, author, description, price, categoryId }` | 200 `AdminBookDto`; does not change stock/active/cover; target category active or unchanged current category |
| PATCH | `/books/{id}/inventory` | `{ stockQuantity }` | 200 `AdminBookDto`; absolute non-negative integer |
| PATCH | `/books/{id}/activation` | `{ isActive }` | 200 `AdminBookDto` |
| POST | `/books/{id}/cover` | multipart `file` | 200 `AdminBookDto`; JPEG/PNG/WebP, ≤ 2 MB, magic-byte check, generated filename; replaces old cover |
| DELETE | `/books/{id}/cover` | — | 200 `AdminBookDto`; removes file and clears path |

`AdminBookDto`: `{ id, title, author, description, price, category: { id, name, isActive }, stockQuantity, coverUrl, isActive, createdAtUtc, updatedAtUtc }`.

#### Categories

| Method | Path | Request | Response / Rules |
|---|---|---|---|
| GET | `/categories` | — | `AdminCategoryDto[]` including inactive, ordered by name |
| POST | `/categories` | `{ name }` | 201 `AdminCategoryDto`; unique name (trimmed, 1–100), active |
| PUT | `/categories/{id}` | `{ name }` | 200 `AdminCategoryDto`; unique name |
| PATCH | `/categories/{id}/activation` | `{ isActive }` | 200 `AdminCategoryDto` |

`AdminCategoryDto`: `{ id, name, isActive, createdAtUtc, updatedAtUtc }`.

#### Orders

| Method | Path | Request | Response / Rules |
|---|---|---|---|
| GET | `/orders` | `status?`, `page?`, `pageSize?` | `PagedResult<AdminOrderSummaryDto>`; all orders, newest first; status filter optional |
| GET | `/orders/{id}` | — | `AdminOrderDetailsDto`; includes customer `{ id, fullName, email }`, items, full history |
| PATCH | `/orders/{id}/status` | `{ status, note? }` | 200 `AdminOrderDetailsDto`; validates `OrderStatusRules`; admin cancel only Pending/Confirmed; inserts history in same transaction; restores stock once on cancel; 409 invalid transition |

`AdminOrderSummaryDto`: `{ id, customerName, customerEmail, status, totalAmount, itemCount, createdAtUtc }`.
`AdminOrderDetailsDto`: order details + customer + `changedBy` and `note` in history.

## Validation and Error Details

- DataAnnotations on request DTOs: required/trimmed strings within lengths; `price > 0` within decimal(18,2) range; `stockQuantity >= 0`; `quantity >= 1`; enum values valid; `note` ≤ 500.
- Business validation in services: duplicate category, inactive/missing category/book, stock limits, empty cart, transitions, ownership, upload rules.
- Problem Details `title`/`detail` are user-safe (English or standardized; frontend maps known statuses/messages into Persian UI); no stack traces or SQL/provider details in any response by default.
- Antiforgery failure → 400 Problem Details (frontend refreshes token and retries once for 400 CSRF).
- Rate limit rejection → 429 Problem Details with retry information if supported.
- Unexpected exception → logged with correlation/trace ID; 500 generic Problem Details.
