export function escapeHtml(value) {
  if (value === null || value === undefined) {
    return '';
  }
  return String(value)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

export function safeReturnUrl(value) {
  if (value && value.startsWith('/') && !value.startsWith('//')) {
    return value;
  }
  return '/';
}

export function isValidEmail(value) {
  return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test((value || '').trim());
}

export function showAlert(container, message, type = 'danger') {
  if (!container) {
    return null;
  }
  const icon = {
    success: 'bi-check-circle',
    danger: 'bi-exclamation-octagon',
    warning: 'bi-exclamation-triangle',
    info: 'bi-info-circle',
  }[type] || 'bi-info-circle';

  const wrapper = document.createElement('div');
  wrapper.className = `alert alert-${type} d-flex align-items-start gap-2`;
  wrapper.setAttribute('role', 'alert');
  wrapper.innerHTML = `<i class="bi ${icon}" aria-hidden="true"></i><div>${escapeHtml(message)}</div>`;
  container.prepend(wrapper);
  return wrapper;
}

export function clearAlerts(container) {
  if (!container) {
    return;
  }
  container.querySelectorAll('.alert[role="alert"]').forEach((node) => node.remove());
}

export function showToast(message, type = 'success') {
  const bootstrap = window.bootstrap;
  const host = document.getElementById('toast-container');
  if (!host || !bootstrap) {
    showAlert(document.getElementById('app-main'), message, type);
    return;
  }

  const bg = {
    success: 'text-bg-success',
    danger: 'text-bg-danger',
    warning: 'text-bg-warning',
    info: 'text-bg-secondary',
  }[type] || 'text-bg-secondary';

  const el = document.createElement('div');
  el.className = `toast align-items-center ${bg} border-0`;
  el.setAttribute('role', 'alert');
  el.setAttribute('aria-live', 'assertive');
  el.setAttribute('aria-atomic', 'true');
  el.innerHTML = `
    <div class="d-flex">
      <div class="toast-body">${escapeHtml(message)}</div>
      <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="بستن"></button>
    </div>`;
  host.appendChild(el);
  const toast = new bootstrap.Toast(el, { delay: 4000 });
  el.addEventListener('hidden.bs.toast', () => el.remove());
  toast.show();
}

export function confirmAction(message, options = {}) {
  const { title = 'تأیید عملیات', confirmLabel = 'تأیید', cancelLabel = 'انصراف', danger = false } = options;
  const bootstrap = window.bootstrap;

  if (!bootstrap) {
    return Promise.resolve(window.confirm(message));
  }

  return new Promise((resolve) => {
    const el = document.createElement('div');
    el.className = 'modal fade';
    el.tabIndex = -1;
    el.setAttribute('aria-hidden', 'true');
    el.innerHTML = `
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content">
          <div class="modal-header">
            <h5 class="modal-title">${escapeHtml(title)}</h5>
            <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="بستن"></button>
          </div>
          <div class="modal-body"><p class="mb-0">${escapeHtml(message)}</p></div>
          <div class="modal-footer">
            <button type="button" class="btn btn-outline-secondary" data-role="cancel" data-bs-dismiss="modal">${escapeHtml(cancelLabel)}</button>
            <button type="button" class="btn ${danger ? 'btn-danger' : 'btn-primary'}" data-role="confirm">${escapeHtml(confirmLabel)}</button>
          </div>
        </div>
      </div>`;

    document.body.appendChild(el);
    const modal = new bootstrap.Modal(el, { backdrop: 'static' });
    let confirmed = false;

    el.querySelector('[data-role="confirm"]').addEventListener('click', () => {
      confirmed = true;
      modal.hide();
    });
    el.addEventListener('hidden.bs.modal', () => {
      modal.dispose();
      el.remove();
      resolve(confirmed);
    });
    modal.show();
  });
}

export function applyProblemToForm(form, error) {
  if (!form || !error) {
    return [];
  }
  form.querySelectorAll('.is-invalid').forEach((node) => node.classList.remove('is-invalid'));
  form.querySelectorAll('[data-field-error]').forEach((node) => node.remove());

  const messages = [];
  const errors = error.errors || null;

  if (errors) {
    for (const [field, fieldMessages] of Object.entries(errors)) {
      const list = Array.isArray(fieldMessages) ? fieldMessages : [fieldMessages];
      const key = field.charAt(0).toLowerCase() + field.slice(1);
      const input = form.querySelector(`[name="${field}"]`) || form.querySelector(`[name="${key}"]`);
      if (input) {
        input.classList.add('is-invalid');
        const feedback = document.createElement('div');
        feedback.className = 'invalid-feedback';
        feedback.dataset.fieldError = 'true';
        feedback.textContent = list.join(' ');
        input.insertAdjacentElement('afterend', feedback);
      }
      messages.push(...list);
    }
  }

  if (messages.length === 0) {
    messages.push(error.message || 'خطایی رخ داد.');
  }

  return messages;
}

export function setButtonLoading(button, loading, label) {
  if (!button) {
    return;
  }
  if (loading) {
    button.dataset.originalLabel = button.innerHTML;
    button.disabled = true;
    button.innerHTML = `<span class="spinner-border spinner-border-sm ms-2" role="status" aria-hidden="true"></span>${label || 'در حال ارسال...'}`;
  } else {
    button.disabled = false;
    if (button.dataset.originalLabel) {
      button.innerHTML = button.dataset.originalLabel;
    }
  }
}
