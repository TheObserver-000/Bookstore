export function renderAdminNav(active) {
  const items = [
    { key: 'dashboard', href: '/admin', label: 'داشبورد', icon: 'bi-speedometer2' },
    { key: 'books', href: '/admin/books', label: 'کتاب‌ها', icon: 'bi-journal-bookmark' },
    { key: 'categories', href: '/admin/categories', label: 'دسته‌بندی‌ها', icon: 'bi-tags' },
    { key: 'orders', href: '/admin/orders', label: 'سفارش‌ها', icon: 'bi-receipt' },
  ];

  return `<ul class="nav nav-pills bookstore-nav gap-1 mb-4">
    ${items
      .map(
        (item) => `<li class="nav-item">
          <a class="nav-link${item.key === active ? ' active' : ''}" href="${item.href}" data-link>
            <i class="bi ${item.icon} ms-1" aria-hidden="true"></i>${item.label}
          </a>
        </li>`,
      )
      .join('')}
  </ul>`;
}
