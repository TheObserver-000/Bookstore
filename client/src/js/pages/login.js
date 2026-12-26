import { login } from '../core/auth.js';
import { ApiError } from '../core/api.js';
import {
  showAlert,
  clearAlerts,
  applyProblemToForm,
  setButtonLoading,
  safeReturnUrl,
  isValidEmail,
} from '../core/ui.js';

export default async function loginPage({ container, query, navigate }) {
  const returnUrl = safeReturnUrl(query.returnUrl);

  container.innerHTML = `
    <div class="container py-5">
      <div class="row justify-content-center">
        <div class="col-12 col-md-8 col-lg-5">
          <div class="card">
            <div class="card-body p-4">
              <h1 class="h4 mb-1">ورود به حساب کاربری</h1>
              <p class="text-muted-2 mb-4">برای ادامه، وارد حساب خود شوید.</p>

              <div id="login-alerts"></div>

              <form id="login-form" novalidate>
                <div class="mb-3">
                  <label class="form-label" for="login-email">ایمیل</label>
                  <input type="email" class="form-control" id="login-email" name="email"
                    autocomplete="email" required>
                </div>
                <div class="mb-3">
                  <label class="form-label" for="login-password">رمز عبور</label>
                  <input type="password" class="form-control" id="login-password" name="password"
                    autocomplete="current-password" required>
                </div>
                <div class="form-check mb-4">
                  <input class="form-check-input" type="checkbox" id="login-remember" name="rememberMe">
                  <label class="form-check-label" for="login-remember">مرا به خاطر بسپار</label>
                </div>
                <div class="d-grid">
                  <button type="submit" class="btn btn-primary" id="login-submit">ورود</button>
                </div>
              </form>

              <p class="text-center mt-4 mb-0 text-muted-2">
                حساب کاربری ندارید؟
                <a href="/register?returnUrl=${encodeURIComponent(returnUrl)}" data-link>ثبت‌نام کنید</a>
              </p>
            </div>
          </div>
        </div>
      </div>
    </div>`;

  const form = container.querySelector('#login-form');
  const alerts = container.querySelector('#login-alerts');
  const submit = container.querySelector('#login-submit');

  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    clearAlerts(alerts);

    const email = form.email.value.trim();
    const password = form.password.value;
    const rememberMe = form.rememberMe.checked;

    if (!email || !isValidEmail(email)) {
      showAlert(alerts, 'ایمیل معتبر وارد کنید.');
      return;
    }
    if (!password) {
      showAlert(alerts, 'رمز عبور را وارد کنید.');
      return;
    }

    setButtonLoading(submit, true, 'در حال ورود...');
    try {
      const user = await login(email, password, rememberMe);
      if (user.roles && user.roles.includes('Admin') && returnUrl === '/') {
        navigate('/admin');
      } else {
        navigate(returnUrl);
      }
    } catch (error) {
      if (error instanceof ApiError && error.status === 401) {
        showAlert(alerts, 'ایمیل یا رمز عبور نادرست است.');
      } else if (error instanceof ApiError && error.status === 429) {
        showAlert(alerts, 'تلاش‌های بیش از حد. لطفاً کمی بعد دوباره امتحان کنید.', 'warning');
      } else if (error && error.errors) {
        const messages = applyProblemToForm(form, error);
        showAlert(alerts, messages.join(' '));
      } else {
        showAlert(alerts, (error && error.message) || 'ورود ناموفق بود.');
      }
      setButtonLoading(submit, false);
    }
  });
}
