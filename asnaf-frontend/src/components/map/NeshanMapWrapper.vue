<script setup lang="ts">
import { ref, shallowRef, computed, watch, onMounted, onBeforeUnmount, nextTick } from 'vue';
import { useQuasar } from 'quasar';
import NeshanMap from '@neshan-maps-platform/vue3-openlayers';
import '@neshan-maps-platform/vue3-openlayers/dist/style.css';
import type OlMap from '@neshan-maps-platform/ol/Map';
import type MapBrowserEvent from '@neshan-maps-platform/ol/MapBrowserEvent';
import type { FeatureLike } from '@neshan-maps-platform/ol/Feature';
import Overlay from '@neshan-maps-platform/ol/Overlay';
import { X } from 'lucide-vue-next';
import { neshanApi } from 'src/api/neshanApi';
import { AHVAZ_CENTER, AHVAZ_DEFAULT_ZOOM } from 'src/utils/ahvazNeighborhoods';
import { flyToLatLng, resetAhvazView, toOlCoord } from './olHelpers';

export interface NeshanMapCenter {
  latitude: number;
  longitude: number;
}

interface Props {
  readonly center?: NeshanMapCenter;
  readonly zoom?: number;
  readonly height?: string;
  readonly minHeight?: string;
  readonly poi?: boolean;
  readonly traffic?: boolean;
  readonly hideLayers?: boolean;
  readonly hideSearchContainer?: boolean;
  readonly reverseOnClick?: boolean;
  readonly cluster?: boolean;
}

const props = withDefaults(defineProps<Props>(), {
  center: () => ({ latitude: AHVAZ_CENTER[0], longitude: AHVAZ_CENTER[1] }),
  zoom: AHVAZ_DEFAULT_ZOOM,
  height: '500px',
  minHeight: '320px',
  poi: true,
  traffic: false,
  hideLayers: true,
  hideSearchContainer: true,
  reverseOnClick: false,
  cluster: false,
});

const emit = defineEmits<{
  (e: 'ready', map: OlMap): void;
  (e: 'map-click', event: MapBrowserEvent<UIEvent>): void;
  (e: 'feature-click', info: { feature: FeatureLike; event: MapBrowserEvent<UIEvent> }): void;
  (e: 'feature-hover', info: { feature: FeatureLike | null; event: MapBrowserEvent<UIEvent> }): void;
}>();

const $q = useQuasar();
const neshanMapKey = import.meta.env.VITE_NESHAN_MAP_KEY || import.meta.env.QCLI_NESHAN_MAP_KEY || '';
const neshanRef = ref<InstanceType<typeof NeshanMap> | null>(null);
const wrapperEl = ref<HTMLDivElement | null>(null);
const popupEl = ref<HTMLDivElement | null>(null);
const olMap = shallowRef<OlMap | null>(null);
const isContainerReady = ref(false);

const popupVisible = ref(false);
const popupHtml = ref('');
const tooltipVisible = ref(false);
const tooltipHtml = ref('');
const tooltipStyle = ref<{ top: string; left: string }>({ top: '0px', left: '0px' });

let popupOverlay: Overlay | null = null;
let resizeObserver: ResizeObserver | null = null;

const activeMapType = computed(() => ($q.dark.isActive ? 'standard-night' : 'neshan'));
const availableMapTypes = ['neshan', 'dreamy', 'standard-night'];

function attachAuthenticatedApi(): void {
  const stateObj = neshanRef.value?.state as { api?: unknown } | undefined;
  if (stateObj) {
    stateObj.api = neshanApi.createAuthenticatedOlApi();
  }
}

watch(
  () => neshanRef.value?.state,
  () => {
    attachAuthenticatedApi();
  },
  { immediate: true },
);

watch(
  () => $q.dark.isActive,
  (isDark) => {
    const ext = olMap.value as unknown as { setMapType?: (mapType: string) => void } | null;
    if (ext && typeof ext.setMapType === 'function') {
      ext.setMapType(isDark ? 'standard-night' : 'neshan');
    }
  },
);

function showPopup(lat: number, lng: number, html: string): void {
  popupHtml.value = html;
  popupVisible.value = true;
  if (popupOverlay) {
    popupOverlay.setPosition(toOlCoord(lat, lng));
  }
}

function hidePopup(): void {
  popupVisible.value = false;
  popupHtml.value = '';
  if (popupOverlay) {
    popupOverlay.setPosition(undefined);
  }
}

function showTooltip(pixel: number[], html: string): void {
  tooltipHtml.value = html;
  tooltipVisible.value = true;
  tooltipStyle.value = {
    left: `${Math.max(12, pixel[0] ?? 0)}px`,
    top: `${Math.max(12, (pixel[1] ?? 0) - 14)}px`,
  };
}

function hideTooltip(): void {
  tooltipVisible.value = false;
  tooltipHtml.value = '';
}

