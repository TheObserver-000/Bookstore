import { api } from '../core/api.js';
import { escapeHtml, showToast, confirmAction, setButtonLoading } from '../core/ui.js';
import { formatToman } from '../core/format.js';
import { renderAdminNav } from './nav.js';
import { renderPagination, wirePagination } from '../components/pagination.js';
import { renderLoading, renderError, renderEmpty } from '../components/states.js';

export default async function adminBooksPage({ container, query }) {
  const state = {
    search: query.search || '',
    categoryId: query.categoryId ? Number(query.categoryId) : null,
    includeInactive: query.includeInactive === 'true',
    page: query.page ? Math.max(1, Number(query.page)) : 1,
    pageSize: 12,
  };

  container.innerHTML = `<div class="container admin-page py-4">
    ${renderAdminNav('books')}
    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
      <h1 class="h4 mb-0">مدیریت کتاب‌ها</h1>
      <a href="/admin/books/new" data-link class="btn btn-primary">
        <i class="bi bi-plus-lg ms-1" aria-hidden="true"></i>کتاب جدید
      </a>
    </div>
    <form id="admin-books-filters" class="row g-2 align-items-end mb-3">
      <div class="col-12 col-md-4">
        <label class="form-label" for="admin-books-search">جست‌وجو</label>
        <input type="search" class="form-control" id="admin-books-search" name="search"
          value="${escapeHtml(state.search)}" maxlength="100">
      </div>
      <div class="col-12 col-md-3">
        <label class="form-label" for="admin-books-category">دسته‌بندی</label>
        <select class="form-select" id="admin-books-category" name="categoryId">
          <option value="">همه</option>
        </select>
      </div>
      <div class="col-12 col-md-3">
        <div class="form-check mt-4">
          <input class="form-check-input" type="checkbox" id="admin-books-inactive" name="includeInactive"
            ${state.includeInactive ? 'checked' : ''}>
          <label class="form-check-label" for="admin-books-inactive">نمایش کتاب‌های غیرفعال</label>
        </div>
      </div>
      <div class="col-12 col-md-2 d-grid">
        <button type="submit" class="btn btn-outline-primary">اعمال</button>
      </div>
    </form>
    <div id="admin-books-content">${renderLoading()}</div>
  </div>`;

  const form = container.querySelector('#admin-books-filters');
  const searchInput = container.querySelector('#admin-books-search');
  const categorySelect = container.querySelector('#admin-books-category');
  const inactiveCheckbox = container.querySelector('#admin-books-inactive');
  const content = container.querySelector('#admin-books-content');

  try {
    const categories = await api.get('/admin/categories');
    for (const category of categories || []) {
      const option = document.createElement('option');
      option.value = String(category.id);
      option.textContent = category.isActive ? category.name : `${category.name} (غیرفعال)`;
      if (state.categoryId === category.id) {
        option.selected = true;
      }
      categorySelect.appendChild(option);
    }
  } catch {
    /* ignore */
  }

  async function load() {
    content.innerHTML = renderLoading();
    const params = new URLSearchParams();
    if (state.search) {
      params.set('search', state.search);
    }
    if (state.categoryId) {
      params.set('categoryId', String(state.categoryId));
    }
    params.set('includeInactive', String(state.includeInactive));
    params.set('page', String(state.page));
    params.set('pageSize', String(state.pageSize));

    try {
      const paged = await api.get(`/admin/books?${params.toString()}`);
      if (!paged.items || paged.items.length === 0) {
        content.innerHTML = renderEmpty('کتابی یافت نشد.', 'bi-journal');
        return;
      }

      content.innerHTML = `
        <div class="card"><div class="table-scroll"><table class="table admin-table mb-0">
          <thead><tr>
            <th></th><th>عنوان</th><th>نویسنده</th><th>دسته‌بندی</th><th>قیمت</th>
            <th>موجودی</th><th>وضعیت</th><th>جلد</th><th></th>
          </tr></thead>
          <tbody>${paged.items.map(renderRow).join('')}</tbody>
        </table></div></div>
        ${renderPagination(paged)}`;

      wirePagination(content, (page) => {
        state.page = page;
        load();
      });
      wireActions(paged.items);
    } catch (error) {
      content.innerHTML = renderError('بارگذاری کتاب‌ها ناموفق بود.');
      const retry = content.querySelector('[data-action="retry"]');
      if (retry) {
        retry.addEventListener('click', () => load());
      }
    }
  }

  function renderRow(book) {
    const thumb = book.coverUrl
      ? `<img src="${escapeHtml(book.coverUrl)}" alt="" width="36" height="48" class="rounded object-fit-cover">`
      : '<i class="bi bi-book text-muted-2" aria-hidden="true"></i>';
    const status = book.isActive
      ? '<span class="badge status-badge status-delivered">فعال</span>'
      : '<span class="badge status-badge status-cancelled">غیرفعال</span>';
    const coverStatus = book.coverUrl
      ? '<span class="badge bg-light text-dark border">دارد</span>'
      : '<span class="badge bg-light text-dark border">ندارد</span>';

    return `<tr>
      <td>${thumb}</td>
      <td>${escapeHtml(book.title)}</td>
      <td>${escapeHtml(book.author)}</td>
      <td>${escapeHtml(book.category ? book.category.name : '')}</td>
      <td class="book-price">${formatToman(book.price)}</td>
      <td>${book.stockQuantity.toLocaleString('fa-IR')}</td>
      <td>${status}</td>
      <td>${coverStatus}</td>
      <td class="text-nowrap">
        <a href="/admin/books/${book.id}/edit" data-link class="btn btn-sm btn-outline-primary">ویرایش</a>
        <button type="button" class="btn btn-sm ${book.isActive ? 'btn-outline-danger' : 'btn-outline-success'}"
          data-action="toggle" data-id="${book.id}" data-active="${book.isActive}">
          ${book.isActive ? 'غیرفعال' : 'فعال'}
        </button>
      </td>
    </tr>`;
  }

  function wireActions(items) {
    content.querySelectorAll('[data-action="toggle"]').forEach((button) => {
      button.addEventListener('click', async () => {
        const id = Number(button.getAttribute('data-id'));
        const isActive = button.getAttribute('data-active') === 'true';
        const target = !isActive;
        const book = items.find((item) => item.id === id);
        const confirmed = await confirmAction(
          target ? `کتاب «${book ? book.title : id}» فعال شود؟` : `کتاب «${book ? book.title : id}» غیرفعال شود؟`,
          { title: 'تغییر وضعیت', confirmLabel: target ? 'فعال‌سازی' : 'غیرفعال‌سازی', danger: !target },
        );
        if (!confirmed) {
          return;
        }
        setButtonLoading(button, true, '...');
        try {
          await api.patch(`/admin/books/${id}/activation`, { isActive: target });
          showToast('وضعیت کتاب به‌روزرسانی شد.', 'success');
          await load();
        } catch (error) {
          setButtonLoading(button, false);
          showToast('تغییر وضعیت ناموفق بود.', 'danger');
        }
      });
    });
  }

  form.addEventListener('submit', (event) => {
    event.preventDefault();
    state.search = searchInput.value.trim();
    state.categoryId = categorySelect.value ? Number(categorySelect.value) : null;
    state.includeInactive = inactiveCheckbox.checked;
    state.page = 1;
    load();
  });

  await load();
}
