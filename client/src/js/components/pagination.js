function pageItem(page, label, { active = false, disabled = false, aria } = {}) {
  const classes = ['page-item'];
  if (active) {
    classes.push('active');
  }
  if (disabled) {
    classes.push('disabled');
  }
  return `<li class="${classes.join(' ')}">
    <button type="button" class="page-link" data-page="${page}"
      ${disabled ? 'disabled' : ''} ${aria ? `aria-label="${aria}"` : ''}>${label}</button>
  </li>`;
}

export function renderPagination(paged, { maxButtons = 5 } = {}) {
  if (!paged || !paged.totalPages || paged.totalPages <= 1) {
    return '';
  }

  const { page, totalPages } = paged;
  const start = Math.max(1, page - Math.floor(maxButtons / 2));
  const end = Math.min(totalPages, start + maxButtons - 1);
  const adjustedStart = Math.max(1, end - maxButtons + 1);

  let items = '';
  items += pageItem(page - 1, '<i class="bi bi-chevron-right" aria-hidden="true"></i>', {
    disabled: page <= 1,
    aria: 'قبلی',
  });

  for (let i = adjustedStart; i <= end; i += 1) {
    items += pageItem(i, String(i).replace(/\d/g, (d) => '۰۱۲۳۴۵۶۷۸۹'[d]), { active: i === page });
  }

  items += pageItem(page + 1, '<i class="bi bi-chevron-left" aria-hidden="true"></i>', {
    disabled: page >= totalPages,
    aria: 'بعدی',
  });

  return `<nav aria-label="صفحه‌بندی">
    <ul class="pagination justify-content-center">${items}</ul>
  </nav>`;
}

export function wirePagination(container, onPage) {
  container.querySelectorAll('.page-link[data-page]').forEach((button) => {
    button.addEventListener('click', () => {
      if (button.disabled) {
        return;
      }
      const page = Number(button.getAttribute('data-page'));
      if (!Number.isNaN(page) && page >= 1) {
        onPage(page);
      }
    });
  });
}
