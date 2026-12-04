<script setup lang="ts">
import { ref, computed, watch, onMounted, onBeforeUnmount } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useQuasar } from 'quasar';
import Feature from '@neshan-maps-platform/ol/Feature';
import type { FeatureLike } from '@neshan-maps-platform/ol/Feature';
import type OlMap from '@neshan-maps-platform/ol/Map';
import type MapBrowserEvent from '@neshan-maps-platform/ol/MapBrowserEvent';
import { boundingExtent } from '@neshan-maps-platform/ol/extent';
import LineString from '@neshan-maps-platform/ol/geom/LineString';
import Point from '@neshan-maps-platform/ol/geom/Point';
import VectorLayer from '@neshan-maps-platform/ol/layer/Vector';
import VectorSource from '@neshan-maps-platform/ol/source/Vector';
import CircleStyle from '@neshan-maps-platform/ol/style/Circle';
import Fill from '@neshan-maps-platform/ol/style/Fill';
import Stroke from '@neshan-maps-platform/ol/style/Stroke';
import Style from '@neshan-maps-platform/ol/style/Style';
import Text from '@neshan-maps-platform/ol/style/Text';
import NeshanMapWrapper from 'src/components/map/NeshanMapWrapper.vue';
import {
  escapeHtml,
  flyToLatLng,
  fromOlCoord,
  toOlCoord,
} from 'src/components/map/olHelpers';
import {
  neshanApi,
  type NeshanDirectionRouteDTO,
  type NeshanDirectionStepDTO,
} from 'src/api/neshanApi';
import { AHVAZ_CENTER, isValidCoordinate } from 'src/utils/ahvazNeighborhoods';
import { requestCurrentBrowserPosition } from 'src/utils/browserGeolocation';
import { fa } from 'src/utils/fa';
import {
  Navigation,
  Route,
  MapPin,
  Crosshair,
  Car,
  Bike,
  Clock,
  ArrowRight,
  RefreshCw,
  Compass,
  CheckCircle2,
  AlertCircle,
  Copy,
  Maximize2,
  MousePointerClick,
} from 'lucide-vue-next';

const route = useRoute();
const router = useRouter();
const $q = useQuasar();

const wrapperRef = ref<InstanceType<typeof NeshanMapWrapper> | null>(null);
let mapInstance: OlMap | null = null;
let routeSource: VectorSource<LineString> | null = null;
let routeLayer: VectorLayer<VectorSource<LineString>> | null = null;
let stepSource: VectorSource<Point> | null = null;
let stepLayer: VectorLayer<VectorSource<Point>> | null = null;
let endpointSource: VectorSource<Point> | null = null;
let endpointLayer: VectorLayer<VectorSource<Point>> | null = null;

const destLat = computed<number>(() => {
  const raw = Number(route.query.lat);
  return Number.isFinite(raw) && isValidCoordinate(raw, Number(route.query.lng))
    ? raw
    : AHVAZ_CENTER[0];
});

const destLng = computed<number>(() => {
  const raw = Number(route.query.lng);
  return Number.isFinite(raw) && isValidCoordinate(Number(route.query.lat), raw)
    ? raw
    : AHVAZ_CENTER[1];
});

const unitName = computed<string>(() => {
  return typeof route.query.name === 'string' && route.query.name.trim()
    ? route.query.name.trim()
    : 'واحد صنفی مقصد';
});

const unitAddress = computed<string>(() => {
  return typeof route.query.address === 'string' ? route.query.address.trim() : '';
});

// Origin coordinates: initialize from query if provided, otherwise default to Ahvaz center until GPS or map click
const initialOriginLat = Number(route.query.originLat);
const initialOriginLng = Number(route.query.originLng);
const hasQueryOrigin =
  Number.isFinite(initialOriginLat) &&
  Number.isFinite(initialOriginLng) &&
  isValidCoordinate(initialOriginLat, initialOriginLng);

const originLat = ref<number>(hasQueryOrigin ? initialOriginLat : AHVAZ_CENTER[0]);
const originLng = ref<number>(hasQueryOrigin ? initialOriginLng : AHVAZ_CENTER[1]);
const originSourceKind = ref<'gps' | 'custom' | 'default'>(hasQueryOrigin ? 'custom' : 'default');
const originAddress = ref<string>(
  hasQueryOrigin ? 'نقطه مبدأ انتخاب‌شده' : 'مرکز اهواز (مبدأ پیش‌فرض - قابل تغییر با GPS یا کلیک روی نقشه)',
);

const vehicleType = ref<'car' | 'motorcycle'>('car');
const withTraffic = ref<boolean>(true);
const pickingOriginOnMap = ref<boolean>(false);
const locatingGps = ref<boolean>(false);
const loadingRoute = ref<boolean>(false);
const routeError = ref<string>('');

const routes = ref<NeshanDirectionRouteDTO[]>([]);
const selectedRouteIndex = ref<number>(0);
const activeStepIndex = ref<number | null>(null);

const activeRoute = computed<NeshanDirectionRouteDTO | null>(() => {
  return routes.value[selectedRouteIndex.value] ?? routes.value[0] ?? null;
});

