import { api, ApiError } from '../core/api.js';
import { escapeHtml, showToast, confirmAction, setButtonLoading } from '../core/ui.js';
import { formatDateTime, statusBadge, canCustomerCancel } from '../core/format.js';
import { renderHistory, renderOrderItems } from '../components/orderView.js';
import { renderLoading, renderError } from '../components/states.js';

export default async function orderDetailsPage({ container, params, navigate }) {
  container.innerHTML = `<div class="container py-4">${renderLoading()}</div>`;

  async function load() {
    container.innerHTML = `<div class="container py-4">${renderLoading()}</div>`;
    let order;
    try {
      order = await api.get(`/orders/${params.id}`);
    } catch (error) {
      const message =
        error instanceof ApiError && error.status === 404
          ? 'این سفارش یافت نشد.'
          : 'بارگذاری سفارش ناموفق بود.';
      container.innerHTML = `<div class="container py-4">${renderError(message, 'bi-receipt')}</div>`;
      const retry = container.querySelector('[data-action="retry"]');
      if (retry) {
        retry.addEventListener('click', () => navigate('/orders'));
      }
      return;
    }

    const cancellable = canCustomerCancel(order.status);

    container.innerHTML = `
      <div class="container py-4">
        <nav aria-label="مسیر" class="mb-3">
          <ol class="breadcrumb mb-0">
            <li class="breadcrumb-item"><a href="/orders" data-link>سفارش‌های من</a></li>
            <li class="breadcrumb-item active" aria-current="page">سفارش #${order.id.toLocaleString('fa-IR')}</li>
          </ol>
        </nav>

        <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-4">
          <div>
            <h1 class="h4 mb-1">سفارش #${order.id.toLocaleString('fa-IR')}</h1>
            <p class="text-muted-2 mb-0">ثبت‌شده در ${formatDateTime(order.createdAtUtc)}</p>
          </div>
          <div class="d-flex align-items-center gap-2">
            ${statusBadge(order.status)}
            ${
              cancellable
                ? '<button type="button" class="btn btn-outline-danger btn-sm" id="cancel-order-btn">لغو سفارش</button>'
                : ''
            }
          </div>
        </div>

        <div id="order-alerts"></div>

        <div class="row g-4">
          <div class="col-12 col-lg-7">
            ${renderOrderItems(order.items, order.totalAmount)}
          </div>
          <div class="col-12 col-lg-5">
            <div class="card"><div class="card-body">
              <h2 class="h6 text-muted-2 mb-3">تاریخچه‌ی وضعیت</h2>
              ${renderHistory(order.statusHistory)}
            </div></div>
          </div>
        </div>
      </div>`;

    const cancelButton = container.querySelector('#cancel-order-btn');
    if (cancelButton) {
      cancelButton.addEventListener('click', async () => {
        const confirmed = await confirmAction('آیا از لغو این سفارش مطمئن هستید؟', {
          title: 'لغو سفارش',
          confirmLabel: 'لغو سفارش',
          danger: true,
        });
        if (!confirmed) {
          return;
        }
        setButtonLoading(cancelButton, true, 'در حال لغو...');
        try {
          await api.post(`/orders/${order.id}/cancel`);
          showToast('سفارش لغو شد.', 'success');
          await load();
        } catch (error) {
          setButtonLoading(cancelButton, false);
          const alerts = container.querySelector('#order-alerts');
          const message =
            error instanceof ApiError && error.status === 409
              ? 'این سفارش در وضعیت فعلی قابل لغو نیست.'
              : 'لغو سفارش ناموفق بود.';
          if (alerts) {
            alerts.innerHTML = `<div class="alert alert-danger">${escapeHtml(message)}</div>`;
          }
        }
      });
    }
  }

  await load();
}
