import { escapeHtml } from '../core/ui.js';

export function renderLoading(message = 'در حال بارگذاری...') {
  return `<div class="state-block" role="status">
    <div class="spinner-border" role="status" aria-hidden="true"></div>
    <p class="mt-3 mb-0">${escapeHtml(message)}</p>
  </div>`;
}

export function renderEmpty(message = 'موردی یافت نشد.', icon = 'bi-inbox') {
  return `<div class="state-block">
    <i class="bi ${icon} state-icon" aria-hidden="true"></i>
    <p class="mb-0">${escapeHtml(message)}</p>
  </div>`;
}

export function renderError(message = 'خطایی رخ داد. لطفاً دوباره تلاش کنید.', icon = 'bi-exclamation-triangle') {
  return `<div class="state-block">
    <i class="bi ${icon} state-icon" aria-hidden="true"></i>
    <p class="mb-3">${escapeHtml(message)}</p>
    <button type="button" class="btn btn-outline-primary btn-sm" data-action="retry">
      <i class="bi bi-arrow-clockwise ms-1" aria-hidden="true"></i>تلاش دوباره
    </button>
  </div>`;
}
