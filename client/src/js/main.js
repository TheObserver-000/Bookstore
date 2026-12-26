import 'vazirmatn/Vazirmatn-Variable-font-face.css';
import 'bootstrap/dist/css/bootstrap.rtl.min.css';
import 'bootstrap-icons/font/bootstrap-icons.min.css';
import '../css/main.css';
import 'bootstrap/dist/js/bootstrap.bundle.min.js';

const app = document.getElementById('app');

if (app) {
  app.innerHTML = `
    <div class="bookstore-shell">
      <header class="bookstore-hero py-4 mb-4">
        <div class="container d-flex flex-wrap align-items-center justify-content-between gap-3">
          <div class="d-flex align-items-center gap-2">
            <i class="bi bi-book-half fs-3 bookstore-brand" aria-hidden="true"></i>
            <div>
              <h1 class="h4 mb-0 bookstore-brand">کتاب‌فروشی بوک‌استور</h1>
              <p class="text-secondary small mb-0">کتاب‌های فارسی، آنلاین و در دسترس</p>
            </div>
          </div>
          <span class="badge text-bg-light border px-3 py-2">در حال راه‌اندازی فروشگاه</span>
        </div>
      </header>

      <main class="container flex-grow-1">
        <section class="card border-0 shadow-sm">
          <div class="card-body p-4 text-center">
            <i class="bi bi-shop-window fs-1 text-secondary" aria-hidden="true"></i>
            <h2 class="h5 mt-3">پیشخوان فروشگاه آماده می‌شود</h2>
            <p class="text-secondary mb-0">پس از تکمیل راه‌اندازی، فهرست کتاب‌ها و مدیریت فروشگاه در همین صفحه نمایش داده می‌شود.</p>
          </div>
        </section>
      </main>

      <footer class="container py-4 text-center text-secondary small">
        © کتاب‌فروشی بوک‌استور
      </footer>
    </div>
  `;
}
