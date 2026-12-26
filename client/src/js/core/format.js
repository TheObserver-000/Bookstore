import { escapeHtml } from './ui.js';

const numberFormatter = (() => {
  try {
    return new Intl.NumberFormat('fa-IR');
  } catch {
    return null;
  }
})();

export function formatNumber(value) {
  const numeric = Number(value);
  if (Number.isNaN(numeric)) {
    return '-';
  }
  if (numberFormatter) {
    return numberFormatter.format(numeric);
  }
  return numeric.toLocaleString();
}

export function formatToman(value) {
  return `${formatNumber(value)} تومان`;
}

function formatWith(options, iso) {
  if (!iso) {
    return '-';
  }
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) {
    return '-';
  }
  try {
    return new Intl.DateTimeFormat('fa-IR', options).format(date);
  } catch {
    return date.toLocaleString();
  }
}

export function formatDateTime(iso) {
  return formatWith({ dateStyle: 'medium', timeStyle: 'short' }, iso);
}

const STATUS_LABELS = {
  Pending: 'در انتظار',
  Confirmed: 'تأیید شده',
  Shipped: 'ارسال شده',
  Delivered: 'تحویل شده',
  Cancelled: 'لغو شده',
};

const STATUS_CLASSES = {
  Pending: 'status-pending',
  Confirmed: 'status-confirmed',
  Shipped: 'status-shipped',
  Delivered: 'status-delivered',
  Cancelled: 'status-cancelled',
};

export const ORDER_STATUSES = ['Pending', 'Confirmed', 'Shipped', 'Delivered', 'Cancelled'];

export function statusLabel(status) {
  return STATUS_LABELS[status] || status || '-';
}

export function statusClass(status) {
  return STATUS_CLASSES[status] || 'status-pending';
}

export function statusBadge(status) {
  return `<span class="badge status-badge ${statusClass(status)}">${escapeHtml(statusLabel(status))}</span>`;
}

const NEXT_STATUSES = {
  Pending: ['Confirmed', 'Cancelled'],
  Confirmed: ['Shipped', 'Cancelled'],
  Shipped: ['Delivered'],
  Delivered: [],
  Cancelled: [],
};

export function nextStatuses(current) {
  return NEXT_STATUSES[current] || [];
}

export function canCustomerCancel(status) {
  return status === 'Pending';
}
