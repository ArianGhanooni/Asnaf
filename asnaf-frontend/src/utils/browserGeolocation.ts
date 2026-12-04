import { Capacitor } from '@capacitor/core';
import { Geolocation } from '@capacitor/geolocation';

export type GeolocationPlatform = 'ios' | 'android' | 'desktop';

export type BrowserGeolocationErrorCode =
  | 'unsupported'
  | 'insecure_context'
  | 'permission_denied'
  | 'position_unavailable'
  | 'timeout';

export interface BrowserGeolocationPosition {
  readonly latitude: number;
  readonly longitude: number;
  readonly accuracy: number;
}

export interface BrowserGeolocationError {
  readonly code: BrowserGeolocationErrorCode;
  readonly message: string;
  readonly caption?: string | undefined;
}

export interface RequestBrowserPositionCallbacks {
  readonly onSuccess: (pos: BrowserGeolocationPosition) => void;
  readonly onError: (err: BrowserGeolocationError) => void;
}

/**
 * Detects whether the active browser runs on iOS, Android, or Desktop
 * to provide platform-accurate GPS permission guidance.
 */
export function detectGeolocationPlatform(): GeolocationPlatform {
  if (typeof navigator === 'undefined') return 'desktop';
  const ua = navigator.userAgent || '';
  const isIosTouchMac = navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1;
  if (/iPad|iPhone|iPod/i.test(ua) || isIosTouchMac) {
    return 'ios';
  }
  if (/Android/i.test(ua)) {
    return 'android';
  }
  return 'desktop';
}

/**
 * Browsers block Geolocation API on non-HTTPS origins except loopback addresses.
 */
export function isGeolocationSecureContext(): boolean {
  if (typeof window === 'undefined') return true;
  if (window.isSecureContext) return true;
  const host = window.location.hostname.toLowerCase();
  return host === 'localhost' || host === '127.0.0.1' || host === '[::1]' || host === '::1';
}

function buildDeniedError(platform: GeolocationPlatform): BrowserGeolocationError {
  if (platform === 'ios') {
    return {
      code: 'permission_denied',
      message: 'دسترسی موقعیت مکانی (GPS) توسط مرورگر یا تنظیمات آیفون مسدود شده است.',
      caption:
        'در آیفون: Settings > Privacy & Security > Location Services را روشن کرده و دسترسی Safari/Chrome را روی While Using the App قرار دهید؛ سپس دوباره تلاش کنید.',
    };
  }
  if (platform === 'android') {
    return {
      code: 'permission_denied',
      message: 'اجازه دسترسی به موقعیت مکانی (GPS) در مرورگر اندروید داده نشد.',
      caption:
        'در اندروید: روی آیکون تنظیمات/قفل کنار نوار آدرس مرورگر بزنید > Permissions > Location را روی Allow قرار دهید و صفحه را مجدداً تست کنید.',
    };
  }
  return {
    code: 'permission_denied',
    message: 'اجازه دسترسی به موقعیت مکانی (GPS) در مرورگر داده نشد.',
    caption:
      'روی آیکون قفل/تنظیمات کنار نوار آدرس کلیک کرده و دسترسی Location را Allow کنید، یا نقطه را مستقیماً روی نقشه انتخاب نمایید.',
  };
}

function mapFallbackError(
  err: GeolocationPositionError,
  platform: GeolocationPlatform,
): BrowserGeolocationError {
  if (err.code === 1) {
    return buildDeniedError(platform);
  }
  if (err.code === 3) {
    return {
      code: 'timeout',
      message: 'زمان دریافت سیگنال GPS به پایان رسید.',
      caption:
        'لطفاً در فضای بازتر مجدداً دکمه GPS را بزنید یا موقعیت واحد صنفی را به‌صورت دستی روی نقشه انتخاب نمایید.',
    };
  }
  return {
    code: 'position_unavailable',
    message: 'دریافت موقعیت از GPS دستگاه ناموفق بود.',
    caption:
      platform === 'desktop'
        ? 'سیستم دسکتاپ فاقد گیرنده GPS است یا سرویس مکان‌یاب شبکه در دسترس نیست؛ می‌توانید نقطه دقیق واحد را روی نقشه انتخاب نمایید.'
        : 'لطفاً از روشن بودن Location / GPS در نوار تنظیمات گوشی اطمینان حاصل کرده و دوباره تلاش کنید.',
  };
}

function isNativeCapacitor(): boolean {
  try {
    return Capacitor.isNativePlatform();
  } catch {
    return false;
  }
}