const activeSteps = computed<NeshanDirectionStepDTO[]>(() => {
  return activeRoute.value?.steps ?? [];
});

const originKindLabel = computed<string>(() => {
  if (originSourceKind.value === 'gps') return 'موقعیت فعلی (GPS)';
  if (originSourceKind.value === 'custom') return 'انتخاب‌شده روی نقشه';
  return 'مبدأ پیش‌فرض اهواز';
});

async function resolveOriginAddress(lat: number, lng: number): Promise<void> {
  try {
    const rev = await neshanApi.reverse(lat, lng);
    const parts = [rev.neighbourhood, rev.routeName, rev.formattedAddress]
      .filter((p): p is string => typeof p === 'string' && p.trim().length > 0);
    if (parts.length > 0) {
      originAddress.value = parts[0]!;
    }
  } catch {
    // keep current label
  }
}

async function fetchDirections(autoFit = true): Promise<void> {
  if (!isValidCoordinate(originLat.value, originLng.value) || !isValidCoordinate(destLat.value, destLng.value)) {
    routeError.value = 'مختصات مبدأ یا مقصد نامعتبر است.';
    return;
  }

  loadingRoute.value = true;
  routeError.value = '';

  try {
    const res = await neshanApi.direction({
      originLat: originLat.value,
      originLng: originLng.value,
      destLat: destLat.value,
      destLng: destLng.value,
      type: vehicleType.value,
      traffic: withTraffic.value,
      alternative: true,
    });

    if (!res.routes || res.routes.length === 0) {
      routes.value = [];
      routeError.value = 'مسیری بین مبدأ و مقصد انتخاب‌شده از سرویس مسیریابی نشان یافت نشد.';
      renderMapLayers(false);
      return;
    }

    routes.value = res.routes;
    selectedRouteIndex.value = 0;
    activeStepIndex.value = null;
    renderMapLayers(autoFit);
  } catch {
    routeError.value = 'خطا در دریافت اطلاعات مسیریابی از سرویس نشان. لطفاً اتصال شبکه را بررسی و مجدداً تلاش کنید.';
  } finally {
    loadingRoute.value = false;
  }
}

function renderMapLayers(fitExtent = false): void {
  if (!routeSource || !stepSource || !endpointSource) return;

  routeSource.clear();
  stepSource.clear();
  endpointSource.clear();

  // 1. Render alternative routes first, then active route on top
  routes.value.forEach((r, idx) => {
    if (!r.coordinates || r.coordinates.length < 2) return;
    const olCoords = r.coordinates.map(([lat, lng]) => toOlCoord(lat, lng));
    const isSelected = idx === selectedRouteIndex.value;

    const lineFeature = new Feature({
      geometry: new LineString(olCoords),
      featureKind: 'route-line',
      routeIndex: idx,
    });

    if (isSelected) {
      lineFeature.setStyle([
        new Style({
          zIndex: 20,
          stroke: new Stroke({
            color: '#1e3a8a',
            width: 9,
          }),
        }),
        new Style({
          zIndex: 21,
          stroke: new Stroke({
            color: vehicleType.value === 'motorcycle' ? '#7c3aed' : '#2563eb',
            width: 5.5,
          }),
        }),
      ]);
    } else {
      lineFeature.setStyle(
        new Style({
          zIndex: 10,
          stroke: new Stroke({
            color: 'rgba(100, 116, 139, 0.75)',
            width: 5,
            lineDash: [8, 6],
          }),
        }),
      );
    }

    routeSource!.addFeature(lineFeature);
  });

  // 2. Render turn-by-turn step points on the active route
  const currentRoute = activeRoute.value;
  if (currentRoute?.steps) {
    currentRoute.steps.forEach((step, sIdx) => {
      if (!isValidCoordinate(step.startLatitude, step.startLongitude)) return;
      const isStepActive = activeStepIndex.value === sIdx;
      const stepFeat = new Feature({
        geometry: new Point(toOlCoord(step.startLatitude, step.startLongitude)),
        featureKind: 'route-step',
        stepIndex: sIdx,
        payload: step,
      });

      stepFeat.setStyle(
        new Style({
          zIndex: isStepActive ? 45 : 30,
          image: new CircleStyle({
            radius: isStepActive ? 8 : 5,
            fill: new Fill({
              color: isStepActive ? '#f59e0b' : '#ffffff',
            }),
            stroke: new Stroke({
              color: isStepActive ? '#ffffff' : '#1d4ed8',
              width: isStepActive ? 2.5 : 2,
            }),
          }),
        }),
      );

      stepSource!.addFeature(stepFeat);
    });
  }

  // 3. Render Origin and Destination markers
  if (isValidCoordinate(originLat.value, originLng.value)) {
    const originFeat = new Feature({
      geometry: new Point(toOlCoord(originLat.value, originLng.value)),
      featureKind: 'origin',
    });
    originFeat.setStyle(
      new Style({
        zIndex: 55,
        image: new CircleStyle({
          radius: 10,
          fill: new Fill({ color: '#2563eb' }),
          stroke: new Stroke({ color: '#ffffff', width: 3 }),
        }),
        text: new Text({
          text: 'مبدأ حرکت',
          font: '700 12px Vazirmatn, sans-serif',
          offsetY: -20,
          fill: new Fill({ color: '#1e3a8a' }),
          stroke: new Stroke({ color: '#ffffff', width: 3.5 }),
        }),
      }),
    );
    endpointSource.addFeature(originFeat);
  }

  if (isValidCoordinate(destLat.value, destLng.value)) {
    const destFeat = new Feature({
      geometry: new Point(toOlCoord(destLat.value, destLng.value)),
      featureKind: 'destination',
    });
    destFeat.setStyle(
      new Style({
        zIndex: 60,
        image: new CircleStyle({
          radius: 11,
          fill: new Fill({ color: '#16a34a' }),
          stroke: new Stroke({ color: '#ffffff', width: 3 }),
        }),
        text: new Text({
          text: `مقصد: ${unitName.value}`,
          font: '700 12px Vazirmatn, sans-serif',
          offsetY: -22,
          fill: new Fill({ color: '#14532d' }),
          stroke: new Stroke({ color: '#ffffff', width: 3.5 }),
        }),
      }),
    );
    endpointSource.addFeature(destFeat);
  }

  if (fitExtent) {
    fitRouteBounds();
  }
}

