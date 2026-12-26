import { api } from '../core/api.js';
import { escapeHtml } from '../core/ui.js';
import { ORDER_STATUSES, statusLabel } from '../core/format.js';
import { renderAdminNav } from './nav.js';
import { renderLoading, renderError } from '../components/states.js';

function summaryCard(label, value, icon) {
  return `<div class="col-6 col-lg-3">
    <div class="card summary-card h-100"><div class="card-body d-flex align-items-center gap-3">
      <i class="bi ${icon} fs-3" style="color:var(--color-accent)" aria-hidden="true"></i>
      <div>
        <div class="summary-value">${value.toLocaleString('fa-IR')}</div>
        <div class="summary-label">${label}</div>
      </div>
    </div></div>
  </div>`;
}

export default async function adminDashboardPage({ container }) {
  container.innerHTML = `<div class="container admin-page py-4">
    ${renderAdminNav('dashboard')}
    <div id="dashboard-content">${renderLoading()}</div>
  </div>`;

  const content = container.querySelector('#dashboard-content');

  async function load() {
    content.innerHTML = renderLoading();
    let summary;
    try {
      summary = await api.get('/admin/dashboard');
    } catch (error) {
      content.innerHTML = renderError('بارگذاری داشبورد ناموفق بود.');
      const retry = content.querySelector('[data-action="retry"]');
      if (retry) {
        retry.addEventListener('click', () => load());
      }
      return;
    }

    const byStatus = summary.ordersByStatus || {};

    content.innerHTML = `
      <div class="row g-3 mb-4">
        ${summaryCard('کتاب‌های فعال', summary.activeBooks, 'bi-journal-check')}
        ${summaryCard('کل کتاب‌ها', summary.totalBooks, 'bi-journals')}
        ${summaryCard('دسته‌بندی‌های فعال', summary.activeCategories, 'bi-tags')}
        ${summaryCard('کل دسته‌بندی‌ها', summary.totalCategories, 'bi-tags-fill')}
        ${summaryCard('مشتریان', summary.totalCustomers, 'bi-people')}
        ${summaryCard('کل سفارش‌ها', summary.totalOrders, 'bi-receipt')}
      </div>

      <div class="card">
        <div class="card-body">
          <h2 class="h6 text-muted-2 mb-3">سفارش‌ها بر اساس وضعیت</h2>
          <div class="row g-3">
            ${ORDER_STATUSES.map(
              (status) => `<div class="col-6 col-md">
                <div class="border rounded p-3 text-center">
                  <div class="fs-4 fw-bold">${(byStatus[status] || 0).toLocaleString('fa-IR')}</div>
                  <div class="summary-label">${escapeHtml(statusLabel(status))}</div>
                </div>
              </div>`,
            ).join('')}
          </div>
        </div>
      </div>`;
  }

  await load();
}
