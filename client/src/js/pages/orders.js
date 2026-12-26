import { api } from '../core/api.js';
import { escapeHtml } from '../core/ui.js';
import { formatToman, formatDateTime, statusBadge } from '../core/format.js';
import { renderPagination, wirePagination } from '../components/pagination.js';
import { renderLoading, renderError, renderEmpty } from '../components/states.js';

export default async function ordersPage({ container, query }) {
  let page = query.page ? Math.max(1, Number(query.page)) : 1;

  container.innerHTML = `
    <div class="container py-4">
      <div class="page-header">
        <h1 class="h3">سفارش‌های من</h1>
        <p class="text-muted-2 mb-0">تاریخچه‌ی سفارش‌های ثبت‌شده</p>
      </div>
      <div id="orders-content">${renderLoading()}</div>
    </div>`;

  const content = container.querySelector('#orders-content');

  async function load() {
    content.innerHTML = renderLoading('در حال بارگذاری سفارش‌ها...');
    try {
      const paged = await api.get(`/orders?page=${page}&pageSize=10`);
      if (!paged.items || paged.items.length === 0) {
        content.innerHTML = `<div class="card"><div class="card-body">
          ${renderEmpty('هنوز سفارشی ثبت نکرده‌اید.', 'bi-receipt')}
          <div class="text-center"><a href="/books" data-link class="btn btn-primary">شروع خرید</a></div>
        </div></div>`;
        return;
      }

      content.innerHTML = `
        <div class="card"><div class="table-scroll"><table class="table admin-table mb-0">
          <thead><tr>
            <th>شماره سفارش</th><th>تاریخ</th><th>تعداد اقلام</th><th>مبلغ</th><th>وضعیت</th><th></th>
          </tr></thead>
          <tbody>
            ${paged.items
              .map(
                (order) => `<tr>
                  <td>#${order.id.toLocaleString('fa-IR')}</td>
                  <td>${formatDateTime(order.createdAtUtc)}</td>
                  <td>${order.itemCount.toLocaleString('fa-IR')}</td>
                  <td class="book-price">${formatToman(order.totalAmount)}</td>
                  <td>${statusBadge(order.status)}</td>
                  <td>
                    <a href="/orders/${order.id}" data-link class="btn btn-sm btn-outline-primary">جزئیات</a>
                  </td>
                </tr>`,
              )
              .join('')}
          </tbody>
        </table></div></div>
        ${renderPagination(paged)}`;

      wirePagination(content, (nextPage) => {
        page = nextPage;
        const url = page > 1 ? `/orders?page=${page}` : '/orders';
        window.history.pushState(null, '', url);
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

  await load();
}