function fitRouteBounds(): void {
  if (!mapInstance) return;
  const coords: ReturnType<typeof toOlCoord>[] = [];

  const currentRoute = activeRoute.value;
  if (currentRoute && currentRoute.coordinates.length > 0) {
    for (const [lat, lng] of currentRoute.coordinates) {
      coords.push(toOlCoord(lat, lng));
    }
  } else {
    if (isValidCoordinate(originLat.value, originLng.value)) {
      coords.push(toOlCoord(originLat.value, originLng.value));
    }
    if (isValidCoordinate(destLat.value, destLng.value)) {
      coords.push(toOlCoord(destLat.value, destLng.value));
    }
  }

  if (coords.length >= 2) {
    const extent = boundingExtent(coords);
    mapInstance.getView().fit(extent, {
      padding: [70, 70, 70, 70],
      maxZoom: 16,
      duration: 450,
    });
  }
}

function handleMapReady(map: OlMap): void {
  mapInstance = map;

  routeSource = new VectorSource<LineString>();
  routeLayer = new VectorLayer({ source: routeSource, zIndex: 20 });

  stepSource = new VectorSource<Point>();
  stepLayer = new VectorLayer({ source: stepSource, zIndex: 35 });

  endpointSource = new VectorSource<Point>();
  endpointLayer = new VectorLayer({ source: endpointSource, zIndex: 55 });

  map.addLayer(routeLayer);
  map.addLayer(stepLayer);
  map.addLayer(endpointLayer);

  renderMapLayers(true);
}

function handleMapClick(event: MapBrowserEvent<UIEvent>): void {
  if (!pickingOriginOnMap.value) return;
  const [clickedLat, clickedLng] = fromOlCoord(event.coordinate);
  if (!isValidCoordinate(clickedLat, clickedLng)) return;

  originLat.value = clickedLat;
  originLng.value = clickedLng;
  originSourceKind.value = 'custom';
  originAddress.value = `${clickedLat.toFixed(5)}, ${clickedLng.toFixed(5)}`;
  pickingOriginOnMap.value = false;

  $q.notify({
    type: 'positive',
    message: 'نقطه مبدأ جدید روی نقشه انتخاب شد و مسیر به‌روزرسانی گردید.',
    position: 'top',
    timeout: 2200,
  });

  void resolveOriginAddress(clickedLat, clickedLng);
  void fetchDirections(true);
}

function handleFeatureClick(info: { feature: FeatureLike }): void {
  if (pickingOriginOnMap.value) return;

  const kind = info.feature.get('featureKind') as string | undefined;
  if (kind === 'route-line') {
    const rIdx = info.feature.get('routeIndex') as number | undefined;
    if (typeof rIdx === 'number' && rIdx !== selectedRouteIndex.value) {
      selectRoute(rIdx);
    }
    return;
  }

  if (kind === 'route-step') {
    const sIdx = info.feature.get('stepIndex') as number | undefined;
    const step = info.feature.get('payload') as NeshanDirectionStepDTO | undefined;
    if (typeof sIdx === 'number' && step) {
      focusStep(step, sIdx);
    }
    return;
  }

  if (kind === 'destination') {
    wrapperRef.value?.showPopup(
      destLat.value,
      destLng.value,
      `<div style="font-weight:700;color:#15803d;margin-bottom:3px;">مقصد: ${escapeHtml(unitName.value)}</div>` +
        (unitAddress.value
          ? `<div style="font-size:0.74rem;color:#475569;">${escapeHtml(unitAddress.value)}</div>`
          : ''),
    );
    return;
  }

  if (kind === 'origin') {
    wrapperRef.value?.showPopup(
      originLat.value,
      originLng.value,
      `<div style="font-weight:700;color:#1d4ed8;margin-bottom:3px;">مبدأ حرکت (${escapeHtml(originKindLabel.value)})</div>` +
        `<div style="font-size:0.74rem;color:#475569;">${escapeHtml(originAddress.value)}</div>`,
    );
  }
}

