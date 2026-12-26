import { isAuthenticated, isAdmin, getCurrentUser, onAuthChange, logout } from '../core/auth.js';
import { api } from '../core/api.js';
import { onChange } from '../core/router.js';
import { escapeHtml } from '../core/ui.js';

let mainEl = null;
let headerEl = null;
let cartCount = 0;

function navLink(href, label, icon, navKey) {
  return `<li class="nav-item">
    <a class="nav-link" href="${href}" data-link data-nav="${navKey}">
      <i class="bi ${icon} ms-1" aria-hidden="true"></i>${label}
    </a>
  </li>`;
}

function renderHeader() {
  if (!headerEl) {
    return;
  }
  const user = getCurrentUser();
  const authenticated = isAuthenticated();

  const existingCollapse = headerEl.querySelector('.navbar-collapse');
  const wasOpen = existingCollapse ? existingCollapse.classList.contains('show') : false;

  const authArea = authenticated
    ? `<a class="btn btn-sm btn-outline-primary" href="/account" data-link>
         <i class="bi bi-person-circle ms-1" aria-hidden="true"></i>${escapeHtml(user.fullName || user.email)}
       </a>
       <button class="btn btn-sm btn-outline-secondary" type="button" data-action="logout">
         <i class="bi bi-box-arrow-left ms-1" aria-hidden="true"></i>خروج
       </button>`
    : `<a class="btn btn-sm btn-outline-primary" href="/login" data-link>ورود</a>
       <a class="btn btn-sm btn-primary" href="/register" data-link>ثبت‌نام</a>`;

  headerEl.innerHTML = `
    <nav class="navbar navbar-expand-lg">
      <div class="container">
        <a class="bookstore-brand fs-5" href="/" data-link>
          <i class="bi bi-book-half fs-4" aria-hidden="true"></i>
          <span>کتاب‌فروشی بوک‌استور</span>
        </a>
        <button class="navbar-toggler" type="button" data-bs-toggle="collapse" data-bs-target="#mainNav"
          aria-controls="mainNav" aria-expanded="${wasOpen}" aria-label="نمایش منو">
          <span class="navbar-toggler-icon"></span>
        </button>
        <div class="collapse navbar-collapse${wasOpen ? ' show' : ''}" id="mainNav">
          <ul class="navbar-nav bookstore-nav me-auto mb-2 mb-lg-0">
            ${navLink('/', 'خانه', 'bi-house', '/')}
            ${navLink('/books', 'کتاب‌ها', 'bi-journal-bookmark', '/books')}
            <li class="nav-item">
              <a class="nav-link cart-link" href="/cart" data-link data-nav="/cart">
                <i class="bi bi-cart ms-1" aria-hidden="true"></i>سبد خرید
                <span class="cart-count-badge d-none" id="cart-count"></span>
              </a>
            </li>
            ${navLink('/orders', 'سفارش‌های من', 'bi-receipt', '/orders')}
            ${authenticated ? navLink('/account', 'حساب کاربری', 'bi-person', '/account') : ''}
            ${isAdmin() ? navLink('/admin', 'مدیریت', 'bi-speedometer2', '/admin') : ''}
          </ul>
          <div class="d-flex flex-wrap gap-2 align-items-center">${authArea}</div>
        </div>
      </div>
    </nav>`;

  updateCartBadge();
  setActive(window.location.pathname);
}

function updateCartBadge() {
  const badge = document.getElementById('cart-count');
  if (!badge) {
    return;
  }
  if (cartCount > 0) {
    badge.textContent = cartCount > 99 ? '۹۹+' : String(cartCount).replace(/\d/g, (d) => '۰۱۲۳۴۵۶۷۸۹'[d]);
    badge.classList.remove('d-none');
  } else {
    badge.textContent = '';
    badge.classList.add('d-none');
  }
}

function setActive(path) {
  if (!headerEl) {
    return;
  }
  headerEl.querySelectorAll('[data-nav]').forEach((link) => {
    const key = link.getAttribute('data-nav');
    const isActive = key === '/' ? path === '/' : path === key || path.startsWith(`${key}/`);
    link.classList.toggle('active', isActive);
  });
}

async function onHeaderClick(event) {
  const logoutButton = event.target.closest('[data-action="logout"]');
  if (!logoutButton) {
    return;
  }
  event.preventDefault();
  logoutButton.disabled = true;
  try {
    await logout();
    window.location.assign('/');
  } catch (error) {
    console.error(error);
    logoutButton.disabled = false;
  }
}

export function setCartCount(count) {
  cartCount = Number.isFinite(count) && count > 0 ? count : 0;
  updateCartBadge();
}

export async function refreshCartCount() {
  if (!isAuthenticated()) {
    cartCount = 0;
    updateCartBadge();
    return;
  }
  try {
    const cart = await api.get('/cart', { skipAuthRedirect: true });
    cartCount = cart && typeof cart.totalItems === 'number' ? cart.totalItems : 0;
  } catch {
    cartCount = 0;
  }
  updateCartBadge();
}

export function mountShell(root) {
  root.innerHTML = `
    <div class="bookstore-shell">
      <header class="bookstore-header sticky-top" id="app-header"></header>
      <main id="app-main" class="flex-grow-1"></main>
      <footer class="bookstore-footer">
        <div class="container py-4 d-flex flex-column flex-md-row justify-content-between gap-2 small">
          <span>© کتاب‌فروشی بوک‌استور</span>
          <span>کتاب‌های فارسی، آنلاین و در دسترس</span>
        </div>
      </footer>
    </div>`;

  mainEl = root.querySelector('#app-main');
  headerEl = root.querySelector('#app-header');
  headerEl.addEventListener('click', onHeaderClick);

  renderHeader();
  onAuthChange(() => {
    renderHeader();
    refreshCartCount();
  });
  onChange(({ path }) => setActive(path));

  return mainEl;
}
