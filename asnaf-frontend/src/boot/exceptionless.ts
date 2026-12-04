import type { App } from 'vue';
import { Exceptionless } from '@exceptionless/browser';

const DEFAULT_API_KEY = 'oPeBhIG9Ce3j78AAhZziBUrWkDNBxrXMq6uFhSsf';
const DEFAULT_SERVER_URL = 'https://log.ailand.ai';

let initialized = false;

export async function initExceptionless(): Promise<void> {
  if (initialized || typeof window === 'undefined') return;
  initialized = true;

  const apiKey =
    (import.meta.env.VITE_EXCEPTIONLESS_API_KEY ||
      import.meta.env.QCLI_EXCEPTIONLESS_API_KEY ||
      DEFAULT_API_KEY).trim();
  const serverUrl =
    (import.meta.env.VITE_EXCEPTIONLESS_SERVER_URL ||
      import.meta.env.QCLI_EXCEPTIONLESS_SERVER_URL ||
      DEFAULT_SERVER_URL).trim();

  await Exceptionless.startup((c) => {
    c.apiKey = apiKey;
    if (serverUrl) {
      c.serverUrl = serverUrl;
    }
    c.defaultTags.push('asnaf-frontend');
  });
}

export default async ({ app }: { app: App }): Promise<void> => {
  try {
    await initExceptionless();
  } catch (err) {
    console.warn('Exceptionless startup failed:', err);
  }

  const prevHandler = app.config.errorHandler;
  app.config.errorHandler = (err, instance, info) => {
    try {
      const errorObj = err instanceof Error ? err : new Error(String(err));
      void Exceptionless.createException(errorObj)
        .setProperty('vueInfo', info)
        .setProperty('route', typeof window !== 'undefined' ? window.location.pathname : '')
        .submit();
    } catch {
      // ignore logging failure
    }

    if (prevHandler) {
      prevHandler(err, instance, info);
    } else {
      console.error(err);
    }
  };
};