function selectRoute(idx: number): void {
  selectedRouteIndex.value = idx;
  activeStepIndex.value = null;
  wrapperRef.value?.hidePopup();
  renderMapLayers(true);
}

function focusStep(step: NeshanDirectionStepDTO, idx: number): void {
  activeStepIndex.value = idx;
  renderMapLayers(false);
  if (mapInstance && isValidCoordinate(step.startLatitude, step.startLongitude)) {
    flyToLatLng(mapInstance, step.startLatitude, step.startLongitude, 16);
    wrapperRef.value?.showPopup(
      step.startLatitude,
      step.startLongitude,
      `<div style="font-size:0.7rem;font-weight:700;color:#2563eb;margin-bottom:2px;">گام ${fa(idx + 1)}${
        step.name ? ` · ${escapeHtml(step.name)}` : ''
      }</div>` +
        `<div style="font-weight:700;margin-bottom:4px;">${escapeHtml(step.instruction)}</div>` +
        `<div style="font-size:0.72rem;color:#64748b;">مسافت: ${escapeHtml(step.distanceText || `${fa(Math.round(step.distanceMeters))} متر`)} · زمان: ${escapeHtml(step.durationText || 'کمتر از ۱ دقیقه')}</div>`,
    );
  }
}

function useMyGpsLocation(silentOnMount = false): void {
  locatingGps.value = true;
  requestCurrentBrowserPosition({
    onSuccess: ({ latitude, longitude }) => {
      locatingGps.value = false;
      originLat.value = latitude;
      originLng.value = longitude;
      originSourceKind.value = 'gps';
      originAddress.value = 'موقعیت فعلی شما (GPS)';
      void resolveOriginAddress(latitude, longitude);
      void fetchDirections(true);
      if (!silentOnMount) {
        $q.notify({
          type: 'positive',
          message: 'موقعیت مکانی فعلی شما به‌عنوان مبدأ مسیریابی تنظیم شد.',
          position: 'top',
          timeout: 2200,
        });
      }
    },
    onError: (err) => {
      locatingGps.value = false;
      if (!silentOnMount) {
        $q.notify({
          type: 'warning',
          message: err.message,
          ...(err.caption ? { caption: err.caption } : {}),
          position: 'top',
          timeout: 4500,
        });
      }
    },
  });
}

function setVehicleType(type: 'car' | 'motorcycle'): void {
  if (vehicleType.value === type) return;
  vehicleType.value = type;
  void fetchDirections(false);
}

function toggleTraffic(val: boolean): void {
  if (withTraffic.value === val) return;
  withTraffic.value = val;
  void fetchDirections(false);
}

async function copyDestCoordinates(): Promise<void> {
  const text = `${destLat.value}, ${destLng.value}`;
  try {
    if (navigator?.clipboard?.writeText) {
      await navigator.clipboard.writeText(text);
      $q.notify({
        type: 'positive',
        message: 'مختصات مقصد در کلیپ‌بورد کپی شد.',
        caption: text,
        position: 'top',
        timeout: 2200,
      });
    }
  } catch {
    // ignore
  }
}

function goBack(): void {
  const fromPath = typeof route.query.from === 'string' ? route.query.from : '';
  if (fromPath && fromPath.startsWith('/')) {
    void router.push(fromPath);
    return;
  }
  if (window.history.length > 1) {
    router.back();
    return;
  }
  void router.push('/missions/gis');
}

watch(
  () => [route.query.lat, route.query.lng] as const,
  () => {
    void fetchDirections(true);
  },
);

onMounted(() => {
  void resolveOriginAddress(originLat.value, originLng.value);
  void fetchDirections(true);
  if (!hasQueryOrigin) {
    // Try silently acquiring GPS origin if available
    useMyGpsLocation(true);
  }
});

onBeforeUnmount(() => {
  if (mapInstance && routeLayer) mapInstance.removeLayer(routeLayer);
  if (mapInstance && stepLayer) mapInstance.removeLayer(stepLayer);
  if (mapInstance && endpointLayer) mapInstance.removeLayer(endpointLayer);
  routeSource = null;
  routeLayer = null;
  stepSource = null;
  stepLayer = null;
  endpointSource = null;
  endpointLayer = null;
  mapInstance = null;
});
</script>

