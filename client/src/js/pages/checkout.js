import { api, ApiError } from '../core/api.js';
import { escapeHtml, showToast, setButtonLoading } from '../core/ui.js';
import { formatToman } from '../core/format.js';
import { refreshCartCount } from '../components/layout.js';
import { renderLoading, renderError, renderEmpty } from '../components/states.js';

export default async function checkoutPage({ container, navigate }) {
  container.innerHTML = `
    <div class="container py-4">
      <div class="page-header">
        <h1 class="h3">تسویه حساب</h1>
        <p class="text-muted-2 mb-0">بازبینی سفارش و ثبت نهایی</p>
      </div>
      <div id="checkout-content">${renderLoading()}</div>
    </div>`;

  const content = container.querySelector('#checkout-content');

  let cart;
  try {
    cart = await api.get('/cart');
  } catch (error) {
    content.innerHTML = renderError('بارگذاری سبد خرید ناموفق بود.');
    const retry = content.querySelector('[data-action="retry"]');
    if (retry) {
      retry.addEventListener('click', () => navigate('/checkout'));
    }
    return;
  }

  if (!cart.items || cart.items.length === 0) {
    content.innerHTML = `<div class="card"><div class="card-body">
      ${renderEmpty('سبد خرید شما خالی است.', 'bi-cart')}
      <div class="text-center"><a href="/books" data-link class="btn btn-primary">مشاهده کتاب‌ها</a></div>
    </div></div>`;
    return;
  }

  const hasUnavailable = cart.items.some((item) => !item.isAvailable);

  content.innerHTML = `
    <div class="alert alert-info" role="alert">
      <i class="bi bi-info-circle ms-1" aria-hidden="true"></i>
      این یک تسویه آزمایشی است؛ پرداخت و آدرس ارسال ثبت نمی‌شود.
    </div>
    ${
      hasUnavailable
        ? '<div class="alert alert-warning">برخی اقلام ناموجود شده‌اند. برای ثبت سفارش به سبد خرید بازگردید.</div>'
        : ''
    }
    <div class="row g-4">
      <div class="col-12 col-lg-8">
        <div class="card"><div class="table-scroll"><table class="table admin-table mb-0">
          <thead><tr><th>کتاب</th><th>قیمت واحد</th><th>تعداد</th><th>جمع</th></tr></thead>
          <tbody>
            ${cart.items
              .map(
                (item) => `<tr>
                  <td>${escapeHtml(item.title)}</td>
                  <td>${formatToman(item.unitPrice)}</td>
                  <td>${item.quantity.toLocaleString('fa-IR')}</td>
                  <td class="book-price">${formatToman(item.lineTotal)}</td>
                </tr>`,
              )
              .join('')}
          </tbody>
        </table></div></div>
      </div>
      <div class="col-12 col-lg-4">
        <div class="card"><div class="card-body">
          <div class="d-flex justify-content-between fs-5 mb-3">
            <span>مبلغ کل</span>
            <span class="book-price">${formatToman(cart.totalAmount)}</span>
          </div>
          <div id="checkout-alerts"></div>
          <div class="d-grid">
            <button type="button" class="btn btn-primary" id="place-order-btn" ${hasUnavailable ? 'disabled' : ''}>
              <i class="bi bi-check2-circle ms-1" aria-hidden="true"></i>ثبت سفارش
            </button>
          </div>
          <a href="/cart" data-link class="btn btn-link w-100 mt-2">بازگشت به سبد خرید</a>
        </div></div>
      </div>
    </div>`;

  const placeButton = content.querySelector('#place-order-btn');
  const alerts = content.querySelector('#checkout-alerts');

  placeButton.addEventListener('click', async () => {
    alerts.innerHTML = '';
    setButtonLoading(placeButton, true, 'در حال ثبت سفارش...');
    try {
      const order = await api.post('/orders');
      await refreshCartCount();
      showToast('سفارش شما با موفقیت ثبت شد.', 'success');
      navigate(`/orders/${order.id}`);
    } catch (error) {
      let message = 'ثبت سفارش ناموفق بود.';
      if (error instanceof ApiError && error.status === 409) {
        message = 'موجودی برخی اقلام تغییر کرده است. لطفاً سبد خرید را بررسی کنید.';
      } else if (error instanceof ApiError && error.status === 400) {
        message = 'سبد خرید شما خالی است یا معتبر نیست.';
      }
      alerts.innerHTML = `<div class="alert alert-danger">${escapeHtml(message)}</div>`;
      setButtonLoading(placeButton, false);
    }
  });
}