async function requestNativeCapacitorPosition(callbacks: RequestBrowserPositionCallbacks): Promise<void> {
  const platform = detectGeolocationPlatform();
  try {
    let perms = await Geolocation.checkPermissions();
    if (perms.location !== 'granted' && perms.coarseLocation !== 'granted') {
      perms = await Geolocation.requestPermissions({ permissions: ['location', 'coarseLocation'] });
    }
    if (perms.location !== 'granted' && perms.coarseLocation !== 'granted') {
      callbacks.onError({
        code: 'permission_denied',
        message: 'اجازه دسترسی به موقعیت مکانی (GPS) در اپلیکیشن داده نشد.',
        caption:
          'در تنظیمات گوشی: Apps > دیده‌بان اصناف > Permissions > Location را روی Allow قرار دهید و مجدداً تلاش کنید.',
      });
      return;
    }

    let position;
    try {
      position = await Geolocation.getCurrentPosition({
        enableHighAccuracy: true,
        timeout: 12000,
        maximumAge: 0,
      });
    } catch {
      position = await Geolocation.getCurrentPosition({
        enableHighAccuracy: false,
        timeout: 10000,
        maximumAge: 15000,
      });
    }

    const latitude = Number(position.coords.latitude.toFixed(6));
    const longitude = Number(position.coords.longitude.toFixed(6));
    const accuracy = Math.round(position.coords.accuracy || 0);

    if (!Number.isFinite(latitude) || !Number.isFinite(longitude) || (latitude === 0 && longitude === 0)) {
      callbacks.onError({
        code: 'position_unavailable',
        message: 'مختصات جغرافیایی معتبری از GPS دریافت نشد.',
        caption: 'لطفاً از روشن بودن Location گوشی اطمینان حاصل کرده و دوباره تلاش کنید.',
      });
      return;
    }

    callbacks.onSuccess({ latitude, longitude, accuracy });
  } catch {
    callbacks.onError({
      code: 'position_unavailable',
      message: 'دریافت موقعیت از GPS دستگاه ناموفق بود.',
      caption:
        platform === 'android'
          ? 'لطفاً GPS گوشی را روشن کرده و دسترسی موقعیت مکانی اپلیکیشن را بررسی کنید.'
          : 'لطفاً از روشن بودن Location / GPS اطمینان حاصل کرده و دوباره تلاش کنید.',
    });
  }
}

/**
 * Triggers the native browser/Capacitor Geolocation permission prompt.
 * On Web, runs synchronously inside a user click handler (required for iOS Safari & Android Chrome).
 */
export function requestCurrentBrowserPosition(callbacks: RequestBrowserPositionCallbacks): void {
  if (isNativeCapacitor()) {
    void requestNativeCapacitorPosition(callbacks);
    return;
  }

  if (typeof navigator === 'undefined' || !('geolocation' in navigator) || !navigator.geolocation) {
    callbacks.onError({
      code: 'unsupported',
      message: 'مرورگر شما از قابلیت موقعیت‌یابی (GPS) پشتیبانی نمی‌کند.',
      caption: 'می‌توانید موقعیت واحد را مستقیماً با کلیک روی نقشه انتخاب نمایید.',
    });
    return;
  }

  if (!isGeolocationSecureContext()) {
    callbacks.onError({
      code: 'insecure_context',
      message: 'درخواست دسترسی GPS در مرورگر نیازمند اتصال امن (HTTPS) است.',
      caption:
        'لطفاً سامانه را با آدرس HTTPS (یا localhost) باز کنید یا موقعیت را به‌صورت دستی روی نقشه انتخاب نمایید.',
    });
    return;
  }

  const platform = detectGeolocationPlatform();

  const handleSuccess = (position: GeolocationPosition): void => {
    const latitude = Number(position.coords.latitude.toFixed(6));
    const longitude = Number(position.coords.longitude.toFixed(6));
    const accuracy = Math.round(position.coords.accuracy || 0);

    if (!Number.isFinite(latitude) || !Number.isFinite(longitude) || (latitude === 0 && longitude === 0)) {
      callbacks.onError({
        code: 'position_unavailable',
        message: 'مختصات جغرافیایی معتبری از GPS دریافت نشد.',
        caption: 'لطفاً مجدداً تلاش کنید یا موقعیت واحد را روی نقشه انتخاب نمایید.',
      });
      return;
    }

    callbacks.onSuccess({ latitude, longitude, accuracy });
  };

  navigator.geolocation.getCurrentPosition(
    handleSuccess,
    (primaryErr: GeolocationPositionError) => {
      if (primaryErr.code === 1) {
        callbacks.onError(buildDeniedError(platform));
        return;
      }

      if (primaryErr.code === 2 || primaryErr.code === 3) {
        // Fallback synchronously to low-accuracy fix when high-accuracy GPS times out or fails indoors
        navigator.geolocation.getCurrentPosition(
          handleSuccess,
          (retryErr: GeolocationPositionError) => {
            callbacks.onError(mapFallbackError(retryErr, platform));
          },
          { enableHighAccuracy: false, timeout: 10000, maximumAge: 15000 },
        );
        return;
      }

      callbacks.onError(mapFallbackError(primaryErr, platform));
    },
    { enableHighAccuracy: true, timeout: 12000, maximumAge: 0 },
  );
}
