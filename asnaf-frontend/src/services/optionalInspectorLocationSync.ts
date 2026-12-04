import { reactive } from 'vue';
import { Capacitor, registerPlugin } from '@capacitor/core';
import { Geolocation } from '@capacitor/geolocation';
import { inspectorsApi } from 'src/api/inspectorsApi';
import { isValidCoordinate } from 'src/utils/ahvazNeighborhoods';
import { isGeolocationSecureContext } from 'src/utils/browserGeolocation';

interface NativeSettingsPlugin {
  openAppSettings(): Promise<void>;
  openLocationSettings(): Promise<void>;
}

const NativeSettings = registerPlugin<NativeSettingsPlugin>('NativeSettings');

export type InspectorLocationSyncStatus =
  | 'idle'
  | 'checking'
  | 'active'
  | 'permission_denied'
  | 'prompt_needed'
  | 'gps_disabled'
  | 'unavailable';

export interface InspectorLocationReactiveState {
  status: InspectorLocationSyncStatus;
  isNative: boolean;
  canRequestSystemDialog: boolean;
  showGuideModal: boolean;
  lastCoords: { latitude: number; longitude: number } | null;
  lastSyncedAt: number | null;
}

export const inspectorLocationState = reactive<InspectorLocationReactiveState>({
  status: 'idle',
  isNative: Capacitor.isNativePlatform(),
  canRequestSystemDialog: true,
  showGuideModal: false,
  lastCoords: null,
  lastSyncedAt: null,
});

const HEARTBEAT_INTERVAL_MS = 10_000;
const MIN_POST_INTERVAL_MS = 4_000;

let isSessionActive = false;
let watchId: number | null = null;
let nativeWatchId: string | null = null;
let heartbeatTimer: ReturnType<typeof setInterval> | null = null;
let lastCoords: { latitude: number; longitude: number } | null = null;
let lastPostedAt = 0;
let isPosting = false;
let lifecycleListenersBound = false;
let permissionStatusRef: PermissionStatus | null = null;
let webGeolocationUnavailable = false;

function bindLifecycleListeners(): void {
  if (lifecycleListenersBound || typeof document === 'undefined') return;
  document.addEventListener('visibilitychange', handleVisibilityOrFocus);
  if (typeof window !== 'undefined') {
    window.addEventListener('focus', handleVisibilityOrFocus);
  }
  lifecycleListenersBound = true;
}

function unbindLifecycleListeners(): void {
  if (!lifecycleListenersBound || typeof document === 'undefined') return;
  document.removeEventListener('visibilitychange', handleVisibilityOrFocus);
  if (typeof window !== 'undefined') {
    window.removeEventListener('focus', handleVisibilityOrFocus);
  }
  lifecycleListenersBound = false;
}

function ensureHeartbeatRunning(): void {
  if (heartbeatTimer === null) {
    heartbeatTimer = setInterval(() => {
      if (typeof document !== 'undefined' && document.visibilityState === 'hidden') return;
      if (lastCoords) {
        void pushLocationSilently(lastCoords.latitude, lastCoords.longitude, false);
      }
    }, HEARTBEAT_INTERVAL_MS);
  }
  bindLifecycleListeners();
}

async function pushLocationSilently(latitude: number, longitude: number, force = false): Promise<void> {
  if (!isValidCoordinate(latitude, longitude)) return;
  const now = Date.now();
  if (!force && now - lastPostedAt < MIN_POST_INTERVAL_MS) return;
  if (isPosting) return;

  isPosting = true;
  try {
    await inspectorsApi.updateLocation({ latitude, longitude });
    lastPostedAt = Date.now();
    inspectorLocationState.lastSyncedAt = lastPostedAt;
  } catch {
    // Silent optional sync — never block or surface errors to the inspector
  } finally {
    isPosting = false;
  }
}

function handleVisibilityOrFocus(): void {
  if (!isSessionActive) return;
  if (typeof document !== 'undefined' && document.visibilityState === 'hidden') return;

  if (lastCoords) {
    void pushLocationSilently(lastCoords.latitude, lastCoords.longitude, true);
  }

  // Auto-recover when inspector returns from Android Settings or toggles browser site permissions
  if (inspectorLocationState.status !== 'active') {
    void recheckAndAutoRecover();
  }
}

