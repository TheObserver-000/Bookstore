const BASE_URL = '/api/v1';

export class ApiError extends Error {
  constructor(status, problem, fallbackMessage) {
    const message =
      (problem && (problem.detail || problem.title)) ||
      fallbackMessage ||
      `خطا در ارتباط با سرور (${status})`;
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.problem = problem || null;
    this.errors = problem && problem.errors ? problem.errors : null;
  }

  get isValidation() {
    return this.status === 400 && !!this.errors;
  }
}

let csrfToken = null;
let csrfPromise = null;
let unauthorizedHandler = null;

export function setUnauthorizedHandler(handler) {
  unauthorizedHandler = handler;
}

export function clearCsrfToken() {
  csrfToken = null;
}

export async function fetchCsrfToken(force = false) {
  if (!force && csrfToken) {
    return csrfToken;
  }
  if (!force && csrfPromise) {
    return csrfPromise;
  }

  csrfPromise = (async () => {
    try {
      const response = await fetch(`${BASE_URL}/auth/csrf`, { credentials: 'include' });
      if (!response.ok) {
        csrfToken = null;
        throw new ApiError(response.status, null, 'دریافت توکن امنیتی ناموفق بود.');
      }
      const data = await response.json();
      csrfToken = data.token;
      return csrfToken;
    } finally {
      csrfPromise = null;
    }
  })();

  return csrfPromise;
}

export function refreshCsrfToken() {
  return fetchCsrfToken(true);
}

function isCsrfProblem(problem) {
  if (!problem || typeof problem !== 'object') {
    return false;
  }
  const title = (problem.title || '').toLowerCase();
  const detail = (problem.detail || '').toLowerCase();
  return title.includes('csrf') || detail.includes('antiforgery');
}

async function parseResponse(response) {
  if (response.status === 204) {
    return null;
  }
  const contentType = response.headers.get('content-type') || '';
  if (contentType.includes('json')) {
    try {
      return await response.json();
    } catch {
      return null;
    }
  }
  try {
    return await response.text();
  } catch {
    return null;
  }
}

export async function apiFetch(path, options = {}) {
  const {
    method = 'GET',
    body,
    headers = {},
    skipAuthRedirect = false,
    isForm = false,
    retryCsrf = true,
  } = options;

  const upperMethod = method.toUpperCase();
  const isUnsafe = !['GET', 'HEAD', 'OPTIONS', 'TRACE'].includes(upperMethod);

  const requestHeaders = { ...headers };
  let payload;
  const isFormData = typeof FormData !== 'undefined' && body instanceof FormData;

  if (body !== undefined && body !== null) {
    if (isFormData || isForm) {
      payload = body;
    } else {
      requestHeaders['Content-Type'] = 'application/json';
      payload = JSON.stringify(body);
    }
  }

  if (isUnsafe) {
    const token = await fetchCsrfToken();
    requestHeaders['X-CSRF-TOKEN'] = token;
  }

  const response = await fetch(`${BASE_URL}${path}`, {
    method: upperMethod,
    credentials: 'include',
    headers: requestHeaders,
    body: isUnsafe ? payload : undefined,
  });

  const data = await parseResponse(response);

  if (response.ok) {
    return data;
  }

  if (response.status === 400 && retryCsrf && isCsrfProblem(data)) {
    await refreshCsrfToken();
    return apiFetch(path, { ...options, retryCsrf: false });
  }

  if (response.status === 401 && !skipAuthRedirect && unauthorizedHandler) {
    unauthorizedHandler();
  }

  throw new ApiError(response.status, typeof data === 'object' ? data : null);
}

export const api = {
  get: (path, options) => apiFetch(path, { ...options, method: 'GET' }),
  post: (path, body, options) => apiFetch(path, { ...options, method: 'POST', body }),
  put: (path, body, options) => apiFetch(path, { ...options, method: 'PUT', body }),
  patch: (path, body, options) => apiFetch(path, { ...options, method: 'PATCH', body }),
  delete: (path, options) => apiFetch(path, { ...options, method: 'DELETE' }),
};
