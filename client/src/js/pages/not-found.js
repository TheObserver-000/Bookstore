export default async function notFoundPage({ container }) {
  container.innerHTML = `
    <div class="container py-5">
      <div class="state-block">
        <i class="bi bi-signpost-2 state-icon" aria-hidden="true"></i>
        <h1 class="h4 mb-2">صفحه یافت نشد</h1>
        <p class="mb-4">صفحه‌ای که به دنبال آن هستید وجود ندارد یا منتقل شده است.</p>
        <a href="/" data-link class="btn btn-primary">بازگشت به خانه</a>
      </div>
    </div>`;
}
