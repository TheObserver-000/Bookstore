# Bookstore UI Design Direction — Plan

## Context

- Backend Phases 1–7 are complete; Phase 8 (frontend implementation) has not started. The client is still the Vite RTL skeleton in `client/`.
- Existing `client/src/css/main.css` uses conflicting placeholder colors and a gradient hero (`.bookstore-hero`); it must be replaced by the approved design direction during Phase 8.
- Scope is documentation plus Phase 8 frontend styling. No frontend implementation while the project is still in planning; no new dependencies or features.

## Decisions

- **Single source of truth:** add the design direction to `docs/technical-decisions.md`; do not create a separate design document.
- **Tokens:** define palette, radius, shadow, and spacing tokens in `client/src/css/main.css`, then map Bootstrap CSS variables and project component classes to them. No raw hex values outside the token block.
- **Stack:** reuse Bootstrap 5 RTL, Bootstrap Icons, and Vazirmatn already installed in `client/package.json`; do not add packages.
- **Accent usage:** forest green is the primary action color; clay is for accents, icons, borders, and highlights. Avoid small text placed directly on clay because of insufficient contrast.
- **Admin:** same palette, typography, radius, and components as the storefront, with denser tables/forms and less decorative whitespace.

## Ordered Tasks

1. **Document the design direction**
   - Add a `UI Design Direction — Bookstore` section to `docs/technical-decisions.md` containing the palette table (`#F6F2EA` cream, `#FFFFFF` surface, `#293D33` primary, `#B98255` accent, `#292B28` text, `#E9E1D4` sand), Vazirmatn, 10–14px radius, subtle shadows, Bootstrap Icons, RTL requirement, and the design rules.
   - State that tokens live in `client/src/css/main.css` and apply to all customer and admin pages.
   - Add a reference to this section in Phase 8 of `docs/implementation-plan.md` (layout, styling, and manual browser verification tasks). Do not duplicate the full guidelines there.

2. **Define design tokens and Bootstrap overrides** (start of Phase 8)
   - Replace the placeholder variables in `client/src/css/main.css` with tokens for the six palette colors, semantic background/surface/border/muted/on-primary values, radii (`--radius-sm: 10px`, `--radius-md: 12px`, `--radius-lg: 14px`), a subtle shadow, and section spacing.
   - Set `--bs-body-bg`, `--bs-body-color`, `--bs-border-color`, secondary background, link colors, and focus ring to use the tokens.
   - Override Bootstrap component variables for `.btn-primary`, `.btn-outline-primary`, `.btn-link`, `.form-control:focus`, `.nav-link`, `.page-link`, `.badge`, and `.alert` so default Bootstrap blue does not appear. Primary buttons use forest green with light text; use the accent only for secondary/highlight treatments.
   - Remove `.bookstore-hero` and its gradient; replace it with a flat cream/surface hero style.

3. **Build shared layout and primitives**
   - Style header/navbar (brand, customer links, cart count, auth links, admin link, mobile collapse), footer, page headers, and breadcrumbs with the tokens.
   - Add reusable styles for cards, book cards (cover-first, consistent aspect ratio/placeholder), buttons, forms, alerts, badges, pagination, tables, modals, loading/empty/error states, and toasts.
   - Use logical CSS properties (`padding-inline`, `margin-inline-start`) and Bootstrap RTL utilities; keep spacing generous on storefront pages and compact in admin views.
   - Use subtle borders/shadows and little or no animation; respect `prefers-reduced-motion`.

4. **Apply consistently to customer pages**
   - Cover all 10 Phase 8 customer pages: home, catalog, book details, login, register, cart, checkout, my orders, order details, account.
   - Keep book covers as the dominant visual element on home, catalog, book details, and cart; use consistent page headers, cards, forms, buttons, and state components.
   - Ensure every page has clear loading, empty, error, and success states using the shared primitives and Persian labels.

5. **Apply consistently to admin pages**
   - Cover all 6 Phase 8 admin pages: dashboard, books, create/edit book, categories, orders, order details/status.
   - Reuse the same header/nav, palette, buttons, forms, badges, and alerts; add information-dense tables, filters, summary cards, and an admin page header without introducing a different visual language.
   - Derive status badge colors from the palette/semantic states, not bright colors; keep destructive/confirmation actions visually distinct.

6. **Verify and report**
   - Check desktop (`~1280px`), tablet (`~768px`), and mobile (`~360px`) widths for RTL alignment, overflow, navigation collapse, tables, and forms.
   - Check keyboard focus visibility, contrast, icon-only button labels, and Persian text wrapping.
   - Confirm no Bootstrap blue, no hard-coded colors outside tokens, no gradients/heavy shadows, and no console errors.
   - Run `npm run build` in `client/` and confirm output still lands in `src/Bookstore.Api/wwwroot`.
   - Record UI conformance in the Phase 8 completion report; Phase 10 performs the final documentation consistency pass.

## Acceptance Criteria

- `docs/technical-decisions.md` contains the complete design direction and palette; Phase 8 references it.
- All customer and admin pages use the shared tokens and components, with full Persian RTL and responsive layouts.
- `client/package.json` has no new dependencies.
- Clay is not used behind small text; primary actions use forest green.
- Loading, empty, error, and success states share the same visual treatment.
- `npm run build` succeeds and no default Bootstrap blue, gradients, or heavy shadows remain in the UI.

## Risks and Mitigations

- **Bootstrap component defaults ignore overridden root variables:** override component-level variables/classes and verify computed styles in the browser.
- **CSS imported in the wrong order:** keep `main.css` after Bootstrap imports in `main.js`.
- **RTL drift from physical CSS:** use logical properties and check both directions of alignment at mobile widths.
- **Admin tables overflow on mobile:** allow horizontal scroll inside a focused container and verify keyboard access.
- **Scope creep:** no CSS framework, chart library, icon package, or page outside the Phase 8 list.
