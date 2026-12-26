import { api } from '../core/api.js';
import { escapeHtml } from '../core/ui.js';
import { renderBookGrid } from '../components/bookCard.js';
import { renderLoading, renderError, renderEmpty } from '../components/states.js';
import { renderPagination, wirePagination } from '../components/pagination.js';

function buildQuery(state) {
  const params = new URLSearchParams();
  if (state.search) {
    params.set('search', state.search);
  }
  if (state.categoryId) {
    params.set('categoryId', String(state.categoryId));
  }
  if (state.page > 1) {
    params.set('page', String(state.page));
  }
  const queryString = params.toString();
  return queryString ? `?${queryString}` : '';
}

export default async function catalogPage({ container, query }) {
  const state = {
    search: query.search || '',
    categoryId: query.categoryId ? Number(query.categoryId) : null,
    page: query.page ? Math.max(1, Number(query.page)) : 1,
    pageSize: 12,
  };

  container.innerHTML = `
    <div class="container py-4">
      <div class="page-header">
        <h1 class="h3">کتاب‌ها</h1>
        <p class="text-muted-2 mb-0">جست‌وجو و مرور کتاب‌های موجود در فروشگاه</p>
      </div>

      <form id="catalog-filters" class="row g-2 align-items-end mb-4" role="search">
        <div class="col-12 col-md-6">
          <label class="form-label" for="catalog-search">جست‌وجو</label>
          <input type="search" class="form-control" id="catalog-search" name="search"
            placeholder="نام کتاب..." value="${escapeHtml(state.search)}" maxlength="100">
        </div>
        <div class="col-12 col-md-4">
          <label class="form-label" for="catalog-category">دسته‌بندی</label>
          <select class="form-select" id="catalog-category" name="categoryId">
            <option value="">همه دسته‌بندی‌ها</option>
          </select>
        </div>
        <div class="col-12 col-md-2 d-grid">
          <button type="submit" class="btn btn-primary">
            <i class="bi bi-search ms-1" aria-hidden="true"></i>جست‌وجو
          </button>
        </div>
      </form>

      <div id="catalog-results">${renderLoading()}</div>
    </div>`;

  const form = container.querySelector('#catalog-filters');
  const searchInput = container.querySelector('#catalog-search');
  const categorySelect = container.querySelector('#catalog-category');
  const resultsEl = container.querySelector('#catalog-results');

  try {
    const categories = await api.get('/categories');
    for (const category of categories || []) {
      const option = document.createElement('option');
      option.value = String(category.id);
      option.textContent = category.name;
      if (state.categoryId === category.id) {
        option.selected = true;
      }
      categorySelect.appendChild(option);
    }
  } catch {
    /* categories are optional for filtering */
  }

  function syncUrl() {
    const url = `/books${buildQuery(state)}`;
    if (url !== `${window.location.pathname}${window.location.search}`) {
      window.history.pushState(null, '', url);
    }
  }

  async function load() {
    resultsEl.innerHTML = renderLoading();
    const params = new URLSearchParams();
    if (state.search) {
      params.set('search', state.search);
    }
    if (state.categoryId) {
      params.set('categoryId', String(state.categoryId));
    }
    params.set('page', String(state.page));
    params.set('pageSize', String(state.pageSize));

    try {
      const paged = await api.get(`/books?${params.toString()}`);
      if (!paged.items || paged.items.length === 0) {
        resultsEl.innerHTML = renderEmpty('کتابی با این مشخصات یافت نشد.', 'bi-search');
        return;
      }
      resultsEl.innerHTML = `
        <div class="row row-cols-1 row-cols-sm-2 row-cols-lg-3 row-cols-xl-4 g-4">
          ${renderBookGrid(paged.items)}
        </div>
        <p class="text-muted-2 small mt-4 mb-0">${escapeHtml(
          `${paged.totalCount.toLocaleString('fa-IR')} کتاب`,
        )}</p>
        ${renderPagination(paged)}`;

      wirePagination(resultsEl, (page) => {
        state.page = page;
        syncUrl();
        load();
      });
    } catch (error) {
      resultsEl.innerHTML = renderError('بارگذاری کتاب‌ها ناموفق بود.');
      const retry = resultsEl.querySelector('[data-action="retry"]');
      if (retry) {
        retry.addEventListener('click', () => load());
      }
    }
  }

  form.addEventListener('submit', (event) => {
    event.preventDefault();
    state.search = searchInput.value.trim();
    state.categoryId = categorySelect.value ? Number(categorySelect.value) : null;
    state.page = 1;
    syncUrl();
    load();
  });

  categorySelect.addEventListener('change', () => {
    state.categoryId = categorySelect.value ? Number(categorySelect.value) : null;
    state.search = searchInput.value.trim();
    state.page = 1;
    syncUrl();
    load();
  });

  await load();
}
