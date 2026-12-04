import type { Router } from 'vue-router';
import { Dialog, Notify } from 'quasar';

const CURRENT_VERSION = (import.meta.env.VITE_APP_VERSION || '').trim();
const CHECK_THROTTLE_MS = 15_000;
const POLL_INTERVAL_MS = 30_000;
const RELOAD_GUARD_KEY = 'asnaf_last_chunk_reload_at';

let lastCheckAt = 0;
let reloading = false;
let updatePromptShown = false;

function isNativeApp(): boolean {
  if (typeof window === 'undefined') return false;
  return window.location.protocol === 'capacitor:' || window.location.protocol === 'file:';
}

async function forceFreshReload(): Promise<void> {
  if (reloading || typeof window === 'undefined' || isNativeApp()) return;
  reloading = true;

  try {
    if ('caches' in window) {
      const keys = await caches.keys();
      await Promise.all(keys.map((key) => caches.delete(key)));
    }
    await fetch(window.location.href, {
      cache: 'reload',
      headers: { Pragma: 'no-cache', 'Cache-Control': 'no-cache' },
    });
  } catch {
    // ignore network/cache error before reload
  }

  window.location.reload();
}

function showMandatoryUpdatePrompt(): void {
  if (updatePromptShown || reloading) return;
  updatePromptShown = true;

  Notify.create({
    type: 'info',
    position: 'top',
    timeout: 0,
    message: 'نسخه جدید سامانه وب منتشر شده است.',
    caption: 'برای ادامه استفاده، لطفاً سامانه را به‌روزرسانی کنید.',
    actions: [
      {
        label: 'به‌روزرسانی',
        color: 'white',
        handler: () => {
          void forceFreshReload();
        },
      },
    ],
  });

  Dialog.create({
    title: 'به‌روزرسانی جدید نسخه وب',
    message:
      'نسخه جدیدی از سامانه اصناف منتشر شده است. برای دسترسی به آخرین امکانات و حفظ پایداری سامانه، به‌روزرسانی الزامی است.',
    ok: {
      label: 'به‌روزرسانی نسخه جدید',
      color: 'primary',
      unelevated: true,
      noCaps: true,
    },
    cancel: false,
    persistent: true,
    noEscDismiss: true,
    noBackdropDismiss: true,
    html: false,
  }).onOk(() => {
    void forceFreshReload();
  });
}

function handleChunkLoadFailure(): void {
  if (typeof window === 'undefined' || isNativeApp()) return;
  try {
    const lastReload = Number(sessionStorage.getItem(RELOAD_GUARD_KEY) || '0');
    if (Date.now() - lastReload < 15_000) {
      return;
    }
    sessionStorage.setItem(RELOAD_GUARD_KEY, String(Date.now()));
  } catch {
    // ignore storage errors
  }
  void forceFreshReload();
}

async function checkForUpdate(force = false): Promise<void> {
  if (
    reloading ||
    !CURRENT_VERSION ||
    import.meta.env.DEV ||
    typeof window === 'undefined' ||
    isNativeApp() ||
    (typeof navigator !== 'undefined' && navigator.onLine === false)
  ) {
    return;
  }

  const now = Date.now();
  if (!force && now - lastCheckAt < CHECK_THROTTLE_MS) return;
  lastCheckAt = now;

  try {
    const res = await fetch(`/version.json?t=${now}`, {
      cache: 'no-store',
      headers: { Pragma: 'no-cache', 'Cache-Control': 'no-cache' },
    });
    if (!res.ok) return;
    const data = (await res.json()) as { version?: string };
    if (data?.version && data.version !== CURRENT_VERSION) {
      showMandatoryUpdatePrompt();
    }
  } catch {
    // ignore network errors during background version check
  }
}

export default ({ router }: { router: Router }): void => {
  if (import.meta.env.DEV || typeof window === 'undefined' || isNativeApp()) {
    return;
  }

  window.addEventListener('vite:preloadError', (event) => {
    event.preventDefault();
    handleChunkLoadFailure();
  });

  router.onError((err) => {
    const msg = String(err?.message || err || '');
    if (
      msg.includes('Failed to fetch dynamically imported module') ||
      msg.includes('Importing a module script failed') ||
      msg.includes('Loading chunk') ||
      msg.includes('Unable to preload CSS')
    ) {
      handleChunkLoadFailure();
    }
  });

  if (!CURRENT_VERSION) return;

  void checkForUpdate(true);

  router.afterEach(() => {
    void checkForUpdate();
  });

  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'visible') {
      void checkForUpdate(true);
    }
  });

  window.addEventListener('focus', () => {
    void checkForUpdate();
  });

  window.addEventListener('online', () => {
    void checkForUpdate(true);
  });

  setInterval(() => {
    if (document.visibilityState !== 'hidden') {
      void checkForUpdate();
    }
  }, POLL_INTERVAL_MS);
};
