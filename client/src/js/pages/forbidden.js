export default async function forbiddenPage({ container }) {
  container.innerHTML = `
    <div class="container py-5">
      <div class="state-block">
        <i class="bi bi-shield-lock state-icon" aria-hidden="true"></i>
        <h1 class="h4 mb-2">دسترسی مجاز نیست</h1>
        <p class="mb-4">شما اجازه‌ی مشاهده‌ی این صفحه را ندارید.</p>
        <a href="/" data-link class="btn btn-primary">بازگشت به خانه</a>
      </div>
    </div>`;
}