<template>
  <div class="in-app-nav-page" dir="rtl" data-testid="in-app-navigation-page">
    <!-- Top Header Card -->
    <div class="nav-header-card shadow-card">
      <div class="nav-header-right">
        <div class="nav-brand-icon">
          <Route class="icon-md text-white" />
        </div>
        <div class="nav-title-block">
          <div class="nav-badge-row">
            <span class="nav-pill-badge">مسیریابی درون نرم‌افزاری نشان</span>
            <span class="nav-origin-chip">
              <Compass class="icon-xxs" />
              <span>مبدأ: {{ originKindLabel }}</span>
            </span>
          </div>
          <h1 class="nav-unit-title">مسیریابی به سمت «{{ unitName }}»</h1>
          <p v-if="unitAddress" class="nav-unit-address">
            <MapPin class="icon-xs text-primary shrink-0" />
            <span>{{ unitAddress }}</span>
          </p>
        </div>
      </div>

      <div class="nav-header-actions">
        <button
          type="button"
          class="btn-coords-chip"
          title="کپی مختصات مقصد"
          @click="copyDestCoordinates"
        >
          <Copy class="icon-xs" />
          <span dir="ltr">{{ destLat.toFixed(5) }}, {{ destLng.toFixed(5) }}</span>
        </button>

        <button
          type="button"
          class="btn-back"
          data-testid="btn-back-from-navigation"
          @click="goBack"
        >
          <ArrowRight class="icon-sm" />
          <span>بازگشت</span>
        </button>
      </div>
    </div>

    <!-- Routing Controls Toolbar -->
    <div class="nav-controls-bar shadow-card">
      <!-- Origin Controls -->
      <div class="control-group origin-group">
        <div class="origin-info">
          <span class="origin-label">نقطه مبدأ حرکت:</span>
          <span class="origin-address-text">{{ originAddress }}</span>
        </div>
        <div class="origin-buttons">
          <button
            type="button"
            class="ctrl-btn is-gps"
            :disabled="locatingGps"
            data-testid="btn-nav-use-gps"
            @click="useMyGpsLocation(false)"
          >
            <Crosshair class="icon-xs" :class="{ 'spin-anim': locatingGps }" />
            <span>{{ locatingGps ? 'در حال مکان‌یابی...' : 'موقعیت فعلی من (GPS)' }}</span>
          </button>

          <button
            type="button"
            class="ctrl-btn"
            :class="{ 'is-active-pick': pickingOriginOnMap }"
            data-testid="btn-nav-pick-origin"
            @click="pickingOriginOnMap = !pickingOriginOnMap"
          >
            <MousePointerClick class="icon-xs" />
            <span>{{ pickingOriginOnMap ? 'روی نقشه کلیک کنید...' : 'انتخاب مبدأ از روی نقشه' }}</span>
          </button>
        </div>
      </div>

      <!-- Vehicle & Traffic Switches -->
      <div class="control-group options-group">
        <div class="segmented-switch" role="group" aria-label="نوع وسیله نقلیه">
          <button
            type="button"
            class="seg-btn"
            :class="{ active: vehicleType === 'car' }"
            data-testid="btn-vehicle-car"
            @click="setVehicleType('car')"
          >
            <Car class="icon-xs" />
            <span>خودرو</span>
          </button>
          <button
            type="button"
            class="seg-btn"
            :class="{ active: vehicleType === 'motorcycle' }"
            data-testid="btn-vehicle-motorcycle"
            @click="setVehicleType('motorcycle')"
          >
            <Bike class="icon-xs" />
            <span>موتورسیکلت</span>
          </button>
        </div>

        <div class="segmented-switch" role="group" aria-label="وضعیت ترافیک">
          <button
            type="button"
            class="seg-btn"
            :class="{ active: withTraffic }"
            data-testid="btn-traffic-on"
            @click="toggleTraffic(true)"
          >
            <Clock class="icon-xs" />
            <span>با ترافیک لحظه‌ای</span>
          </button>
          <button
            type="button"
            class="seg-btn"
            :class="{ active: !withTraffic }"
            data-testid="btn-traffic-off"
            @click="toggleTraffic(false)"
          >
            <span>بدون ترافیک</span>
          </button>
        </div>

        <button
          type="button"
          class="ctrl-btn"
          :disabled="loadingRoute"
          title="محاسبه مجدد مسیر"
          data-testid="btn-refresh-route"
          @click="fetchDirections(true)"
        >
          <RefreshCw class="icon-xs" :class="{ 'spin-anim': loadingRoute }" />
          <span>بروزرسانی مسیر</span>
        </button>

        <button
          type="button"
          class="ctrl-btn"
          title="نمایش کل مسیر روی نقشه"
          @click="fitRouteBounds"
        >
          <Maximize2 class="icon-xs" />
          <span>نمای کل مسیر</span>
        </button>
      </div>
    </div>

    <!-- Pick Origin Hint Banner -->
    <div v-if="pickingOriginOnMap" class="pick-origin-banner">
      <MousePointerClick class="icon-sm" />
      <span>لطفاً روی نقطه دلخواه خود در نقشه کلیک کنید تا به‌عنوان «مبدأ حرکت» تنظیم شود.</span>
      <button type="button" class="banner-cancel-btn" @click="pickingOriginOnMap = false">
        لغو
      </button>
    </div>

    <!-- Error Banner -->
    <div v-if="routeError" class="route-error-banner">
      <AlertCircle class="icon-sm shrink-0" />
      <span>{{ routeError }}</span>
    </div>

    <!-- Alternative Routes Cards -->
    <div v-if="routes.length > 0" class="routes-selector-grid" data-testid="routes-selector-grid">
      <button
        v-for="(r, idx) in routes"
        :key="idx"
        type="button"
        class="route-option-card shadow-card"
        :class="{ active: selectedRouteIndex === idx }"
        :data-testid="`route-option-${idx}`"
        @click="selectRoute(idx)"
      >
        <div class="route-card-top">
          <span class="route-title-badge">
            <CheckCircle2 v-if="selectedRouteIndex === idx" class="icon-xs" />
            <Route v-else class="icon-xs" />
            <span>{{ idx === 0 ? 'مسیر پیشنهادی اول' : `مسیر جایگزین ${fa(idx + 1)}` }}</span>
          </span>
          <span class="route-duration-pill">{{ r.durationText || `${fa(Math.max(1, Math.round(r.durationSeconds / 60)))} دقیقه` }}</span>
        </div>
        <div class="route-summary-name">
          {{ r.summary || 'مسیر شهری اهواز' }}
        </div>
        <div class="route-meta-row">
          <span>مسافت کل: <strong>{{ r.distanceText || `${fa((r.distanceMeters / 1000).toFixed(1))} کیلومتر` }}</strong></span>
          <span>·</span>
          <span>{{ fa(r.steps.length) }} گام راهنما</span>
        </div>
      </button>
    </div>

    <!-- Main Content: Map + Turn-by-Turn Steps -->
    <div class="nav-workspace-grid">
      <!-- Map Section -->
      <div class="nav-map-panel shadow-card">
        <NeshanMapWrapper
          ref="wrapperRef"
          height="580px"
          :center="{ latitude: destLat, longitude: destLng }"
          :zoom="13"
          @ready="handleMapReady"
          @map-click="handleMapClick"
          @feature-click="handleFeatureClick"
        >
          <template #overlay-top-right>
            <div class="map-legend-overlay">
              <span class="legend-item">
                <span class="legend-dot is-origin" />
                <span>مبدأ حرکت</span>
              </span>
              <span class="legend-item">
                <span class="legend-dot is-dest" />
                <span>مقصد ({{ unitName }})</span>
              </span>
              <span v-if="activeRoute" class="legend-item is-summary">
                <Navigation class="icon-xxs" />
                <span>{{ activeRoute.durationText }} · {{ activeRoute.distanceText }}</span>
              </span>
            </div>
          </template>
        </NeshanMapWrapper>
      </div>

      <!-- Turn-by-Turn Instructions Panel -->
      <div class="nav-steps-panel shadow-card" data-testid="turn-by-turn-panel">
        <div class="steps-panel-header">
          <div class="steps-header-title">
            <Navigation class="icon-sm text-primary" />
            <h2>راهنمای گام‌به‌گام مسیر</h2>
          </div>
          <span v-if="activeRoute" class="steps-count-badge">
            {{ fa(activeSteps.length) }} مرحله
          </span>
        </div>

        <div v-if="loadingRoute" class="steps-empty-state">
          <RefreshCw class="icon-md spin-anim text-primary" />
          <p>در حال دریافت بهترین مسیر از سرویس مسیریاب نشان...</p>
        </div>

        <div v-else-if="activeSteps.length === 0" class="steps-empty-state">
          <Compass class="icon-md text-muted" />
          <p>گام‌های مسیریابی برای نمایش وجود ندارد.</p>
        </div>

        <div v-else class="steps-list">
          <button
            v-for="(step, sIdx) in activeSteps"
            :key="sIdx"
            type="button"
            class="step-item"
            :class="{ active: activeStepIndex === sIdx }"
            :data-testid="`route-step-${sIdx}`"
            @click="focusStep(step, sIdx)"
          >
            <div class="step-number">{{ fa(sIdx + 1) }}</div>
            <div class="step-body">
              <div class="step-instruction">{{ step.instruction || step.name || 'ادامه مسیر' }}</div>
              <div class="step-submeta">
                <span v-if="step.name" class="step-street-name">{{ step.name }}</span>
                <span v-if="step.distanceText" class="step-dist-chip">{{ step.distanceText }}</span>
                <span v-if="step.durationText" class="step-time-chip">{{ step.durationText }}</span>
              </div>
            </div>
          </button>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped lang="scss">
