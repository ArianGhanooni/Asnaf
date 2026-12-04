import type { App } from 'vue';
import axios, { type AxiosInstance } from 'axios';
import { Exceptionless } from '@exceptionless/browser';

declare module 'vue' {
  interface ComponentCustomProperties {
    $axios: AxiosInstance;
    $api: AxiosInstance;
  }
}

export const baseURL = (import.meta.env.VITE_API_BASE_URL || import.meta.env.QCLI_API_BASE_URL || '').trim();

export const api = axios.create({
  baseURL,
  headers: {
    'Content-Type': 'application/json',
  },
});

// Interceptor to inject Token & TenantId
api.interceptors.request.use(
  (config) => {
    const rawSession = localStorage.getItem('asnaf-session');
    if (rawSession) {
      try {
        const session = JSON.parse(rawSession);
        if (session.token) {
          config.headers.Authorization = `Bearer ${session.token}`;
        }
      } catch {
        // ignore parse error
      }
    }

    return config;
  },
  (error) => Promise.reject(error),
);

// Response interceptor to handle session expiration or deactivation
api.interceptors.response.use(
  (response) => response,
  (error) => {
    const isCanceled = axios.isCancel(error) || error?.code === 'ERR_CANCELED' || error?.name === 'CanceledError';
    const status = error?.response?.status;
    if (!isCanceled && status !== 401) {
      try {
        const errObj = error instanceof Error ? error : new Error(String(error?.message || 'API Request Error'));
        void Exceptionless.createException(errObj)
          .addTags('api-error')
          .setProperty('status', status ?? 'network-error')
          .setProperty('url', error?.config?.url || '')
          .setProperty('method', error?.config?.method || '')
          .setProperty('responseData', error?.response?.data ?? null)
          .submit();
      } catch {
        // ignore logging failure
      }
    }

    if (status === 401) {
      const rawSession = localStorage.getItem('asnaf-session');
      if (rawSession) {
        console.warn('نشست کاربری نامعتبر است یا حساب غیرفعال شده است (401 Unauthorized)');
        try {
          localStorage.removeItem('asnaf-session');
          localStorage.removeItem('asnaf-last-activity');
          sessionStorage.setItem('logout_reason', 'حساب کاربری شما غیرفعال شده است یا نشست امنیتی منقضی گردید.');
        } catch {
          // ignore
        }
        if (typeof window !== 'undefined' && window.location.pathname !== '/') {
          window.location.href = '/';
        }
      }
    }
    return Promise.reject(error);
  },
);

export default ({ app }: { app: App }) => {
  app.config.globalProperties.$axios = axios;
  app.config.globalProperties.$api = api;
};
