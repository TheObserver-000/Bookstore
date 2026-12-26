import { escapeHtml } from '../core/ui.js';
import { formatToman } from '../core/format.js';

export function renderBookCard(book) {
  const cover = book.coverUrl
    ? `<img class="book-cover" src="${escapeHtml(book.coverUrl)}" alt="جلد ${escapeHtml(book.title)}" loading="lazy">`
    : `<div class="book-cover-placeholder"><i class="bi bi-book" aria-hidden="true"></i></div>`;

  const availability = book.isAvailable
    ? '<span class="badge status-badge status-delivered">موجود</span>'
    : '<span class="badge status-badge status-cancelled">ناموجود</span>';

  return `<div class="col">
    <article class="card book-card h-100">
      ${cover}
      <div class="card-body d-flex flex-column">
        <span class="badge bg-light text-dark border align-self-start mb-2">${escapeHtml(
          book.category && book.category.name ? book.category.name : '',
        )}</span>
        <h3 class="card-title">
          <a class="stretched-link text-decoration-none text-reset" href="/books/${book.id}" data-link>
            ${escapeHtml(book.title)}
          </a>
        </h3>
        <p class="text-muted-2 small mb-2">${escapeHtml(book.author)}</p>
        <div class="mt-auto d-flex justify-content-between align-items-center">
          <span class="book-price">${formatToman(book.price)}</span>
          ${availability}
        </div>
      </div>
    </article>
  </div>`;
}

export function renderBookGrid(books) {
  return books.map(renderBookCard).join('');
}
