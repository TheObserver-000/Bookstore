import 'vazirmatn/Vazirmatn-Variable-font-face.css';
import 'bootstrap/dist/css/bootstrap.rtl.min.css';
import 'bootstrap-icons/font/bootstrap-icons.min.css';
import '../css/main.css';
import 'bootstrap/dist/js/bootstrap.bundle.min.js';

import { register, start, onChange, navigate } from './core/router.js';
import { loadCurrentUser, clearUser } from './core/auth.js';
import { setUnauthorizedHandler } from './core/api.js';
import { mountShell } from './components/layout.js';

import homePage from './pages/home.js';
import catalogPage from './pages/catalog.js';
import bookDetailsPage from './pages/book-details.js';
import loginPage from './pages/login.js';
import registerPage from './pages/register.js';
import cartPage from './pages/cart.js';
import checkoutPage from './pages/checkout.js';
import ordersPage from './pages/orders.js';
import orderDetailsPage from './pages/order-details.js';
import accountPage from './pages/account.js';
import forbiddenPage from './pages/forbidden.js';
import notFoundPage from './pages/not-found.js';

import adminDashboardPage from './admin/dashboard.js';
import adminBooksPage from './admin/books.js';
import adminBookEditPage from './admin/book-edit.js';
import adminCategoriesPage from './admin/categories.js';
import adminOrdersPage from './admin/orders.js';
import adminOrderDetailsPage from './admin/order-details.js';

const app = document.getElementById('app');
const main = mountShell(app);

setUnauthorizedHandler(() => {
  clearUser();
  const returnUrl = `${window.location.pathname}${window.location.search}`;
  navigate(`/login?returnUrl=${encodeURIComponent(returnUrl)}`, { replace: true });
});

onChange(({ options }) => {
  document.title = options && options.title ? `${options.title} | کتاب‌فروشی بوک‌استور` : 'کتاب‌فروشی بوک‌استور';
});

register('/', homePage, { title: 'خانه' });
register('/books', catalogPage, { title: 'کتاب‌ها' });
register('/books/:id', bookDetailsPage, { title: 'جزئیات کتاب' });
register('/login', loginPage, { title: 'ورود' });
register('/register', registerPage, { title: 'ثبت‌نام' });
register('/cart', cartPage, { guard: 'auth', title: 'سبد خرید' });
register('/checkout', checkoutPage, { guard: 'auth', title: 'تسویه حساب' });
register('/orders', ordersPage, { guard: 'auth', title: 'سفارش‌های من' });
register('/orders/:id', orderDetailsPage, { guard: 'auth', title: 'جزئیات سفارش' });
register('/account', accountPage, { guard: 'auth', title: 'حساب کاربری' });
register('/forbidden', forbiddenPage, { title: 'دسترسی مجاز نیست' });

register('/admin', adminDashboardPage, { guard: 'admin', title: 'داشبورد مدیریت' });
register('/admin/books', adminBooksPage, { guard: 'admin', title: 'مدیریت کتاب‌ها' });
register('/admin/books/new', adminBookEditPage, { guard: 'admin', title: 'کتاب جدید' });
register('/admin/books/:id/edit', adminBookEditPage, { guard: 'admin', title: 'ویرایش کتاب' });
register('/admin/categories', adminCategoriesPage, { guard: 'admin', title: 'مدیریت دسته‌بندی‌ها' });
register('/admin/orders', adminOrdersPage, { guard: 'admin', title: 'مدیریت سفارش‌ها' });
register('/admin/orders/:id', adminOrderDetailsPage, { guard: 'admin', title: 'جزئیات سفارش' });

async function bootstrap() {
  await loadCurrentUser();
  start(main, { notFound: notFoundPage });
}

bootstrap();
