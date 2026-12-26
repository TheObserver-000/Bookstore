import { api, ApiError } from '../core/api.js';
import { isAuthenticated } from '../core/auth.js';
import { escapeHtml, showToast, setButtonLoading } from '../core/ui.js';
import { formatToman } from '../core/format.js';
import { refreshCartCount } from '../components/layout.js';
import { renderLoading, renderError } from '../components/states.js';

export default async function bookDetailsPage({ container, params, navigate }) {
  container.innerHTML = `<div class="container py-4">${renderLoading()}</div>`;

  let book;
  try {
    book = await api.get(`/books/${params.id}`);
  } catch (error) {
    const message =
      error instanceof ApiError && error.status === 404
        ? 'این کتاب یافت نشد یا در دسترس نیست.'
        : 'بارگذاری اطلاعات کتاب ناموفق بود.';
    container.innerHTML = `<div class="container py-4">${renderError(message, 'bi-book')}</div>`;
    const retry = container.querySelector('[data-action="retry"]');
    if (retry) {
      retry.addEventListener('click', () => navigate(`/books/${params.id}`));
    }
    return;
  }

  const cover = book.coverUrl
    ? `<img class="book-cover-large" src="${escapeHtml(book.coverUrl)}" alt="جلد ${escapeHtml(book.title)}">`
    : `<div class="book-cover-placeholder rounded" style="aspect-ratio:3/4"><i class="bi bi-book" aria-hidden="true"></i></div>`;

  const maxQuantity = Math.max(1, book.stockQuantity || 1);

  container.innerHTML = `
    <div class="container py-4">
      <nav aria-label="مسیر" class="mb-3">
        <ol class="breadcrumb mb-0">
          <li class="breadcrumb-item"><a href="/" data-link>خانه</a></li>
          <li class="breadcrumb-item"><a href="/books" data-link>کتاب‌ها</a></li>
          <li class="breadcrumb-item active" aria-current="page">${escapeHtml(book.title)}</li>
        </ol>
      </nav>

      <div class="row g-4">
        <div class="col-12 col-md-4 col-lg-3">
          <div class="card"><div class="card-body p-2">${cover}</div></div>
        </div>
        <div class="col-12 col-md-8 col-lg-9">
          <span class="badge bg-light text-dark border mb-2">
            <i class="bi bi-tag ms-1" aria-hidden="true"></i>${escapeHtml(book.category ? book.category.name : '')}
          </span>
          <h1 class="h3 mb-2">${escapeHtml(book.title)}</h1>
          <p class="text-muted-2 mb-3">نویسنده: ${escapeHtml(book.author)}</p>

          <div class="d-flex flex-wrap align-items-center gap-3 mb-4">
            <span class="fs-4 book-price">${formatToman(book.price)}</span>
            ${
              book.isAvailable
                ? `<span class="badge status-badge status-delivered">موجود (${book.stockQuantity.toLocaleString(
                    'fa-IR',
                  )} عدد)</span>`
                : '<span class="badge status-badge status-cancelled">ناموجود</span>'
            }
          </div>

          <div class="card admin-card mb-4">
            <div class="card-body">
              <h2 class="h6 text-muted-2">درباره‌ی کتاب</h2>
              <p class="mb-0" style="white-space: pre-line">${escapeHtml(book.description)}</p>
            </div>
          </div>

          <form id="add-to-cart" class="row g-2 align-items-end"${book.isAvailable ? '' : ' hidden'}>
            <div class="col-auto">
              <label class="form-label" for="detail-quantity">تعداد</label>
              <input type="number" class="form-control" id="detail-quantity" name="quantity"
                value="1" min="1" max="${maxQuantity}" style="max-width: 7rem">
            </div>
            <div class="col-auto">
              <button type="submit" class="btn btn-primary" id="add-to-cart-btn">
                <i class="bi bi-cart-plus ms-1" aria-hidden="true"></i>افزودن به سبد خرید
              </button>
            </div>
          </form>
          <div id="add-to-cart-message"></div>
        </div>
      </div>
    </div>`;

  const form = container.querySelector('#add-to-cart');
  const messageEl = container.querySelector('#add-to-cart-message');

  if (!form) {
    return;
  }

  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    messageEl.innerHTML = '';

    if (!isAuthenticated()) {
      showToast('برای افزودن به سبد خرید ابتدا وارد حساب خود شوید.', 'info');
      navigate(`/login?returnUrl=${encodeURIComponent(`/books/${book.id}`)}`);
      return;
    }

    const quantityInput = container.querySelector('#detail-quantity');
    const quantity = Number(quantityInput.value);
    if (!Number.isInteger(quantity) || quantity < 1 || quantity > maxQuantity) {
      messageEl.innerHTML = `<div class="alert alert-danger mt-3 mb-0">تعداد باید بین ۱ تا ${maxQuantity.toLocaleString(
        'fa-IR',
      )} باشد.</div>`;
      return;
    }

    const button = container.querySelector('#add-to-cart-btn');
    setButtonLoading(button, true, 'در حال افزودن...');
    try {
      await api.post('/cart/items', { bookId: book.id, quantity });
      await refreshCartCount();
      showToast('کتاب به سبد خرید افزوده شد.', 'success');
      messageEl.innerHTML = `<div class="alert alert-success mt-3 mb-0">
        کتاب «${escapeHtml(book.title)}» به سبد خرید افزوده شد.
        <a href="/cart" data-link class="alert-link">مشاهده سبد خرید</a>
      </div>`;
    } catch (error) {
      const text =
        error instanceof ApiError && error.status === 409
          ? 'موجودی کافی برای این تعداد وجود ندارد.'
          : 'افزودن به سبد خرید ناموفق بود.';
      messageEl.innerHTML = `<div class="alert alert-danger mt-3 mb-0">${escapeHtml(text)}</div>`;
    } finally {
      setButtonLoading(button, false);
    }
  });
}