function safeUpdateSize(targetMap?: OlMap | null): void {
  const map = targetMap ?? olMap.value;
  const el = wrapperEl.value;
  if (!map || !el) return;
  const rect = el.getBoundingClientRect();
  if (rect.width <= 0 || rect.height <= 0) return;
  map.updateSize();
}

function handleOnInit(map: OlMap): void {
  olMap.value = map;
  attachAuthenticatedApi();

  // The Neshan SDK registers its own click/pointermove handlers that run hit
  // detection over every layer (including ours). A feature/layer in a
  // transient state (e.g. removed while rendering) can make OpenLayers throw
  // "Cannot read properties of null (reading 'get')". Make hit detection safe
  // so one bad feature never breaks the map's event handlers.
  const originalForEachFeatureAtPixel = map.forEachFeatureAtPixel.bind(map);
  map.forEachFeatureAtPixel = ((...args: Parameters<OlMap['forEachFeatureAtPixel']>) => {
    try {
      return originalForEachFeatureAtPixel(...args);
    } catch (err) {
      if (import.meta.env.DEV) console.warn('[NeshanMap] hit detection failed', err);
      return undefined;
    }
  }) as OlMap['forEachFeatureAtPixel'];

  // Pick the top-most feature layer by layer (highest zIndex first). Each layer is
  // probed in isolation so (a) polygons never shadow markers drawn above them and
  // (b) an error thrown while hit-testing one layer cannot hide hits on others.
  const pickFeature = (pixel: number[], hitTolerance: number): FeatureLike | null => {
    const layers = map
      .getAllLayers()
      .map((layer, index) => ({ layer, index, z: layer.getZIndex() ?? 0 }))
      .sort((a, b) => b.z - a.z || b.index - a.index);
    for (const { layer } of layers) {
      let found: FeatureLike | null = null;
      try {
        originalForEachFeatureAtPixel(
          pixel,
          (feat: FeatureLike) => {
            found = feat;
            return true;
          },
          { hitTolerance, layerFilter: (l: unknown) => l === layer },
        );
      } catch {
        found = null;
      }
      if (found) return found;
    }
    return null;
  };

  const ext = map as unknown as { setMapType?: (mapType: string) => void };
  if (typeof ext.setMapType === 'function') {
    ext.setMapType($q.dark.isActive ? 'standard-night' : 'neshan');
  }

  if (popupEl.value) {
    popupOverlay = new Overlay({
      element: popupEl.value,
      positioning: 'bottom-center',
      offset: [0, -14],
      stopEvent: true,
      autoPan: {
        animation: { duration: 250 },
      },
    });
    map.addOverlay(popupOverlay);
  }

  map.on('singleclick', (evt) => {
    const event = evt as MapBrowserEvent<UIEvent>;
    const topFeature = pickFeature(event.pixel, 6);

    if (topFeature) {
      emit('feature-click', { feature: topFeature, event });
    } else {
      hidePopup();
    }
    emit('map-click', event);
  });

  map.on('pointermove', (evt) => {
    const event = evt as MapBrowserEvent<UIEvent>;
    if (event.dragging) {
      hideTooltip();
      return;
    }

    const hoveredFeature = pickFeature(event.pixel, 4);

    const target = map.getTargetElement();
    if (target) {
      target.style.cursor = hoveredFeature ? 'pointer' : '';
    }
    emit('feature-hover', { feature: hoveredFeature, event });
  });

  void nextTick(() => {
    const sdkState = neshanRef.value?.state as
      | { overlay?: Overlay | null; persistentOverlay?: Overlay | null }
      | undefined;
    if (sdkState?.overlay) {
      map.removeOverlay(sdkState.overlay);
      sdkState.overlay = null;
    }
    if (sdkState?.persistentOverlay) {
      map.removeOverlay(sdkState.persistentOverlay);
      sdkState.persistentOverlay = null;
    }
    safeUpdateSize(map);
  });

  emit('ready', map);
}

function zoomIn(): void {
  const view = olMap.value?.getView();
  if (!view) return;
  const currentZoom = view.getZoom() ?? AHVAZ_DEFAULT_ZOOM;
  view.animate({ zoom: currentZoom + 1, duration: 200 });
}

function zoomOut(): void {
  const view = olMap.value?.getView();
  if (!view) return;
  const currentZoom = view.getZoom() ?? AHVAZ_DEFAULT_ZOOM;
  view.animate({ zoom: currentZoom - 1, duration: 200 });
}

function resetView(): void {
  if (olMap.value) {
    resetAhvazView(olMap.value);
  }
}

function flyTo(lat: number, lng: number, zoom = 15): void {
  if (olMap.value) {
    flyToLatLng(olMap.value, lat, lng, zoom);
  }
}

function checkContainerSize(): boolean {
  const el = wrapperEl.value;
  if (!el) return false;
  const rect = el.getBoundingClientRect();
  if (rect.width > 0 && rect.height > 0) {
    if (!isContainerReady.value) {
      isContainerReady.value = true;
    }
    return true;
  }
  return false;
}

