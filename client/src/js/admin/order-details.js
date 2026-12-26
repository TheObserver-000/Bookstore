import { api, ApiError } from '../core/api.js';
import { escapeHtml, showAlert, clearAlerts, showToast, confirmAction, setButtonLoading } from '../core/ui.js';
import { formatDateTime, statusBadge, statusLabel, nextStatuses } from '../core/format.js';import { renderHistory, renderOrderItems } from '../components/orderView.js';
import { renderAdminNav } from './nav.js';
import { renderLoading, renderError } from '../components/states.js';

export default async function adminOrderDetailsPage({ container, params, navigate }) {
  container.innerHTML = `<div class="container admin-page py-4">
    ${renderAdminNav('orders')}
    <div id="admin-order-content">${renderLoading()}</div>
  </div>`;

  const content = container.querySelector('#admin-order-content');

  async function load() {
    content.innerHTML = renderLoading();
    let order;
    try {
      order = await api.get(`/admin/orders/${params.id}`);
    } catch (error) {
      const message =
        error instanceof ApiError && error.status === 404 ? 'این سفارش یافت نشد.' : 'بارگذاری سفارش ناموفق بود.';
      content.innerHTML = renderError(message, 'bi-receipt');
      const retry = content.querySelector('[data-action="retry"]');
      if (retry) {
        retry.addEventListener('click', () => navigate('/admin/orders'));
      }
      return;
    }

    const transitions = nextStatuses(order.status);

    content.innerHTML = `
      <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
          <h1 class="h4 mb-1">سفارش #${order.id.toLocaleString('fa-IR')}</h1>
          <p class="text-muted-2 mb-0">ثبت‌شده در ${formatDateTime(order.createdAtUtc)}</p>
        </div>
        <a href="/admin/orders" data-link class="btn btn-outline-secondary btn-sm">
          <i class="bi bi-arrow-right ms-1" aria-hidden="true"></i>بازگشت
        </a>
      </div>

      <div id="admin-order-alerts"></div>

      <div class="row g-4">
        <div class="col-12 col-lg-8">
          <div class="card admin-card mb-4"><div class="card-body">
            <h2 class="h6 text-muted-2 mb-2">مشتری</h2>
            <p class="mb-0">
              <strong>${escapeHtml(order.customer.fullName || '-')}</strong>
              <span class="text-muted-2"> — ${escapeHtml(order.customer.email || '')}</span>
            </p>
          </div></div>

          ${renderOrderItems(order.items, order.totalAmount)}
        </div>

        <div class="col-12 col-lg-4">
          <div class="card admin-card mb-4"><div class="card-body">
            <h2 class="h6 text-muted-2 mb-2">وضعیت فعلی</h2>
            <div class="mb-3">${statusBadge(order.status)}</div>
            ${
              transitions.length === 0
                ? '<p class="text-muted-2 mb-0">تغییر وضعیت دیگری امکان‌پذیر نیست.</p>'
                : `<div class="mb-2">
                     <label class="form-label" for="admin-status-note">یادداشت (اختیاری)</label>
                     <input type="text" class="form-control" id="admin-status-note" maxlength="500">
                   </div>
                   <div class="d-flex flex-wrap gap-2">
                     ${transitions
                       .map(
                         (status) => `<button type="button" class="btn btn-sm ${
                           status === 'Cancelled' ? 'btn-outline-danger' : 'btn-outline-primary'
                         }" data-action="change-status" data-status="${status}">${escapeHtml(statusLabel(status))}</button>`,
                       )
                       .join('')}
                   </div>`
            }
          </div></div>

          <div class="card admin-card"><div class="card-body">
            <h2 class="h6 text-muted-2 mb-3">تاریخچه‌ی وضعیت</h2>
            ${renderHistory(order.statusHistory)}
          </div></div>
        </div>
      </div>`;

    content.querySelectorAll('[data-action="change-status"]').forEach((button) => {
      button.addEventListener('click', async () => {
        const status = button.getAttribute('data-status');
        const noteInput = content.querySelector('#admin-status-note');
        const note = noteInput ? noteInput.value.trim() : '';
        const alerts = content.querySelector('#admin-order-alerts');
        clearAlerts(alerts);

        const confirmed = await confirmAction(
          `وضعیت سفارش به «${statusLabel(status)}» تغییر کند؟`,
          { title: 'تغییر وضعیت سفارش', confirmLabel: 'تأیید', danger: status === 'Cancelled' },
        );
        if (!confirmed) {
          return;
        }

        setButtonLoading(button, true, '...');
        try {
          await api.patch(`/admin/orders/${order.id}/status`, { status, note: note || null });
          showToast('وضعیت سفارش به‌روزرسانی شد.', 'success');
          await load();
        } catch (error) {
          setButtonLoading(button, false);
          const message =
            error instanceof ApiError && error.status === 409
              ? 'این تغییر وضعیت مجاز نیست یا سفارش تغییر کرده است.'
              : 'تغییر وضعیت ناموفق بود.';
          if (alerts) {
            alerts.innerHTML = `<div class="alert alert-danger">${escapeHtml(message)}</div>`;
          }
        }
      });
    });
  }

  await load();
}