async function recheckAndAutoRecover(): Promise<void> {
  if (!isSessionActive) return;
  if (Capacitor.isNativePlatform()) {
    try {
      const perms = await Geolocation.checkPermissions();
      const granted = perms.location === 'granted' || perms.coarseLocation === 'granted';
      if (granted) {
        inspectorLocationState.showGuideModal = false;
        await startNativeRealtimeWatch(false);
      } else {
        inspectorLocationState.canRequestSystemDialog =
          perms.location === 'prompt' ||
          perms.location === 'prompt-with-rationale' ||
          perms.coarseLocation === 'prompt' ||
          perms.coarseLocation === 'prompt-with-rationale';
        inspectorLocationState.status = 'permission_denied';
      }
    } catch {
      // Ignore check error
    }
    return;
  }

  if ('permissions' in navigator && typeof navigator.permissions?.query === 'function') {
    try {
      const status = await navigator.permissions.query({ name: 'geolocation' });
      if (!isSessionActive) return;
      if (status.state === 'granted') {
        webGeolocationUnavailable = false;
        inspectorLocationState.showGuideModal = false;
        startSilentWatch();
      } else if (status.state === 'denied') {
        inspectorLocationState.status = 'permission_denied';
        inspectorLocationState.canRequestSystemDialog = false;
      } else if (status.state === 'prompt') {
        inspectorLocationState.status = 'prompt_needed';
        inspectorLocationState.canRequestSystemDialog = true;
      }
    } catch {
      // Ignore Permissions API unsupported errors
    }
  }
}

function clearBrowserWatchOnly(): void {
  if (watchId !== null && typeof navigator !== 'undefined' && navigator.geolocation) {
    navigator.geolocation.clearWatch(watchId);
    watchId = null;
  }
}

function stopSilentWatch(): void {
  if (nativeWatchId !== null) {
    const idToClear = nativeWatchId;
    nativeWatchId = null;
    void Geolocation.clearWatch({ id: idToClear }).catch(() => undefined);
  }
  clearBrowserWatchOnly();
  if (heartbeatTimer !== null) {
    clearInterval(heartbeatTimer);
    heartbeatTimer = null;
  }
}

function startSilentWatch(): void {
  if (!isSessionActive) return;
  bindLifecycleListeners();

  if (
    typeof navigator === 'undefined' ||
    !('geolocation' in navigator) ||
    !navigator.geolocation ||
    !isGeolocationSecureContext()
  ) {
    inspectorLocationState.status = 'unavailable';
    return;
  }

  if (watchId !== null || webGeolocationUnavailable) return;

  watchId = navigator.geolocation.watchPosition(
    (pos) => {
      const lat = Number(pos.coords.latitude.toFixed(6));
      const lng = Number(pos.coords.longitude.toFixed(6));
      if (!isValidCoordinate(lat, lng)) return;
      const isFirstFix = lastCoords === null;
      lastCoords = { latitude: lat, longitude: lng };
      inspectorLocationState.lastCoords = lastCoords;
      inspectorLocationState.status = 'active';
      inspectorLocationState.showGuideModal = false;
      void pushLocationSilently(lat, lng, isFirstFix);
    },
    (err: GeolocationPositionError) => {
      if (err.code === 1) {
        // PERMISSION_DENIED
        clearBrowserWatchOnly();
        inspectorLocationState.status = 'permission_denied';
        inspectorLocationState.canRequestSystemDialog = false;
      } else if (err.code === 2) {
        // Google Network Location Provider (googleapis.com) returned 403 or no hardware GPS:
        // stop browser watch so Chromium doesn't repeatedly log 403, while keeping heartbeat alive if lastCoords exists.
        webGeolocationUnavailable = true;
        clearBrowserWatchOnly();
        if (!lastCoords) {
          inspectorLocationState.status = 'unavailable';
        }
      }
    },
    { enableHighAccuracy: true, timeout: 15000, maximumAge: 5000 },
  );

  ensureHeartbeatRunning();
}