onMounted(() => {
  checkContainerSize();
  if (wrapperEl.value) {
    resizeObserver = new ResizeObserver(() => {
      if (checkContainerSize()) {
        safeUpdateSize();
      }
    });
    resizeObserver.observe(wrapperEl.value);
  }
});

onBeforeUnmount(() => {
  if (resizeObserver) {
    resizeObserver.disconnect();
    resizeObserver = null;
  }
  if (popupOverlay && olMap.value) {
    olMap.value.removeOverlay(popupOverlay);
    popupOverlay = null;
  }
});

defineExpose({
  olMap,
  resetView,
  flyTo,
  zoomIn,
  zoomOut,
  showPopup,
  hidePopup,
  showTooltip,
  hideTooltip,
});
</script>

<template>
  <div
    ref="wrapperEl"
    class="neshan-map-wrapper"
    :style="{ height: props.height, minHeight: props.minHeight }"
    dir="rtl"
  >
    <div v-if="!neshanMapKey" class="neshan-missing-key">
      کلید نقشه نشان (<code>VITE_NESHAN_MAP_KEY</code>) در تنظیمات محیطی پیکربندی نشده است.
    </div>

    <NeshanMap
      v-else-if="isContainerReady"
      ref="neshanRef"
      :map-key="neshanMapKey"
      reverse-url="/api/v1/neshan/reverse"
      search-url="/api/v1/neshan/search"
      :center="props.center"
      :zoom="props.zoom"
      :default-type="activeMapType"
      :map-types="availableMapTypes"
      :poi="props.poi"
      :traffic="props.traffic"
      :hide-layers="props.hideLayers"
      :hide-search-container="props.hideSearchContainer"
      :reverse-on-click="props.reverseOnClick"
      :cluster="props.cluster"
      :popup-on-marker-hover="false"
      :popup-on-result-hover="false"
      class="neshan-canvas"
      @on-init="handleOnInit"
    />

    <!-- Hover Tooltip -->
    <div
      v-show="tooltipVisible"
      class="neshan-hover-tooltip"
      :style="tooltipStyle"
      v-html="tooltipHtml"
    />

    <!-- Click Popup Overlay -->
    <div ref="popupEl" v-show="popupVisible" class="neshan-popup-card" dir="rtl">
      <button
        type="button"
        class="neshan-popup-close"
        @click.stop="hidePopup"
        aria-label="بستن"
      >
        <X class="popup-close-icon" />
      </button>
      <div class="neshan-popup-body" v-html="popupHtml" />
    </div>
  </div>
</template>

<style scoped lang="scss">
.neshan-map-wrapper {
  position: relative;
  width: 100%;
  overflow: hidden;
  background-color: var(--muted, #f1f5f9);
}

.neshan-canvas {
  width: 100%;
  height: 100%;
  display: block;
}

.neshan-missing-key {
  display: flex;
  align-items: center;
  justify-content: center;
  height: 100%;
  padding: 1.5rem;
  color: var(--destructive, #dc2626);
  font-size: 0.875rem;
  font-weight: 600;
  text-align: center;
}

.neshan-hover-tooltip {
  position: absolute;
  z-index: 25;
  transform: translate(-50%, -100%);
  pointer-events: none;
  background: var(--card, #ffffff);
  color: var(--foreground, #0f172a);
  border: 1px solid var(--border, #e2e8f0);
  border-radius: 0.65rem;
  padding: 0.4rem 0.65rem;
  font-size: 0.75rem;
  box-shadow: 0 6px 18px rgba(15, 23, 42, 0.16);
  max-width: 240px;
  white-space: normal;
}

.neshan-popup-card {
  position: relative;
  min-width: 200px;
  max-width: 280px;
  background: var(--card, #ffffff);
  color: var(--foreground, #0f172a);
  border: 1px solid var(--border, #e2e8f0);
  border-radius: 0.75rem;
  padding: 0.65rem 0.75rem 0.65rem 1.75rem;
  box-shadow: 0 10px 25px rgba(15, 23, 42, 0.22);
  font-size: 0.78rem;
  line-height: 1.45;
}

.neshan-popup-close {
  position: absolute;
  top: 0.4rem;
  left: 0.4rem;
  width: 1.35rem;
  height: 1.35rem;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  border: none;
  border-radius: 9999px;
  background: var(--muted, #f1f5f9);
  color: var(--muted-foreground, #64748b);
  cursor: pointer;

  &:hover {
    background: var(--destructive-bg, #fee2e2);
    color: var(--destructive, #dc2626);
  }
}

.popup-close-icon {
  width: 0.8rem;
  height: 0.8rem;
}

:deep(.map) {
  width: 100%;
  height: 100%;
}

:deep(.ol-viewport) {
  touch-action: pan-x pan-y;
}

:deep(.map-popup-container),
:deep(.neshan-map-types),
:deep(.pointer.tile),
:deep([class*="tile"]),
:deep(.justify-between.d-flex) {
  display: none !important;
}
</style>
