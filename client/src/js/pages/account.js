import { getCurrentUser, logout } from '../core/auth.js';
import { escapeHtml } from '../core/ui.js';

function roleLabel(role) {
  return role === 'Admin' ? 'مدیر' : role === 'Customer' ? 'مشتری' : role;
}

export default async function accountPage({ container }) {
  const user = getCurrentUser();

  if (!user) {
    container.innerHTML = `<div class="container py-4">
      <div class="alert alert-warning">برای مشاهده‌ی حساب کاربری وارد شوید.</div>
    </div>`;
    return;
  }

  container.innerHTML = `
    <div class="container py-4">
      <div class="page-header">
        <h1 class="h3">حساب کاربری</h1>
      </div>

      <div class="row g-4">
        <div class="col-12 col-lg-7">
          <div class="card"><div class="card-body p-4">
            <div class="d-flex align-items-center gap-3 mb-4">
              <i class="bi bi-person-circle bookstore-brand" style="font-size:3rem" aria-hidden="true"></i>
              <div>
                <h2 class="h5 mb-0">${escapeHtml(user.fullName || 'کاربر')}</h2>
                <span class="text-muted-2 small">${escapeHtml(user.email)}</span>
              </div>
            </div>
            <dl class="row mb-0">
              <dt class="col-sm-4">نام و نام خانوادگی</dt>
              <dd class="col-sm-8">${escapeHtml(user.fullName || '-')}</dd>
              <dt class="col-sm-4">ایمیل</dt>
              <dd class="col-sm-8">${escapeHtml(user.email)}</dd>
              <dt class="col-sm-4">نقش‌ها</dt>
              <dd class="col-sm-8">
                ${(user.roles || [])
                  .map((role) => `<span class="badge bg-light text-dark border me-1">${escapeHtml(roleLabel(role))}</span>`)
                  .join('')}
              </dd>
            </dl>
          </div></div>
        </div>
        <div class="col-12 col-lg-5">
          <div class="card"><div class="card-body p-4">
            <h2 class="h6 text-muted-2 mb-3">دسترسی سریع</h2>
            <div class="d-grid gap-2">
              <a href="/orders" data-link class="btn btn-outline-primary">
                <i class="bi bi-receipt ms-1" aria-hidden="true"></i>سفارش‌های من
              </a>
              <a href="/cart" data-link class="btn btn-outline-primary">
                <i class="bi bi-cart ms-1" aria-hidden="true"></i>سبد خرید
              </a>
              <button type="button" class="btn btn-outline-danger" id="account-logout">
                <i class="bi bi-box-arrow-left ms-1" aria-hidden="true"></i>خروج از حساب
              </button>
            </div>
          </div></div>
        </div>
      </div>
    </div>`;

  const logoutButton = container.querySelector('#account-logout');
  logoutButton.addEventListener('click', async () => {
    logoutButton.disabled = true;
    await logout();
    window.location.assign('/');
  });
}
