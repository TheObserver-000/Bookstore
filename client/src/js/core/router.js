import { isAuthenticated, isAdmin } from './auth.js';

const routes = [];
const changeListeners = new Set();
let container = null;
let notFoundHandler = null;
let currentCleanup = null;
let started = false;

function compile(pattern) {
  if (pattern === '/' || pattern === '') {
    return { rx: /^\/$/, keys: [] };
  }
  const keys = [];
  const segments = pattern
    .replace(/^\/+|\/+$/g, '')
    .split('/')
    .map((segment) => {
      if (segment.startsWith(':')) {
        keys.push(segment.slice(1));
        return '([^/]+)';
      }
      return segment.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
    });
  return { rx: new RegExp(`^/${segments.join('/')}/?$`), keys };
}

function currentPath() {
  return `${window.location.pathname}${window.location.search}`;
}

function resolveGuard(options) {
  if (options.guard === 'auth' && !isAuthenticated()) {
    return `/login?returnUrl=${encodeURIComponent(currentPath())}`;
  }
  if (options.guard === 'admin') {
    if (!isAuthenticated()) {
      return `/login?returnUrl=${encodeURIComponent(currentPath())}`;
    }
    if (!isAdmin()) {
      return '/forbidden';
    }
  }
  return null;
}

export function register(pattern, handler, options = {}) {
  routes.push({ pattern, compiled: compile(pattern), handler, options });
}

export function onChange(listener) {
  changeListeners.add(listener);
  return () => changeListeners.delete(listener);
}

function notifyChange(info) {
  for (const listener of changeListeners) {
    try {
      listener(info);
    } catch (error) {
      console.error(error);
    }
  }
}

export function navigate(path, { replace = false } = {}) {
  if (path === currentPath()) {
    render();
    return;
  }
  if (replace) {
    window.history.replaceState(null, '', path);
  } else {
    window.history.pushState(null, '', path);
  }
  render();
}

function interceptLinks(event) {
  if (event.defaultPrevented || event.button !== 0) {
    return;
  }
  if (event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) {
    return;
  }
  const anchor = event.target.closest('a[data-link]');
  if (!anchor) {
    return;
  }
  const href = anchor.getAttribute('href');
  if (!href || href.startsWith('http') || href.startsWith('#') || anchor.target === '_blank') {
    return;
  }
  event.preventDefault();
  navigate(href);
}

async function render() {
  if (!container) {
    return;
  }
  if (currentCleanup) {
    try {
      currentCleanup();
    } catch (error) {
      console.error(error);
    }
    currentCleanup = null;
  }

  const { pathname, search } = window.location;
  const query = Object.fromEntries(new URLSearchParams(search));

  for (const route of routes) {
    const match = route.compiled.rx.exec(pathname);
    if (!match) {
      continue;
    }

    const redirect = resolveGuard(route.options);
    if (redirect) {
      window.history.replaceState(null, '', redirect);
      return render();
    }

    const params = {};
    route.compiled.keys.forEach((key, index) => {
      params[key] = decodeURIComponent(match[index + 1]);
    });

    container.innerHTML = '';
    const ctx = {
      params,
      query,
      path: pathname,
      navigate,
      container,
      title: route.options.title || '',
    };

    notifyChange({ path: pathname, options: route.options, params });

    try {
      const cleanup = await route.handler(ctx);
      if (typeof cleanup === 'function') {
        currentCleanup = cleanup;
      }
    } catch (error) {
      console.error(error);
      container.innerHTML =
        '<div class="state-block"><i class="bi bi-exclamation-triangle state-icon"></i>' +
        '<p class="mb-0">خطایی در نمایش این صفحه رخ داد.</p></div>';
    }

    window.scrollTo({ top: 0, behavior: 'auto' });
    return;
  }

  if (notFoundHandler) {
    notifyChange({ path: pathname, options: { title: '' }, params: {} });
    container.innerHTML = '';
    notFoundHandler({ container, query, navigate });
  }
}

export function start(root, options = {}) {
  container = root;
  notFoundHandler = options.notFound || null;
  if (started) {
    return;
  }
  started = true;
  window.addEventListener('popstate', render);
  document.addEventListener('click', interceptLinks);
  render();
}