async function startNativeRealtimeWatch(promptIfNotGranted = true): Promise<boolean> {
  if (!isSessionActive) return false;
  inspectorLocationState.isNative = true;
  bindLifecycleListeners();

  try {
    let perms = await Geolocation.checkPermissions();
    let isGranted = perms.location === 'granted' || perms.coarseLocation === 'granted';

    if (!isGranted && promptIfNotGranted) {
      perms = await Geolocation.requestPermissions({ permissions: ['location', 'coarseLocation'] });
      isGranted = perms.location === 'granted' || perms.coarseLocation === 'granted';
    }

    if (!isSessionActive) return false;

    if (!isGranted) {
      inspectorLocationState.canRequestSystemDialog =
        perms.location === 'prompt' ||
        perms.location === 'prompt-with-rationale' ||
        perms.coarseLocation === 'prompt' ||
        perms.coarseLocation === 'prompt-with-rationale';
      inspectorLocationState.status = 'permission_denied';
      return false;
    }

    inspectorLocationState.status = 'active';
    inspectorLocationState.showGuideModal = false;

    try {
      const initial = await Geolocation.getCurrentPosition({
        enableHighAccuracy: true,
        timeout: 12000,
        maximumAge: 5000,
      });
      if (!isSessionActive) return true;
      const lat = Number(initial.coords.latitude.toFixed(6));
      const lng = Number(initial.coords.longitude.toFixed(6));
      if (isValidCoordinate(lat, lng)) {
        lastCoords = { latitude: lat, longitude: lng };
        inspectorLocationState.lastCoords = lastCoords;
        inspectorLocationState.status = 'active';
        void pushLocationSilently(lat, lng, true);
      }
    } catch (posErr) {
      const msg = posErr instanceof Error ? posErr.message.toLowerCase() : '';
      if (msg.includes('disabled') || msg.includes('location services')) {
        inspectorLocationState.status = 'gps_disabled';
      }
    }

    if (nativeWatchId !== null) {
      const prevId = nativeWatchId;
      nativeWatchId = null;
      await Geolocation.clearWatch({ id: prevId }).catch(() => undefined);
    }

    nativeWatchId = await Geolocation.watchPosition(
      { enableHighAccuracy: true, timeout: 15000, maximumAge: 5000 },
      (pos, err) => {
        if (!isSessionActive) return;
        if (err) {
          const errMsg = typeof err.message === 'string' ? err.message.toLowerCase() : '';
          if (errMsg.includes('denied') || errMsg.includes('permission')) {
            inspectorLocationState.status = 'permission_denied';
          } else if (errMsg.includes('disabled') || errMsg.includes('location services')) {
            inspectorLocationState.status = 'gps_disabled';
          }
          return;
        }
        if (!pos) return;
        const lat = Number(pos.coords.latitude.toFixed(6));
        const lng = Number(pos.coords.longitude.toFixed(6));
        if (!isValidCoordinate(lat, lng)) return;
        lastCoords = { latitude: lat, longitude: lng };
        inspectorLocationState.lastCoords = lastCoords;
        inspectorLocationState.status = 'active';
        void pushLocationSilently(lat, lng, false);
      },
    );

    ensureHeartbeatRunning();
    return true;
  } catch {
    inspectorLocationState.status = 'permission_denied';
    return false;
  }
}

