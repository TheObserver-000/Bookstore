import { api, refreshCsrfToken, clearCsrfToken } from './api.js';

let currentUser = null;
const listeners = new Set();

export function getCurrentUser() {
  return currentUser;
}

export function isAuthenticated() {
  return currentUser !== null;
}

export function isAdmin() {
  return !!currentUser && Array.isArray(currentUser.roles) && currentUser.roles.includes('Admin');
}

export function onAuthChange(listener) {
  listeners.add(listener);
  return () => listeners.delete(listener);
}

function notify() {
  for (const listener of listeners) {
    try {
      listener(currentUser);
    } catch (error) {
      console.error(error);
    }
  }
}

function setUser(user) {
  currentUser = user || null;
  notify();
}

export async function loadCurrentUser() {
  try {
    currentUser = await api.get('/auth/me', { skipAuthRedirect: true });
  } catch {
    currentUser = null;
  }
  notify();
  return currentUser;
}

export function clearUser() {
  currentUser = null;
  clearCsrfToken();
  notify();
}

export async function login(email, password, rememberMe) {
  const user = await api.post(
    '/auth/login',
    { email, password, rememberMe: !!rememberMe },
    { skipAuthRedirect: true },
  );
  setUser(user);
  await refreshCsrfToken();
  return user;
}

export async function register(fullName, email, password) {
  const user = await api.post(
    '/auth/register',
    { fullName, email, password },
    { skipAuthRedirect: true },
  );
  setUser(user);
  await refreshCsrfToken();
  return user;
}

export async function logout() {
  try {
    await api.post('/auth/logout', undefined, { skipAuthRedirect: true });
  } finally {
    currentUser = null;
    clearCsrfToken();
    notify();
    try {
      await refreshCsrfToken();
    } catch {
      /* best effort */
    }
  }
}
