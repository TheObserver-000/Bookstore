# Project Analysis — Bookstore

## Objectives

Build a functional Persian online bookstore suitable for an intermediate-level .NET project, implemented sequentially by one AI coding agent. Prioritize simplicity, correctness, maintainability, and completeness over commercial-platform complexity.

### Current Workspace Baseline

The repository contains only a root `net10.0` ASP.NET Core scaffold (`Bookstore.csproj`, `Program.cs`, `appsettings*.json`, `Properties/launchSettings.json`), `.gitignore`, and empty `.kilo/plans/`. There is no solution, layered projects, client, tests, docs, or prior plan file. The root scaffold is removed in Phase 1 and replaced by the structure in `architecture.md`.

## User Roles

- **Anonymous visitor:** browse active books, search titles, filter categories, view details.
- **Customer:** anonymous capabilities plus cart, checkout, own orders/details, cancel own Pending orders, account page.
- **Admin:** manage books/categories/inventory/covers, view/change all orders, view dashboard summary. Admin accounts are seeded from configuration only; registration always creates a Customer.

## Functional Requirements

1. Public: homepage, active catalog, details, title search, category filter, pagination, cover, title/author/description/price/category/availability.
2. Auth: registration, login, logout, current user, Customer/Admin roles, secure cookie auth, CSRF; no JWT/email confirmation/password reset.
3. Books (admin): create, edit, deactivate/reactivate, set inventory, single category, one optional cover (local storage, generated name, type/size validation).
4. Categories (admin): create, edit, deactivate/reactivate; flat only.
5. Cart (authenticated): add, update quantity, remove, view; DB persisted; backend-calculated prices/totals; never trust client prices/IDs/totals; no guest cart.
6. Orders: place from cart (simplified test checkout, no payment/address/shipping), view own orders/details, cancel eligible; admin list/details/status changes.
7. Statuses: `Pending`, `Confirmed`, `Shipped`, `Delivered`, `Cancelled`; transitions Pending→Confirmed|Cancelled, Confirmed→Shipped|Cancelled, Shipped→Delivered, terminal Delivered/Cancelled; customers cancel own Pending only; admins cancel Pending/Confirmed; initial and every accepted change recorded in history; cancellation restores stock exactly once.
8. Admin dashboard: simple counts only (books, categories, customers, orders by status).
9. Frontend: Persian RTL; required customer pages (home, catalog, details, login, register, cart, checkout, my orders, order details, account) and admin pages (dashboard, books, create/edit book, categories, orders, order details/status); loading/empty/error/success states; responsive.

## Non-Functional Requirements

- Four-project layered modular monolith backend (`Api`, `Application`, `Domain`, `Infrastructure`), separate Vite vanilla-JS frontend in `client/`.
- No microservices/CQRS/Event Sourcing/MediatR/generic repositories/per-entity repositories/Unit of Work/extra projects/circular dependencies.
- EF Core via a small provider-neutral `IBookstoreDbContext`; services use EF Core directly; manual DTO mapping.
- SQLite development, MySQL production, selected by `Database:Provider`; provider/migrations isolated to Infrastructure.
- Integer business IDs, standard Identity string user IDs, `decimal(18,2)` Toman, UTC timestamps, order status string, soft deactivation for books/categories, no triggers/stored procedures/multi-currency.
- Security: Identity hashing, role/ownership checks, validation, secure cookies, CSRF, CORS, HTTPS/HSTS production, EF Core parameterization, auth rate limiting, safe uploads, centralized Problem Details errors without stack traces in production, no secrets in logs/repo.
- Logging: built-in `ILogger`; startup/shutdown, failed login, order creation, status changes, unexpected exceptions, DB errors; no sensitive data.
- Testing: xUnit unit rules tests; integration tests for workflows; thorough SQLite; real MySQL migration/critical operation verification.
- AI workflow: one phase at a time, inspect before change, small verifiable tasks, build/test after each feature, fix failures, no unverified claims, no scope expansion.

## Scope / Out of Scope

In scope: all items in Functional Requirements and required docs/tests/deployment. Out of scope: real payment/banking, reviews/ratings, wishlist, coupons/discounts, email/SMS/newsletters, recommendations, advanced analytics/reporting, multi-vendor, guest carts, multiple cover images/galleries, cloud storage/CDN, background jobs/brokers/microservices/Kubernetes, complex audit logging/caching, multi-currency, nested categories, JWT/refresh tokens, user admin UI, email confirmation/password reset. Any feature not required or necessary is excluded.

## Success Criteria and Assumptions

All required workflows work end to end, critical tests pass, provider switching works by configuration, no known high-severity security issues, docs enable clean setup/deployment, and a single agent can execute phases sequentially. Assumes installed .NET SDK supports the baseline `net10.0` target (verified Phase 1), MySQL 8+ for production verification, internet access for dependency restore, and that the root scaffold is disposable.
