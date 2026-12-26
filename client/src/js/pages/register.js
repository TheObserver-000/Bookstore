import { register } from '../core/auth.js';
import { ApiError } from '../core/api.js';
import {
  showAlert,
  clearAlerts,
  applyProblemToForm,
  setButtonLoading,
  safeReturnUrl,
  isValidEmail,
} from '../core/ui.js';

export default async function registerPage({ container, query, navigate }) {
  const returnUrl = safeReturnUrl(query.returnUrl);

  container.innerHTML = `
    <div class="container py-5">
      <div class="row justify-content-center">
        <div class="col-12 col-md-8 col-lg-6">
          <div class="card">
            <div class="card-body p-4">
              <h1 class="h4 mb-1">ساخت حساب کاربری</h1>
              <p class="text-muted-2 mb-4">برای خرید و پیگیری سفارش‌ها ثبت‌نام کنید.</p>

              <div id="register-alerts"></div>

              <form id="register-form" novalidate>
                <div class="mb-3">
                  <label class="form-label" for="register-fullname">نام و نام خانوادگی</label>
                  <input type="text" class="form-control" id="register-fullname" name="fullName"
                    autocomplete="name" minlength="2" maxlength="150" required>
                </div>
                <div class="mb-3">
                  <label class="form-label" for="register-email">ایمیل</label>
                  <input type="email" class="form-control" id="register-email" name="email"
                    autocomplete="email" required>
                </div>
                <div class="mb-3">
                  <label class="form-label" for="register-password">رمز عبور</label>
                  <input type="password" class="form-control" id="register-password" name="password"
                    autocomplete="new-password" minlength="8" required>
                  <div class="form-text">حداقل ۸ کاراکتر شامل حرف و رقم.</div>
                </div>
                <div class="mb-4">
                  <label class="form-label" for="register-confirm">تکرار رمز عبور</label>
                  <input type="password" class="form-control" id="register-confirm" name="confirmPassword"
                    autocomplete="new-password" required>
                </div>
                <div class="d-grid">
                  <button type="submit" class="btn btn-primary" id="register-submit">ثبت‌نام</button>
                </div>
              </form>

              <p class="text-center mt-4 mb-0 text-muted-2">
                قبلاً ثبت‌نام کرده‌اید؟
                <a href="/login?returnUrl=${encodeURIComponent(returnUrl)}" data-link>وارد شوید</a>
              </p>
            </div>
          </div>
        </div>
      </div>
    </div>`;

  const form = container.querySelector('#register-form');
  const alerts = container.querySelector('#register-alerts');
  const submit = container.querySelector('#register-submit');

  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    clearAlerts(alerts);

    const fullName = form.fullName.value.trim();
    const email = form.email.value.trim();
    const password = form.password.value;
    const confirmPassword = form.confirmPassword.value;

    if (fullName.length < 2 || fullName.length > 150) {
      showAlert(alerts, 'نام باید بین ۲ تا ۱۵۰ کاراکتر باشد.');
      return;
    }
    if (!isValidEmail(email)) {
      showAlert(alerts, 'ایمیل معتبر وارد کنید.');
      return;
    }
    if (password.length < 8) {
      showAlert(alerts, 'رمز عبور باید حداقل ۸ کاراکتر باشد.');
      return;
    }
    if (!/\d/.test(password) || !/[A-Za-z]/.test(password)) {
      showAlert(alerts, 'رمز عبور باید شامل حرف و رقم باشد.');
      return;
    }
    if (password !== confirmPassword) {
      showAlert(alerts, 'تکرار رمز عبور مطابقت ندارد.');
      return;
    }

    setButtonLoading(submit, true, 'در حال ثبت‌نام...');
    try {
      await register(fullName, email, password);
      navigate(returnUrl);
    } catch (error) {
      if (error instanceof ApiError && error.status === 409) {
        showAlert(alerts, 'این ایمیل قبلاً ثبت شده است.');
      } else if (error instanceof ApiError && error.status === 429) {
        showAlert(alerts, 'تلاش‌های بیش از حد. لطفاً کمی بعد دوباره امتحان کنید.', 'warning');
      } else if (error && error.errors) {
        const messages = applyProblemToForm(form, error);
        showAlert(alerts, messages.join(' '));
      } else {
        showAlert(alerts, (error && error.message) || 'ثبت‌نام ناموفق بود.');
      }
      setButtonLoading(submit, false);
    }
  });
}
