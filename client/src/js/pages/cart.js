import { api, ApiError } from '../core/api.js';
import { escapeHtml, showToast, confirmAction } from '../core/ui.js';
import { formatToman } from '../core/format.js';
import { setCartCount } from '../components/layout.js';
import { renderLoading, renderError, renderEmpty } from '../components/states.js';

export default async function cartPage({ container, navigate }) {
  container.innerHTML = `
    <div class="container py-4">
      <div class="page-header">
        <h1 class="h3">سبد خرید</h1>
      </div>
      <div id="cart-content">${renderLoading()}</div>
    </div>`;

  const content = container.querySelector('#cart-content');

  async function load() {
    content.innerHTML = renderLoading();
    let cart;
    try {
      cart = await api.get('/cart');
    } catch (error) {
      content.innerHTML = renderError('بارگذاری سبد خرید ناموفق بود.');
      const retry = content.querySelector('[data-action="retry"]');
      if (retry) {
        retry.addEventListener('click', () => load());
      }
      return;
    }

    setCartCount(cart.totalItems);

    if (!cart.items || cart.items.length === 0) {
      content.innerHTML = `
        <div class="card"><div class="card-body">
          ${renderEmpty('سبد خرید شما خالی است.', 'bi-cart')}
          <div class="text-center">
            <a href="/books" data-link class="btn btn-primary">مشاهده کتاب‌ها</a>
          </div>
        </div></div>`;
      return;
    }

    const hasUnavailable = cart.items.some((item) => !item.isAvailable);

    content.innerHTML = `
      ${
        hasUnavailable
          ? '<div class="alert alert-warning">برخی اقلام سبد خرید ناموجود شده‌اند و تا زمان اصلاح قابل سفارش نیستند.</div>'
          : ''
      }
      <div class="row g-4">
        <div class="col-12 col-lg-8">
          <div class="card"><div class="list-group list-group-flush">
            ${cart.items.map(renderItem).join('')}
          </div></div>
        </div>
        <div class="col-12 col-lg-4">
          <div class="card"><div class="card-body">
            <h2 class="h6 text-muted-2">جمع سفارش</h2>
            <div class="d-flex justify-content-between fs-5 mb-3">
              <span>مبلغ کل</span>
              <span class="book-price">${formatToman(cart.totalAmount)}</span>
            </div>
            <div class="d-grid">
              <button type="button" class="btn btn-primary" id="checkout-btn" ${hasUnavailable ? 'disabled' : ''}>
                <i class="bi bi-bag-check ms-1" aria-hidden="true"></i>ادامه‌ی خرید
              </button>
            </div>
            ${hasUnavailable ? '<p class="text-muted-2 small mt-2 mb-0">برای ادامه، اقلام ناموجود را حذف کنید.</p>' : ''}
          </div></div>
        </div>
      </div>`;

    wireItems(cart);
    const checkoutBtn = content.querySelector('#checkout-btn');
    if (checkoutBtn) {
      checkoutBtn.addEventListener('click', () => navigate('/checkout'));
    }
  }

  function renderItem(item) {
    const cover = item.coverUrl
      ? `<img src="${escapeHtml(item.coverUrl)}" alt="جلد ${escapeHtml(item.title)}" width="64" height="86" class="rounded object-fit-cover">`
      : `<div class="book-cover-placeholder rounded" style="width:64px;height:86px;font-size:1.5rem"><i class="bi bi-book" aria-hidden="true"></i></div>`;

    const controls = item.isAvailable
      ? `<div class="d-flex align-items-center gap-2">
           <button type="button" class="btn btn-sm btn-outline-secondary" data-action="dec" data-book="${item.bookId}"
             ${item.quantity <= 1 ? 'disabled' : ''} aria-label="کاهش">
             <i class="bi bi-dash"></i>
           </button>
           <span class="fw-bold" style="min-width:2rem;text-align:center">${item.quantity.toLocaleString('fa-IR')}</span>
           <button type="button" class="btn btn-sm btn-outline-secondary" data-action="inc" data-book="${item.bookId}"
             ${item.quantity >= item.stockQuantity ? 'disabled' : ''} aria-label="افزایش">
             <i class="bi bi-plus"></i>
           </button>
         </div>`
      : `<span class="badge status-badge status-cancelled">ناموجود</span>`;

    return `<div class="list-group-item py-3">
      <div class="d-flex gap-3 align-items-start">
        <a href="/books/${item.bookId}" data-link>${cover}</a>
        <div class="flex-grow-1">
          <h3 class="h6 mb-1">
            <a href="/books/${item.bookId}" data-link class="text-decoration-none text-reset">${escapeHtml(item.title)}</a>
          </h3>
          <p class="text-muted-2 small mb-1">${escapeHtml(item.author)}</p>
          <p class="mb-0 small">قیمت واحد: <span class="book-price">${formatToman(item.unitPrice)}</span></p>
          ${item.isAvailable ? '' : `<p class="text-danger small mb-0">این کتاب در حال حاضر قابل سفارش نیست.</p>`}
        </div>
        <div class="text-end d-flex flex-column align-items-end gap-2">
          <span class="book-price">${formatToman(item.lineTotal)}</span>
          <div class="d-flex align-items-center gap-2">
            ${controls}
            <button type="button" class="btn btn-sm btn-outline-danger" data-action="remove" data-book="${item.bookId}"
              aria-label="حذف">
              <i class="bi bi-trash" aria-hidden="true"></i>
            </button>
          </div>
        </div>
      </div>
    </div>`;
  }

  function findItem(cart, bookId) {
    return cart.items.find((item) => item.bookId === bookId);
  }

  function wireItems(cart) {
    content.querySelectorAll('[data-action]').forEach((button) => {
      const action = button.getAttribute('data-action');
      if (!['inc', 'dec', 'remove'].includes(action)) {
        return;
      }
      button.addEventListener('click', async () => {
        const bookId = Number(button.getAttribute('data-book'));
        const item = findItem(cart, bookId);
        if (!item) {
          return;
        }

        if (action === 'remove') {
          const confirmed = await confirmAction('این کتاب از سبد خرید حذف شود؟', {
            title: 'حذف از سبد خرید',
            confirmLabel: 'حذف',
            danger: true,
          });
          if (!confirmed) {
            return;
          }
          await mutate(() => api.delete(`/cart/items/${bookId}`));
          return;
        }

        const quantity = action === 'inc' ? item.quantity + 1 : item.quantity - 1;
        await mutate(() => api.put(`/cart/items/${bookId}`, { quantity }));
      });
    });
  }

  async function mutate(action) {
    try {
      await action();
      await load();
    } catch (error) {
      const message =
        error instanceof ApiError && error.status === 409
          ? 'موجودی کافی برای این تعداد وجود ندارد.'
          : 'به‌روزرسانی سبد خرید ناموفق بود.';
      showToast(message, 'danger');
    }
  }

  await load();
}
