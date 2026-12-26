import { api } from '../core/api.js';
import { escapeHtml } from '../core/ui.js';
import { ORDER_STATUSES, statusLabel, statusBadge, formatToman, formatDateTime } from '../core/format.js';
import { renderAdminNav } from './nav.js';
import { renderPagination, wirePagination } from '../components/pagination.js';
import { renderLoading, renderError, renderEmpty } from '../components/states.js';

export default async function adminOrdersPage({ container, query }) {
  const state = {
    status: query.status || '',
    page: query.page ? Math.max(1, Number(query.page)) : 1,
    pageSize: 12,
  };

  container.innerHTML = `<div class="container admin-page py-4">
    ${renderAdminNav('orders')}
    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
      <h1 class="h4 mb-0">مدیریت سفارش‌ها</h1>
      <form id="admin-orders-filter" class="d-flex gap-2 align-items-center">
        <label class="form-label mb-0" for="admin-orders-status">وضعیت</label>
        <select class="form-select" id="admin-orders-status" name="status">
          <option value="">همه</option>
          ${ORDER_STATUSES.map(
            (status) => `<option value="${status}" ${state.status === status ? 'selected' : ''}>${escapeHtml(
              statusLabel(status),
            )}</option>`,
          ).join('')}
        </select>
      </form>
    </div>
    <div id="admin-orders-content">${renderLoading()}</div>
  </div>`;

  const filter = container.querySelector('#admin-orders-filter');
  const statusSelect = container.querySelector('#admin-orders-status');
  const content = container.querySelector('#admin-orders-content');

  async function load() {
    content.innerHTML = renderLoading();
    const params = new URLSearchParams();
    if (state.status) {
      params.set('status', state.status);
    }
    params.set('page', String(state.page));
    params.set('pageSize', String(state.pageSize));

    try {
      const paged = await api.get(`/admin/orders?${params.toString()}`);
      if (!paged.items || paged.items.length === 0) {
        content.innerHTML = renderEmpty('سفارشی یافت نشد.', 'bi-receipt');
        return;
      }

      content.innerHTML = `
        <div class="card"><div class="table-scroll"><table class="table admin-table mb-0">
          <thead><tr>
            <th>شماره</th><th>مشتری</th><th>تاریخ</th><th>اقلام</th><th>مبلغ</th><th>وضعیت</th><th></th>
          </tr></thead>
          <tbody>
            ${paged.items
              .map(
                (order) => `<tr>
                  <td>#${order.id.toLocaleString('fa-IR')}</td>
                  <td>
                    <div>${escapeHtml(order.customerName || '-')}</div>
                    <div class="text-muted-2 small">${escapeHtml(order.customerEmail || '')}</div>
                  </td>
                  <td>${formatDateTime(order.createdAtUtc)}</td>
                  <td>${order.itemCount.toLocaleString('fa-IR')}</td>
                  <td class="book-price">${formatToman(order.totalAmount)}</td>
                  <td>${statusBadge(order.status)}</td>
                  <td><a href="/admin/orders/${order.id}" data-link class="btn btn-sm btn-outline-primary">جزئیات</a></td>
                </tr>`,
              )
              .join('')}
          </tbody>
        </table></div></div>
        ${renderPagination(paged)}`;

      wirePagination(content, (page) => {
        state.page = page;
        load();
      });
    } catch (error) {
      content.innerHTML = renderError('بارگذاری سفارش‌ها ناموفق بود.');
      const retry = content.querySelector('[data-action="retry"]');
      if (retry) {
        retry.addEventListener('click', () => load());
      }
    }
  }

  filter.addEventListener('submit', (event) => event.preventDefault());
  statusSelect.addEventListener('change', () => {
    state.status = statusSelect.value;
    state.page = 1;
    load();
  });

  await load();
}
