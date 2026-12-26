import { api, ApiError } from '../core/api.js';
import { escapeHtml, showAlert, clearAlerts, applyProblemToForm, setButtonLoading, showToast, confirmAction } from '../core/ui.js';
import { renderAdminNav } from './nav.js';
import { renderLoading, renderError } from '../components/states.js';

export default async function adminBookEditPage({ container, params, navigate }) {
  const isNew = !params.id;
  const bookId = isNew ? null : Number(params.id);

  container.innerHTML = `<div class="container admin-page py-4">
    ${renderAdminNav('books')}
    <div id="book-edit-content">${renderLoading()}</div>
  </div>`;

  const content = container.querySelector('#book-edit-content');

  let book = null;
  let categories = [];

  try {
    categories = (await api.get('/admin/categories')) || [];
    if (!isNew) {
      book = await api.get(`/admin/books/${bookId}`);
    }
  } catch (error) {
    content.innerHTML = renderError(
      error instanceof ApiError && error.status === 404 ? 'این کتاب یافت نشد.' : 'بارگذاری اطلاعات ناموفق بود.',
      'bi-journal',
    );
    const retry = content.querySelector('[data-action="retry"]');
    if (retry) {
      retry.addEventListener('click', () => navigate('/admin/books'));
    }
    return;
  }

  const selectableCategories = categories.filter(
    (category) => category.isActive || (book && book.category && book.category.id === category.id),
  );

  const categoryOptions = selectableCategories
    .map(
      (category) =>
        `<option value="${category.id}" ${
          book && book.category && book.category.id === category.id ? 'selected' : ''
        }>${escapeHtml(category.name)}${category.isActive ? '' : ' (غیرفعال)'}</option>`,
    )
    .join('');

  content.innerHTML = `
    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
      <h1 class="h4 mb-0">${isNew ? 'کتاب جدید' : `ویرایش کتاب: ${escapeHtml(book.title)}`}</h1>
      <a href="/admin/books" data-link class="btn btn-outline-secondary btn-sm">
        <i class="bi bi-arrow-right ms-1" aria-hidden="true"></i>بازگشت
      </a>
    </div>

    <div id="book-edit-alerts"></div>

    <div class="row g-4">
      <div class="col-12 col-lg-8">
        <div class="card admin-card mb-4"><div class="card-body">
          <h2 class="h6 text-muted-2 mb-3">اطلاعات کتاب</h2>
          <form id="book-meta-form" novalidate>
            <div class="mb-3">
              <label class="form-label" for="book-title">عنوان</label>
              <input type="text" class="form-control" id="book-title" name="title" maxlength="200"
                value="${book ? escapeHtml(book.title) : ''}" required>
            </div>
            <div class="mb-3">
              <label class="form-label" for="book-author">نویسنده</label>
              <input type="text" class="form-control" id="book-author" name="author" maxlength="150"
                value="${book ? escapeHtml(book.author) : ''}" required>
            </div>
            <div class="mb-3">
              <label class="form-label" for="book-description">توضیحات</label>
              <textarea class="form-control" id="book-description" name="description" rows="5" maxlength="4000"
                required>${book ? escapeHtml(book.description) : ''}</textarea>
            </div>
            <div class="row g-3">
              <div class="col-12 col-md-6">
                <label class="form-label" for="book-price">قیمت (تومان)</label>
                <input type="number" class="form-control" id="book-price" name="price" min="1" step="1"
                  value="${book ? book.price : ''}" required>
              </div>
              <div class="col-12 col-md-6">
                <label class="form-label" for="book-category">دسته‌بندی</label>
                <select class="form-select" id="book-category" name="categoryId" required>
                  <option value="">انتخاب کنید</option>
                  ${categoryOptions}
                </select>
              </div>
              ${
                isNew
                  ? `<div class="col-12 col-md-6">
                       <label class="form-label" for="book-stock">موجودی اولیه</label>
                       <input type="number" class="form-control" id="book-stock" name="stockQuantity" min="0" step="1" value="0" required>
                     </div>`
                  : ''
              }
            </div>
            <div class="mt-4">
              <button type="submit" class="btn btn-primary" id="book-meta-submit">
                ${isNew ? 'ایجاد کتاب' : 'ذخیره تغییرات'}
              </button>
            </div>
          </form>
        </div></div>
      </div>

      <div class="col-12 col-lg-4">
        ${
          isNew
            ? '<div class="alert alert-info">پس از ایجاد کتاب می‌توانید جلد، موجودی و وضعیت را مدیریت کنید.</div>'
            : renderSidePanels(book)
        }
      </div>
    </div>`;

  wireMetaForm();

  if (!isNew) {
    wireInventory(book);
    wireActivation(book);
    wireCover(book);
  }

  function wireMetaForm() {
    const form = content.querySelector('#book-meta-form');
    const alerts = content.querySelector('#book-edit-alerts');
    const submit = content.querySelector('#book-meta-submit');

    form.addEventListener('submit', async (event) => {
      event.preventDefault();
      clearAlerts(alerts);

      const payload = {
        title: form.title.value.trim(),
        author: form.author.value.trim(),
        description: form.description.value.trim(),
        price: Number(form.price.value),
        categoryId: Number(form.categoryId.value),
      };

      if (!payload.title || !payload.author || !payload.description) {
        showAlert(alerts, 'عنوان، نویسنده و توضیحات الزامی هستند.');
        return;
      }
      if (!(payload.price > 0)) {
        showAlert(alerts, 'قیمت باید بزرگ‌تر از صفر باشد.');
        return;
      }
      if (!payload.categoryId) {
        showAlert(alerts, 'دسته‌بندی را انتخاب کنید.');
        return;
      }

      setButtonLoading(submit, true, 'در حال ذخیره...');
      try {
        if (isNew) {
          const stockQuantity = Math.max(0, Number(form.stockQuantity.value) || 0);
          const created = await api.post('/admin/books', { ...payload, stockQuantity });
          showToast('کتاب ایجاد شد.', 'success');
          navigate(`/admin/books/${created.id}/edit`);
        } else {
          await api.put(`/admin/books/${bookId}`, payload);
          showToast('تغییرات ذخیره شد.', 'success');
          setButtonLoading(submit, false);
        }
      } catch (error) {
        if (error && error.errors) {
          const messages = applyProblemToForm(form, error);
          showAlert(alerts, messages.join(' '));
        } else {
          showAlert(alerts, (error && error.message) || 'ذخیره تغییرات ناموفق بود.');
        }
        setButtonLoading(submit, false);
      }
    });
  }

  function renderSidePanels(currentBook) {
    return `
      <div class="card admin-card mb-4"><div class="card-body">
        <h2 class="h6 text-muted-2 mb-3">موجودی</h2>
        <form id="book-inventory-form" class="d-flex gap-2 align-items-end">
          <div class="flex-grow-1">
            <label class="form-label" for="book-inventory">موجودی</label>
            <input type="number" class="form-control" id="book-inventory" name="stockQuantity" min="0" step="1"
              value="${currentBook.stockQuantity}">
          </div>
          <button type="submit" class="btn btn-outline-primary">ذخیره</button>
        </form>
      </div></div>

      <div class="card admin-card mb-4"><div class="card-body">
        <h2 class="h6 text-muted-2 mb-3">وضعیت نمایش</h2>
        <p class="mb-2">
          وضعیت فعلی:
          ${
            currentBook.isActive
              ? '<span class="badge status-badge status-delivered">فعال</span>'
              : '<span class="badge status-badge status-cancelled">غیرفعال</span>'
          }
        </p>
        <button type="button" class="btn ${currentBook.isActive ? 'btn-outline-danger' : 'btn-outline-success'}"
          id="book-activation-btn" data-active="${currentBook.isActive}">
          ${currentBook.isActive ? 'غیرفعال‌سازی' : 'فعال‌سازی'}
        </button>
      </div></div>

      <div class="card admin-card"><div class="card-body">
        <h2 class="h6 text-muted-2 mb-3">جلد کتاب</h2>
        <div class="mb-3 text-center">
          ${
            currentBook.coverUrl
              ? `<img src="${escapeHtml(currentBook.coverUrl)}" alt="جلد" class="book-cover-large" style="max-width:180px">`
              : '<div class="book-cover-placeholder rounded mx-auto" style="max-width:180px"><i class="bi bi-image" aria-hidden="true"></i></div>'
          }
        </div>
        <form id="book-cover-form">
          <input type="file" class="form-control mb-2" id="book-cover-file" name="file" accept="image/jpeg,image/png,image/webp">
          <div class="d-flex gap-2">
            <button type="submit" class="btn btn-primary btn-sm" id="book-cover-submit">${
              currentBook.coverUrl ? 'جایگزینی' : 'بارگذاری'
            }</button>
            ${
              currentBook.coverUrl
                ? '<button type="button" class="btn btn-outline-danger btn-sm" id="book-cover-remove">حذف جلد</button>'
                : ''
            }
          </div>
          <div class="form-text">فرمت JPEG/PNG/WebP و حداکثر ۲ مگابایت.</div>
        </form>
      </div></div>`;
  }

  function wireInventory(currentBook) {
    const form = content.querySelector('#book-inventory-form');
    const input = content.querySelector('#book-inventory');
    const alerts = content.querySelector('#book-edit-alerts');

    form.addEventListener('submit', async (event) => {
      event.preventDefault();
      clearAlerts(alerts);
      const stockQuantity = Number(input.value);
      if (!Number.isInteger(stockQuantity) || stockQuantity < 0) {
        showAlert(alerts, 'موجودی باید عددی نامنفی باشد.');
        return;
      }
      try {
        await api.patch(`/admin/books/${currentBook.id}/inventory`, { stockQuantity });
        showToast('موجودی به‌روزرسانی شد.', 'success');
      } catch (error) {
        showAlert(alerts, (error && error.message) || 'به‌روزرسانی موجودی ناموفق بود.');
      }
    });
  }

  function wireActivation(currentBook) {
    const button = content.querySelector('#book-activation-btn');
    const alerts = content.querySelector('#book-edit-alerts');

    button.addEventListener('click', async () => {
      clearAlerts(alerts);
      const isActive = button.getAttribute('data-active') === 'true';
      const target = !isActive;
      const confirmed = await confirmAction(
        target ? 'این کتاب برای مشتریان فعال شود؟' : 'این کتاب برای مشتریان غیرفعال شود؟',
        { title: 'تغییر وضعیت', confirmLabel: 'تأیید', danger: !target },
      );
      if (!confirmed) {
        return;
      }
      try {
        await api.patch(`/admin/books/${currentBook.id}/activation`, { isActive: target });
        showToast('وضعیت به‌روزرسانی شد.', 'success');
        navigate(`/admin/books/${currentBook.id}/edit`);
      } catch (error) {
        showAlert(alerts, 'تغییر وضعیت ناموفق بود.');
      }
    });
  }

  function wireCover(currentBook) {
    const form = content.querySelector('#book-cover-form');
    const fileInput = content.querySelector('#book-cover-file');
    const submit = content.querySelector('#book-cover-submit');
    const removeButton = content.querySelector('#book-cover-remove');
    const alerts = content.querySelector('#book-edit-alerts');

    form.addEventListener('submit', async (event) => {
      event.preventDefault();
      clearAlerts(alerts);
      const file = fileInput.files && fileInput.files[0];
      if (!file) {
        showAlert(alerts, 'یک فایل تصویر انتخاب کنید.');
        return;
      }
      const formData = new FormData();
      formData.append('file', file);
      setButtonLoading(submit, true, 'در حال بارگذاری...');
      try {
        await api.post(`/admin/books/${currentBook.id}/cover`, formData, { isForm: true });
        showToast('جلد بارگذاری شد.', 'success');
        navigate(`/admin/books/${currentBook.id}/edit`);
      } catch (error) {
        showAlert(alerts, (error && error.message) || 'بارگذاری جلد ناموفق بود.');
        setButtonLoading(submit, false);
      }
    });

    if (removeButton) {
      removeButton.addEventListener('click', async () => {
        const confirmed = await confirmAction('جلد این کتاب حذف شود؟', {
          title: 'حذف جلد',
          confirmLabel: 'حذف',
          danger: true,
        });
        if (!confirmed) {
          return;
        }
        try {
          await api.delete(`/admin/books/${currentBook.id}/cover`);
          showToast('جلد حذف شد.', 'success');
          navigate(`/admin/books/${currentBook.id}/edit`);
        } catch (error) {
          showAlert(alerts, 'حذف جلد ناموفق بود.');
        }
      });
    }
  }
}
