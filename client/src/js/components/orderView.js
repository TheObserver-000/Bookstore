import { escapeHtml } from '../core/ui.js';
import { formatToman, formatDateTime, statusLabel } from '../core/format.js';

export function renderHistory(history) {
  if (!history || history.length === 0) {
    return '';
  }
  return `<ol class="list-group list-group-numbered">
    ${history
      .map(
        (entry) => `<li class="list-group-item d-flex justify-content-between gap-2">
          <div>
            <div class="fw-semibold">
              ${entry.fromStatus ? `${escapeHtml(statusLabel(entry.fromStatus))} ← ` : ''}${escapeHtml(
                statusLabel(entry.toStatus),
              )}
            </div>
            ${entry.note ? `<div class="text-muted-2 small">یادداشت: ${escapeHtml(entry.note)}</div>` : ''}
          </div>
          <div class="text-muted-2 small text-end">
            <div>${escapeHtml(entry.changedBy || '')}</div>
            <div>${formatDateTime(entry.changedAtUtc)}</div>
          </div>
        </li>`,
      )
      .join('')}
  </ol>`;
}

export function renderOrderItems(items, totalAmount) {
  return `<div class="card"><div class="table-scroll"><table class="table admin-table mb-0">
    <thead><tr><th>کتاب</th><th>قیمت واحد</th><th>تعداد</th><th>جمع</th></tr></thead>
    <tbody>
      ${items
        .map(
          (item) => `<tr>
            <td>${escapeHtml(item.bookTitle)}</td>
            <td>${formatToman(item.unitPrice)}</td>
            <td>${item.quantity.toLocaleString('fa-IR')}</td>
            <td class="book-price">${formatToman(item.lineTotal)}</td>
          </tr>`,
        )
        .join('')}
    </tbody>
    <tfoot><tr>
      <th colspan="3" class="text-end">مبلغ کل</th>
      <th class="book-price">${formatToman(totalAmount)}</th>
    </tr></tfoot>
  </table></div></div>`;
}