export const optionalInspectorLocationSync = {
  state: inspectorLocationState,

  async startRealtime(): Promise<void> {
    isSessionActive = true;
    inspectorLocationState.isNative = Capacitor.isNativePlatform();
    inspectorLocationState.status = 'checking';
    bindLifecycleListeners();

    try {
      if (Capacitor.isNativePlatform()) {
        await startNativeRealtimeWatch(true);
        return;
      }
    } catch {
      // Fall back to web geolocation
    }

    if (
      typeof navigator === 'undefined' ||
      !('geolocation' in navigator) ||
      !navigator.geolocation ||
      !isGeolocationSecureContext()
    ) {
      inspectorLocationState.status = 'unavailable';
      return;
    }

    if ('permissions' in navigator && typeof navigator.permissions?.query === 'function') {
      try {
        const status = await navigator.permissions.query({ name: 'geolocation' });
        if (!isSessionActive) return;
        if (permissionStatusRef) {
          permissionStatusRef.onchange = null;
        }
        permissionStatusRef = status;
        status.onchange = () => {
          if (!isSessionActive) return;
          if (status.state === 'granted') {
            webGeolocationUnavailable = false;
            inspectorLocationState.showGuideModal = false;
            startSilentWatch();
          } else if (status.state === 'denied') {
            stopSilentWatch();
            inspectorLocationState.status = 'permission_denied';
            inspectorLocationState.canRequestSystemDialog = false;
            if (lastCoords !== null) {
              lastCoords = null;
              inspectorLocationState.lastCoords = null;
              void inspectorsApi.clearLocation().catch(() => undefined);
            }
          } else if (status.state === 'prompt') {
            inspectorLocationState.status = 'prompt_needed';
            inspectorLocationState.canRequestSystemDialog = true;
          }
        };

        if (status.state === 'denied') {
          inspectorLocationState.status = 'permission_denied';
          inspectorLocationState.canRequestSystemDialog = false;
          return;
        }
      } catch {
        // Ignore Permissions API unsupported errors
      }
    }

    // watchPosition immediately requests initial position and continues watching without duplicate googleapis.com calls
    startSilentWatch();
  },

  async startIfAlreadyGranted(): Promise<void> {
    isSessionActive = true;
    bindLifecycleListeners();

    if (Capacitor.isNativePlatform()) {
      await startNativeRealtimeWatch(false);
      return;
    }

    if (
      typeof navigator === 'undefined' ||
      !('permissions' in navigator) ||
      typeof navigator.permissions?.query !== 'function' ||
      !isGeolocationSecureContext()
    ) {
      return;
    }

    try {
      const status = await navigator.permissions.query({ name: 'geolocation' });
      if (!isSessionActive) return;

      if (permissionStatusRef) {
        permissionStatusRef.onchange = null;
      }
      permissionStatusRef = status;
      status.onchange = () => {
        if (!isSessionActive) return;
        if (status.state === 'granted') {
          webGeolocationUnavailable = false;
          inspectorLocationState.showGuideModal = false;
          startSilentWatch();
        } else {
          stopSilentWatch();
          if (status.state === 'denied') {
            inspectorLocationState.status = 'permission_denied';
            inspectorLocationState.canRequestSystemDialog = false;
            if (lastCoords !== null) {
              lastCoords = null;
              inspectorLocationState.lastCoords = null;
              void inspectorsApi.clearLocation().catch(() => undefined);
            }
          }
        }
      };

      if (status.state === 'granted') {
        startSilentWatch();
      } else if (status.state === 'denied') {
        inspectorLocationState.status = 'permission_denied';
        inspectorLocationState.canRequestSystemDialog = false;
      }
    } catch {
      // Ignore Permissions API unsupported errors silently
    }
  },

  /**
   * Called directly from a user button click in the banner/header/modal to recover permission.
   */
  async requestOrRecoverPermission(): Promise<'granted' | 'opened_native_settings' | 'showed_guide'> {
    isSessionActive = true;
    bindLifecycleListeners();

    if (Capacitor.isNativePlatform()) {
      try {
        if (inspectorLocationState.status === 'gps_disabled') {
          await this.openNativeLocationSettings();
          return 'opened_native_settings';
        }

        const permsBefore = await Geolocation.checkPermissions();
        if (permsBefore.location === 'granted' || permsBefore.coarseLocation === 'granted') {
          await startNativeRealtimeWatch(false);
          return 'granted';
        }

        // Try requesting system dialog first (works if denied only once: prompt-with-rationale)
        const permsAfter = await Geolocation.requestPermissions({
          permissions: ['location', 'coarseLocation'],
        });
        const grantedNow =
          permsAfter.location === 'granted' || permsAfter.coarseLocation === 'granted';

        if (grantedNow) {
          await startNativeRealtimeWatch(false);
          return 'granted';
        }

        // Android OS blocked further dialogs ('denied') -> open App Info > Permissions directly
        inspectorLocationState.canRequestSystemDialog = false;
        inspectorLocationState.status = 'permission_denied';
        await this.openNativeAppSettings();
        inspectorLocationState.showGuideModal = true;
        return 'opened_native_settings';
      } catch {
        await this.openNativeAppSettings();
        inspectorLocationState.showGuideModal = true;
        return 'opened_native_settings';
      }
    }

    // Web Browser recovery
    if (
      typeof navigator === 'undefined' ||
      !('geolocation' in navigator) ||
      !navigator.geolocation ||
      !isGeolocationSecureContext()
    ) {
      inspectorLocationState.showGuideModal = true;
      return 'showed_guide';
    }

    return new Promise((resolve) => {
      navigator.geolocation.getCurrentPosition(
        (pos) => {
          const lat = Number(pos.coords.latitude.toFixed(6));
          const lng = Number(pos.coords.longitude.toFixed(6));
          if (isValidCoordinate(lat, lng)) {
            lastCoords = { latitude: lat, longitude: lng };
            inspectorLocationState.lastCoords = lastCoords;
          }
          webGeolocationUnavailable = false;
          inspectorLocationState.status = 'active';
          inspectorLocationState.showGuideModal = false;
          startSilentWatch();
          if (lastCoords) {
            void pushLocationSilently(lastCoords.latitude, lastCoords.longitude, true);
          }
          resolve('granted');
        },
        (err) => {
          if (err.code === 1) {
            inspectorLocationState.status = 'permission_denied';
            inspectorLocationState.canRequestSystemDialog = false;
            inspectorLocationState.showGuideModal = true;
            resolve('showed_guide');
          } else {
            // Position unavailable or timeout, try low accuracy once
            navigator.geolocation.getCurrentPosition(
              (pos2) => {
                const lat = Number(pos2.coords.latitude.toFixed(6));
                const lng = Number(pos2.coords.longitude.toFixed(6));
                if (isValidCoordinate(lat, lng)) {
                  lastCoords = { latitude: lat, longitude: lng };
                  inspectorLocationState.lastCoords = lastCoords;
                }
                webGeolocationUnavailable = false;
                inspectorLocationState.status = 'active';
                inspectorLocationState.showGuideModal = false;
                startSilentWatch();
                resolve('granted');
              },
              () => {
                inspectorLocationState.showGuideModal = true;
                resolve('showed_guide');
              },
              { enableHighAccuracy: false, timeout: 8000, maximumAge: 30000 },
            );
          }
        },
        { enableHighAccuracy: true, timeout: 8000, maximumAge: 0 },
      );
    });
  },

  async openNativeAppSettings(): Promise<void> {
    if (!Capacitor.isNativePlatform()) return;
    try {
      await NativeSettings.openAppSettings();
    } catch {
      // Fallback if custom plugin is not yet installed in older APK
    }
  },

  async openNativeLocationSettings(): Promise<void> {
    if (!Capacitor.isNativePlatform()) return;
    try {
      await NativeSettings.openLocationSettings();
    } catch {
      // Fallback
    }
  },

  openGuideModal(): void {
    inspectorLocationState.showGuideModal = true;
  },

  closeGuideModal(): void {
    inspectorLocationState.showGuideModal = false;
  },

  reportCapturedLocation(latitude: number, longitude: number): void {
    if (!isValidCoordinate(latitude, longitude)) return;
    lastCoords = { latitude, longitude };
    inspectorLocationState.lastCoords = lastCoords;
    inspectorLocationState.status = 'active';
    inspectorLocationState.showGuideModal = false;
    void pushLocationSilently(latitude, longitude, true);
    if (isSessionActive) {
      ensureHeartbeatRunning();
      if ( !Capacitor.isNativePlatform() && watchId === null && !webGeolocationUnavailable) {
        startSilentWatch();
      }
    }
  },

  stop(): void {
    isSessionActive = false;
    webGeolocationUnavailable = false;
    inspectorLocationState.status = 'idle';
    inspectorLocationState.showGuideModal = false;
    stopSilentWatch();
    unbindLifecycleListeners();
    if (permissionStatusRef) {
      permissionStatusRef.onchange = null;
      permissionStatusRef = null;
    }
  },

  async notifyOfflineAndStop(): Promise<void> {
    const shouldClear = lastCoords !== null || watchId !== null || nativeWatchId !== null;
    this.stop();
    lastCoords = null;
    inspectorLocationState.lastCoords = null;
    if (shouldClear) {
      try {
        await inspectorsApi.clearLocation();
      } catch {
        // Ignore network errors during logout cleanup
      }
    }
  },
};
