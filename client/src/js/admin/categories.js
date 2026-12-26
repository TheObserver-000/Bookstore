import { api } from '../core/api.js';
import { escapeHtml, showAlert, clearAlerts, showToast, confirmAction, setButtonLoading } from '../core/ui.js';
import { renderAdminNav } from './nav.js';
import { renderLoading, renderError, renderEmpty } from '../components/states.js';

export default async function adminCategoriesPage({ container }) {
  let editingId = null;

  container.innerHTML = `<div class="container admin-page py-4">
    ${renderAdminNav('categories')}
    <h1 class="h4 mb-3">مدیریت دسته‌بندی‌ها</h1>

    <div class="card admin-card mb-4"><div class="card-body">
      <h2 class="h6 text-muted-2 mb-3" id="category-form-title">افزودن دسته‌بندی</h2>
      <div id="category-alerts"></div>
      <form id="category-form" class="row g-2 align-items-end">
        <div class="col-12 col-md-6">
          <label class="form-label" for="category-name">نام دسته‌بندی</label>
          <input type="text" class="form-control" id="category-name" name="name" maxlength="100" required>
        </div>
        <div class="col-12 col-md-6 d-flex gap-2">
          <button type="submit" class="btn btn-primary" id="category-submit">افزودن</button>
          <button type="button" class="btn btn-outline-secondary d-none" id="category-cancel">انصراف</button>
        </div>
      </form>
    </div></div>

    <div id="categories-content">${renderLoading()}</div>
  </div>`;

  const form = container.querySelector('#category-form');
  const nameInput = container.querySelector('#category-name');
  const alerts = container.querySelector('#category-alerts');
  const submitButton = container.querySelector('#category-submit');
  const cancelButton = container.querySelector('#category-cancel');
  const formTitle = container.querySelector('#category-form-title');
  const content = container.querySelector('#categories-content');

  function resetForm() {
    editingId = null;
    form.reset();
    formTitle.textContent = 'افزودن دسته‌بندی';
    submitButton.textContent = 'افزودن';
    cancelButton.classList.add('d-none');
    clearAlerts(alerts);
  }

  async function load() {
    content.innerHTML = renderLoading();
    try {
      const categories = (await api.get('/admin/categories')) || [];
      if (categories.length === 0) {
        content.innerHTML = renderEmpty('دسته‌بندی‌ای ثبت نشده است.', 'bi-tags');
        return;
      }
      content.innerHTML = `<div class="card"><div class="table-scroll"><table class="table admin-table mb-0">
        <thead><tr><th>نام</th><th>وضعیت</th><th></th></tr></thead>
        <tbody>${categories.map(renderRow).join('')}</tbody>
      </table></div></div>`;
      wireRows();
    } catch (error) {
      content.innerHTML = renderError('بارگذاری دسته‌بندی‌ها ناموفق بود.');
      const retry = content.querySelector('[data-action="retry"]');
      if (retry) {
        retry.addEventListener('click', () => load());
      }
    }
  }

  function renderRow(category) {
    const status = category.isActive
      ? '<span class="badge status-badge status-delivered">فعال</span>'
      : '<span class="badge status-badge status-cancelled">غیرفعال</span>';
    return `<tr>
      <td>${escapeHtml(category.name)}</td>
      <td>${status}</td>
      <td class="text-nowrap">
        <button type="button" class="btn btn-sm btn-outline-primary" data-action="edit"
          data-id="${category.id}" data-name="${escapeHtml(category.name)}">ویرایش</button>
        <button type="button" class="btn btn-sm ${category.isActive ? 'btn-outline-danger' : 'btn-outline-success'}"
          data-action="toggle" data-id="${category.id}" data-active="${category.isActive}">
          ${category.isActive ? 'غیرفعال' : 'فعال'}
        </button>
      </td>
    </tr>`;
  }

  function wireRows() {
    content.querySelectorAll('[data-action="edit"]').forEach((button) => {
      button.addEventListener('click', () => {
        editingId = Number(button.getAttribute('data-id'));
        nameInput.value = button.getAttribute('data-name');
        formTitle.textContent = 'ویرایش دسته‌بندی';
        submitButton.textContent = 'ذخیره';
        cancelButton.classList.remove('d-none');
        clearAlerts(alerts);
        nameInput.focus();
      });
    });

    content.querySelectorAll('[data-action="toggle"]').forEach((button) => {
      button.addEventListener('click', async () => {
        const id = Number(button.getAttribute('data-id'));
        const isActive = button.getAttribute('data-active') === 'true';
        const target = !isActive;
        const confirmed = await confirmAction(
          target ? 'این دسته‌بندی فعال شود؟' : 'این دسته‌بندی غیرفعال شود؟',
          { title: 'تغییر وضعیت', confirmLabel: 'تأیید', danger: !target },
        );
        if (!confirmed) {
          return;
        }
        try {
          await api.patch(`/admin/categories/${id}/activation`, { isActive: target });
          showToast('وضعیت به‌روزرسانی شد.', 'success');
          await load();
        } catch (error) {
          showToast('تغییر وضعیت ناموفق بود.', 'danger');
        }
      });
    });
  }

  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    clearAlerts(alerts);
    const name = nameInput.value.trim();
    if (!name) {
      showAlert(alerts, 'نام دسته‌بندی را وارد کنید.');
      return;
    }

    setButtonLoading(submitButton, true, 'در حال ذخیره...');
    try {
      if (editingId) {
        await api.put(`/admin/categories/${editingId}`, { name });
        showToast('دسته‌بندی ویرایش شد.', 'success');
      } else {
        await api.post('/admin/categories', { name });
        showToast('دسته‌بندی افزوده شد.', 'success');
      }
      resetForm();
      await load();
    } catch (error) {
      setButtonLoading(submitButton, false);
      if (error && error.status === 409) {
        showAlert(alerts, 'دسته‌بندی با این نام از قبل وجود دارد.');
      } else if (error && error.errors) {
        showAlert(alerts, 'نام دسته‌بندی معتبر نیست.');
      } else {
        showAlert(alerts, (error && error.message) || 'ذخیره‌ی دسته‌بندی ناموفق بود.');
      }
    }
  });

  cancelButton.addEventListener('click', resetForm);

  await load();
}