.in-app-nav-page {
  display: flex;
  flex-direction: column;
  gap: 1rem;
  max-width: 84rem;
  margin-inline: auto;
  width: 100%;
  padding-bottom: 2rem;
}

.shadow-card {
  background: var(--card, #ffffff);
  border: 1px solid var(--border, #e2e8f0);
  border-radius: 0.9rem;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.05);
}

.nav-header-card {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 1rem;
  padding: 1.1rem 1.35rem;
}

.nav-header-right {
  display: flex;
  align-items: center;
  gap: 0.95rem;
}

.nav-brand-icon {
  width: 46px;
  height: 46px;
  border-radius: 0.75rem;
  background: linear-gradient(135deg, #2563eb, #7c3aed);
  display: flex;
  align-items: center;
  justify-content: center;
  box-shadow: 0 6px 14px rgba(37, 99, 235, 0.28);
  flex-shrink: 0;
}

.nav-title-block {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}

.nav-badge-row {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.45rem;
}

.nav-pill-badge {
  font-size: 0.7rem;
  font-weight: 800;
  color: #7c3aed;
  background: rgba(124, 58, 237, 0.12);
  padding: 0.15rem 0.55rem;
  border-radius: 9999px;
}

.nav-origin-chip {
  display: inline-flex;
  align-items: center;
  gap: 0.25rem;
  font-size: 0.7rem;
  font-weight: 700;
  color: #1d4ed8;
  background: rgba(37, 99, 235, 0.1);
  padding: 0.15rem 0.55rem;
  border-radius: 9999px;
}

.nav-unit-title {
  margin: 0;
  font-size: 1.12rem;
  font-weight: 800;
  color: var(--foreground, #0f172a);
}

.nav-unit-address {
  margin: 0;
  display: flex;
  align-items: center;
  gap: 0.35rem;
  font-size: 0.78rem;
  color: var(--muted-foreground, #64748b);
}

.nav-header-actions {
  display: flex;
  align-items: center;
  gap: 0.65rem;
}

.btn-coords-chip {
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  padding: 0.45rem 0.75rem;
  border-radius: 0.55rem;
  border: 1px solid var(--border, #cbd5e1);
  background: var(--muted, #f8fafc);
  color: var(--muted-foreground, #475569);
  font-size: 0.75rem;
  font-weight: 600;
  cursor: pointer;

  &:hover {
    border-color: #2563eb;
    color: #2563eb;
  }
}

.btn-back {
  display: inline-flex;
  align-items: center;
  gap: 0.4rem;
  padding: 0.5rem 1rem;
  border-radius: 0.6rem;
  border: 1px solid var(--border, #cbd5e1);
  background: var(--card, #ffffff);
  color: var(--foreground, #0f172a);
  font-size: 0.82rem;
  font-weight: 700;
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover {
    background: var(--muted, #f1f5f9);
  }
}

.nav-controls-bar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 0.85rem;
  padding: 0.85rem 1.25rem;
}

.control-group {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.65rem;
}

.origin-info {
  display: flex;
  align-items: center;
  gap: 0.4rem;
  font-size: 0.8rem;
}

.origin-label {
  font-weight: 700;
  color: var(--muted-foreground, #64748b);
}

.origin-address-text {
  font-weight: 700;
  color: var(--foreground, #0f172a);
  max-width: 280px;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.origin-buttons {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.5rem;
}

.ctrl-btn {
  display: inline-flex;
  align-items: center;
  gap: 0.38rem;
  padding: 0.45rem 0.8rem;
  border-radius: 0.55rem;
  border: 1px solid var(--border, #cbd5e1);
  background: var(--card, #ffffff);
  color: var(--foreground, #1e293b);
  font-size: 0.76rem;
  font-weight: 700;
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover:not(:disabled) {
    border-color: #2563eb;
    color: #2563eb;
    background: rgba(37, 99, 235, 0.04);
  }

  &:disabled {
    opacity: 0.6;
    cursor: not-allowed;
  }

  &.is-gps {
    background: rgba(37, 99, 235, 0.08);
    border-color: rgba(37, 99, 235, 0.3);
    color: #1d4ed8;
  }

  &.is-active-pick {
    background: #fef3c7;
    border-color: #f59e0b;
    color: #b45309;
  }
}

.segmented-switch {
  display: inline-flex;
  background: var(--muted, #f1f5f9);
  padding: 0.2rem;
  border-radius: 0.6rem;
  border: 1px solid var(--border, #e2e8f0);
}

.seg-btn {
  display: inline-flex;
  align-items: center;
  gap: 0.3rem;
  padding: 0.32rem 0.7rem;
  border-radius: 0.45rem;
  border: none;
  background: transparent;
  color: var(--muted-foreground, #64748b);
  font-size: 0.75rem;
  font-weight: 700;
  cursor: pointer;
  transition: all 0.15s ease;

  &.active {
    background: var(--card, #ffffff);
    color: #2563eb;
    box-shadow: 0 1px 4px rgba(0, 0, 0, 0.08);
  }
}

.pick-origin-banner {
  display: flex;
  align-items: center;
  gap: 0.6rem;
  padding: 0.7rem 1.1rem;
  border-radius: 0.75rem;
  background: #fffbeb;
  border: 1px solid #fde68a;
  color: #92400e;
  font-size: 0.8rem;
  font-weight: 700;
}

.banner-cancel-btn {
  margin-right: auto;
  padding: 0.25rem 0.65rem;
  border-radius: 0.4rem;
  border: 1px solid #f59e0b;
  background: #ffffff;
  color: #b45309;
  font-size: 0.74rem;
  font-weight: 700;
  cursor: pointer;
}

.route-error-banner {
  display: flex;
  align-items: center;
  gap: 0.6rem;
  padding: 0.75rem 1.1rem;
  border-radius: 0.75rem;
  background: #fef2f2;
  border: 1px solid #fecaca;
  color: #b91c1c;
  font-size: 0.8rem;
  font-weight: 700;
}

.routes-selector-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(240px, 1fr));
  gap: 0.75rem;
}

.route-option-card {
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
  padding: 0.85rem 1.1rem;
  text-align: right;
  cursor: pointer;
  border: 2px solid var(--border, #e2e8f0);
  transition: all 0.18s ease;

  &:hover {
    border-color: #93c5fd;
  }

  &.active {
    border-color: #2563eb;
    background: rgba(37, 99, 235, 0.04);
  }
}

.route-card-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.5rem;
}

.route-title-badge {
  display: inline-flex;
  align-items: center;
  gap: 0.3rem;
  font-size: 0.78rem;
  font-weight: 800;
  color: #1e40af;
}

.route-duration-pill {
  font-size: 0.76rem;
  font-weight: 800;
  color: #15803d;
  background: #dcfce7;
  padding: 0.15rem 0.55rem;
  border-radius: 9999px;
}

.route-summary-name {
  font-size: 0.85rem;
  font-weight: 700;
  color: var(--foreground, #0f172a);
}

.route-meta-row {
  display: flex;
  align-items: center;
  gap: 0.45rem;
  font-size: 0.74rem;
  color: var(--muted-foreground, #64748b);
}

.nav-workspace-grid {
  display: grid;
  grid-template-columns: minmax(0, 1.85fr) minmax(300px, 1fr);
  gap: 1rem;
  align-items: start;

  @media (max-width: 1024px) {
    grid-template-columns: 1fr;
  }
}

.nav-map-panel {
  padding: 0.65rem;
  overflow: hidden;
}

.map-legend-overlay {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.6rem;
  background: rgba(255, 255, 255, 0.94);
  backdrop-filter: blur(8px);
  border: 1px solid rgba(226, 232, 240, 0.9);
  border-radius: 0.65rem;
  padding: 0.4rem 0.7rem;
  box-shadow: 0 4px 12px rgba(15, 23, 42, 0.1);
  font-size: 0.73rem;
  font-weight: 700;
  color: #1e293b;
}

.legend-item {
  display: inline-flex;
  align-items: center;
  gap: 0.3rem;

  &.is-summary {
    color: #1d4ed8;
    padding-right: 0.45rem;
    border-right: 1px solid #cbd5e1;
  }
}

.legend-dot {
  width: 10px;
  height: 10px;
  border-radius: 9999px;
  display: inline-block;

  &.is-origin {
    background: #2563eb;
  }

  &.is-dest {
    background: #16a34a;
  }
}

.nav-steps-panel {
  display: flex;
  flex-direction: column;
  max-height: 596px;
  overflow: hidden;
}

.steps-panel-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0.9rem 1.1rem;
  border-bottom: 1px solid var(--border, #e2e8f0);
}

.steps-header-title {
  display: flex;
  align-items: center;
  gap: 0.45rem;

  h2 {
    margin: 0;
    font-size: 0.92rem;
    font-weight: 800;
    color: var(--foreground, #0f172a);
  }
}

.steps-count-badge {
  font-size: 0.72rem;
  font-weight: 700;
  color: #2563eb;
  background: rgba(37, 99, 235, 0.1);
  padding: 0.15rem 0.55rem;
  border-radius: 9999px;
}

.steps-empty-state {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 0.6rem;
  padding: 2.5rem 1.25rem;
  text-align: center;
  color: var(--muted-foreground, #64748b);
  font-size: 0.82rem;
}

.steps-list {
  display: flex;
  flex-direction: column;
  overflow-y: auto;
  padding: 0.5rem;
  gap: 0.35rem;
}

.step-item {
  display: flex;
  align-items: flex-start;
  gap: 0.7rem;
  width: 100%;
  padding: 0.65rem 0.75rem;
  border-radius: 0.65rem;
  border: 1px solid transparent;
  background: transparent;
  text-align: right;
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover {
    background: var(--muted, #f8fafc);
    border-color: var(--border, #e2e8f0);
  }

  &.active {
    background: rgba(37, 99, 235, 0.07);
    border-color: #93c5fd;
  }
}

.step-number {
  width: 24px;
  height: 24px;
  border-radius: 9999px;
  background: rgba(37, 99, 235, 0.12);
  color: #1d4ed8;
  font-size: 0.72rem;
  font-weight: 800;
  display: flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
  margin-top: 0.1rem;
}

.step-body {
  flex: 1;
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}

.step-instruction {
  font-size: 0.8rem;
  font-weight: 700;
  color: var(--foreground, #0f172a);
  line-height: 1.45;
}

.step-submeta {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.35rem;
  font-size: 0.7rem;
}

.step-street-name {
  color: #2563eb;
  font-weight: 700;
}

.step-dist-chip {
  background: var(--muted, #f1f5f9);
  color: var(--muted-foreground, #475569);
  padding: 0.08rem 0.4rem;
  border-radius: 0.35rem;
  font-weight: 600;
}

.step-time-chip {
  color: var(--muted-foreground, #64748b);
}

.spin-anim {
  animation: nav-spin 1s linear infinite;
}

@keyframes nav-spin {
  from {
    transform: rotate(0deg);
  }
  to {
    transform: rotate(360deg);
  }
}
</style>
