import { api } from '../core/api.js';
import { escapeHtml } from '../core/ui.js';
import { renderBookGrid } from '../components/bookCard.js';
import { renderLoading, renderError, renderEmpty } from '../components/states.js';

export default async function homePage({ container }) {
  container.innerHTML = `
    <section class="bookstore-hero py-5">
      <div class="container">
        <div class="row align-items-center g-4">
          <div class="col-lg-7">
            <h1 class="display-6 fw-bold mb-3">کتاب‌خانه‌ی فارسی، ساده و در دسترس</h1>
            <p class="lead text-secondary mb-4">
              کتاب‌های محبوب را جست‌وجو کنید، به سبد خرید اضافه کنید و سفارش خود را پیگیری کنید.
            </p>
            <div class="d-flex flex-wrap gap-2">
              <a class="btn btn-primary" href="/books" data-link>
                <i class="bi bi-journal-bookmark ms-1" aria-hidden="true"></i>مشاهده کتاب‌ها
              </a>
              <a class="btn btn-outline-primary" href="/register" data-link>ساخت حساب کاربری</a>
            </div>
          </div>
          <div class="col-lg-5 text-center">
            <i class="bi bi-book-half bookstore-brand" style="font-size: 6rem" aria-hidden="true"></i>
          </div>
        </div>
      </div>
    </section>

    <section class="container py-4">
      <h2 class="h4 mb-3">دسته‌بندی‌ها</h2>
      <div id="home-categories" class="d-flex flex-wrap gap-2">${renderLoading('در حال بارگذاری دسته‌بندی‌ها...')}</div>
    </section>

    <section class="container pb-5">
      <div class="d-flex justify-content-between align-items-center mb-3">
        <h2 class="h4 mb-0">تازه‌ترین کتاب‌ها</h2>
        <a href="/books" data-link class="btn btn-sm btn-outline-primary">همه کتاب‌ها</a>
      </div>
      <div id="home-books" class="row row-cols-1 row-cols-sm-2 row-cols-lg-4 g-4">
        ${renderLoading('در حال بارگذاری کتاب‌ها...')}
      </div>
    </section>`;

  const categoriesEl = container.querySelector('#home-categories');
  const booksEl = container.querySelector('#home-books');

  try {
    const categories = await api.get('/categories');
    if (!categories || categories.length === 0) {
      categoriesEl.innerHTML = renderEmpty('دسته‌بندی‌ای ثبت نشده است.', 'bi-tags');
    } else {
      categoriesEl.innerHTML = categories
        .map(
          (category) =>
            `<a class="btn btn-sm btn-outline-primary" href="/books?categoryId=${category.id}" data-link>
              <i class="bi bi-tag ms-1" aria-hidden="true"></i>${escapeHtml(category.name)}
            </a>`,
        )
        .join('');
    }
  } catch (error) {
    categoriesEl.innerHTML = renderError('بارگذاری دسته‌بندی‌ها ناموفق بود.');
  }

  try {
    const paged = await api.get('/books?page=1&pageSize=8');
    if (!paged || !paged.items || paged.items.length === 0) {
      booksEl.innerHTML = `<div class="col-12">${renderEmpty('هنوز کتابی ثبت نشده است.', 'bi-journal')}</div>`;
    } else {
      booksEl.innerHTML = renderBookGrid(paged.items);
    }
  } catch (error) {
    booksEl.innerHTML = `<div class="col-12">${renderError('بارگذاری کتاب‌ها ناموفق بود.')}</div>`;
  }
}
