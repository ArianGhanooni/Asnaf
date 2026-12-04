<script setup lang="ts">
import { ref, watch, onMounted, onBeforeUnmount, computed } from 'vue';
import { useQuasar } from 'quasar';
import Collection from '@neshan-maps-platform/ol/Collection';
import Feature from '@neshan-maps-platform/ol/Feature';
import type OlMap from '@neshan-maps-platform/ol/Map';
import type MapBrowserEvent from '@neshan-maps-platform/ol/MapBrowserEvent';
import Point from '@neshan-maps-platform/ol/geom/Point';
import Translate from '@neshan-maps-platform/ol/interaction/Translate';
import VectorLayer from '@neshan-maps-platform/ol/layer/Vector';
import VectorSource from '@neshan-maps-platform/ol/source/Vector';
import Icon from '@neshan-maps-platform/ol/style/Icon';
import Style from '@neshan-maps-platform/ol/style/Style';
import { MapPin, Crosshair, Search, Plus, Minus, Loader2, X } from 'lucide-vue-next';
import NeshanMapWrapper from './NeshanMapWrapper.vue';
import { flyToLatLng, fromOlCoord, toOlCoord } from './olHelpers';
import { neshanApi, type NeshanSearchItemDTO } from 'src/api/neshanApi';
import {
  AHVAZ_CENTER,
  ahvazNeighborhoods,
  findNeighborhoodByCoords,
  isInAhvazBounds,
  isValidCoordinate,
  matchNeighborhoodByName,
} from 'src/utils/ahvazNeighborhoods';
import { cleanPersianText } from 'src/utils/sharedValidators';
import { requestCurrentBrowserPosition } from 'src/utils/browserGeolocation';

export interface LocationPickerSelection {
  latLng: [number, number];
  formattedAddress?: string | undefined;
  neighborhood?: string | undefined;
  neighborhoodConstantId?: string | undefined;
  region?: string | undefined;
  regionConstantId?: string | undefined;
  municipalityZone?: string | undefined;
  x: number;
  y: number;
}

interface Props {
  readonly latLng?: [number, number];
  readonly neighborhood?: string | undefined;
  readonly height?: string | undefined;
  readonly showTopGpsButton?: boolean;
}

const props = withDefaults(defineProps<Props>(), {
  latLng: () => [...AHVAZ_CENTER] as [number, number],
  neighborhood: undefined,
  height: '300px',
  showTopGpsButton: true,
});

const emit = defineEmits<{
  (e: 'update:latLng', coords: [number, number]): void;
  (e: 'location-selected', info: LocationPickerSelection): void;
  (e: 'gps-captured', coords: [number, number]): void;
}>();

const $q = useQuasar();

const PIN_SVG_URI = `data:image/svg+xml;utf8,${encodeURIComponent(
  '<svg width="32" height="42" viewBox="0 0 32 42" fill="none" xmlns="http://www.w3.org/2000/svg"><path d="M16 1C7.71573 1 1 7.71573 1 16C1 26.2 14.5 38.6 15.4 39.5C15.7 39.8 16.3 39.8 16.6 39.5C17.5 38.6 31 26.2 31 16C31 7.71573 24.2843 1 16 1Z" fill="#ef4444" stroke="#ffffff" stroke-width="2"/><circle cx="16" cy="15" r="5.5" fill="#ffffff"/><circle cx="16" cy="15" r="2.8" fill="#dc2626"/></svg>',
)}`;

const wrapperRef = ref<InstanceType<typeof NeshanMapWrapper> | null>(null);
const searchWrapRef = ref<HTMLDivElement | null>(null);
const currentCoords = ref<[number, number]>([
  isValidCoordinate(props.latLng[0], props.latLng[1]) ? props.latLng[0] : AHVAZ_CENTER[0],
  isValidCoordinate(props.latLng[0], props.latLng[1]) ? props.latLng[1] : AHVAZ_CENTER[1],
]);

const detectedNeighborhood = ref<string>(props.neighborhood || '');
const detectedAddress = ref<string>('');
const isLocating = ref(false);
const isReversing = ref(false);
const searchTerm = ref('');
const isSearching = ref(false);
const searchResults = ref<NeshanSearchItemDTO[]>([]);
const showResults = ref(false);
let suppressNextWatchSearch = false;
let searchDebounceTimer: ReturnType<typeof setTimeout> | null = null;

const mapCenter = computed(() => ({
  latitude: currentCoords.value[0],
  longitude: currentCoords.value[1],
}));

let mapInstance: OlMap | null = null;
let pinLayer: VectorLayer<VectorSource<Point>> | null = null;
let pinFeature: Feature<Point> | null = null;
let translateInteraction: Translate | null = null;
let reverseAbortController: AbortController | null = null;
let searchAbortController: AbortController | null = null;

function calculateNormalizedXY(lat: number, lng: number): { x: number; y: number } {
  const x = Math.round(Math.min(95, Math.max(5, ((lng - 48.56) / 0.24) * 100)));
  const y = Math.round(Math.min(95, Math.max(5, ((lat - 31.24) / 0.17) * 100)));
  return { x, y };
}

async function resolveReverseGeocode(lat: number, lng: number): Promise<void> {
  if (reverseAbortController) {
    reverseAbortController.abort();
  }
  reverseAbortController = new AbortController();
  const signal = reverseAbortController.signal;

  isReversing.value = true;
  const fallbackNeigh = findNeighborhoodByCoords(lat, lng);
  let neighborhoodName = fallbackNeigh?.name;
  let neighborhoodConstantId = fallbackNeigh?.constantId;
  let region = fallbackNeigh?.region;
  const regionConstantId = fallbackNeigh?.regionConstantId;
  let formattedAddress: string | undefined;
  let municipalityZone: string | undefined;

  try {
    const rev = await neshanApi.reverse(lat, lng, signal);
    if (signal.aborted) return;

    if (rev?.formattedAddress) {
      formattedAddress = rev.formattedAddress;
      detectedAddress.value = rev.formattedAddress;
    }
    if (rev?.municipalityZone) {
      municipalityZone = rev.municipalityZone;
      region = rev.municipalityZone;
    }

    const matchedByApi =
      matchNeighborhoodByName(rev?.matchedConstantNeighborhoodId) ||
      matchNeighborhoodByName(rev?.neighbourhood) ||
      matchNeighborhoodByName(rev?.formattedAddress);

    if (matchedByApi) {
      neighborhoodName = matchedByApi.name;
      neighborhoodConstantId = matchedByApi.constantId;
      if (!municipalityZone) region = matchedByApi.region;
    } else if (rev?.matchedConstantNeighborhoodId) {
      neighborhoodConstantId = rev.matchedConstantNeighborhoodId;
      neighborhoodName = rev.neighbourhood || neighborhoodName;
    } else if (rev?.neighbourhood) {
      neighborhoodName = rev.neighbourhood;
    }
  } catch {
    // Fallback cleanly to geometric match in case network/proxy is temporarily unavailable
  } finally {
    if (!signal.aborted) {
      isReversing.value = false;
    }
  }

  if (signal.aborted) return;

  if (neighborhoodName) {
    detectedNeighborhood.value = neighborhoodName;
  }

  const { x, y } = calculateNormalizedXY(lat, lng);
  emit('location-selected', {
    latLng: [lat, lng],
    formattedAddress,
    neighborhood: neighborhoodName,
    neighborhoodConstantId,
    region,
    regionConstantId,
    municipalityZone,
    x,
    y,
  });
}

function updatePinAndNotify(lat: number, lng: number, shouldFly = false): void {
  const roundedLat = Number(lat.toFixed(6));
  const roundedLng = Number(lng.toFixed(6));
  currentCoords.value = [roundedLat, roundedLng];

  if (pinFeature) {
    pinFeature.getGeometry()?.setCoordinates(toOlCoord(roundedLat, roundedLng));
  }
  if (shouldFly && mapInstance) {
    flyToLatLng(mapInstance, roundedLat, roundedLng, 16);
  }

  emit('update:latLng', [roundedLat, roundedLng]);
  void resolveReverseGeocode(roundedLat, roundedLng);
}

function handleMapReady(map: OlMap): void {
  mapInstance = map;

  pinFeature = new Feature({
    geometry: new Point(toOlCoord(currentCoords.value[0], currentCoords.value[1])),
  });

  pinFeature.setStyle(
    new Style({
      image: new Icon({
        src: PIN_SVG_URI,
        anchor: [0.5, 1],
        scale: 1,
      }),
    }),
  );

  const source = new VectorSource<Point>({
    features: [pinFeature],
  });

  pinLayer = new VectorLayer({
    source,
    zIndex: 50,
  });
  map.addLayer(pinLayer);

  translateInteraction = new Translate({
    features: new Collection([pinFeature]),
  });
  translateInteraction.on('translateend', (evt) => {
    const geom = evt.features.item(0)?.getGeometry();
    if (!geom) return;
    const coord = (geom as Point).getCoordinates();
    const [lat, lng] = fromOlCoord(coord);
    updatePinAndNotify(lat, lng, false);
  });
  map.addInteraction(translateInteraction);
}

function handleMapClick(event: MapBrowserEvent<UIEvent>): void {
  showResults.value = false;
  const [lat, lng] = fromOlCoord(event.coordinate);
  updatePinAndNotify(lat, lng, false);
}

function searchLocalAhvazNeighborhoods(term: string): NeshanSearchItemDTO[] {
  const cleanTerm = cleanPersianText(term).toLowerCase();
  if (!cleanTerm) return [];

  return ahvazNeighborhoods
    .filter((n) => {
      const fields = [n.name, n.region, n.description, ...n.aliases];
      return fields.some((f) => cleanPersianText(f).toLowerCase().includes(cleanTerm));
    })
    .slice(0, 6)
    .map((n) => ({
      title: `${n.name} (${n.region})`,
      address: n.description || `اهواز، ${n.region}، ${n.name}`,
      neighbourhood: n.name,
      region: n.region,
      category: 'neighborhood',
      type: 'neighborhood',
      latitude: n.center[0],
      longitude: n.center[1],
    }));
}

async function runSearch(): Promise<void> {
  const term = searchTerm.value.trim();
  if (!term) {
    searchResults.value = [];
    showResults.value = false;
    return;
  }

  if (searchAbortController) {
    searchAbortController.abort();
  }
  searchAbortController = new AbortController();

  const localMatches = searchLocalAhvazNeighborhoods(term);
  isSearching.value = true;
  try {
    const res = await neshanApi.search(
      term,
      currentCoords.value[0],
      currentCoords.value[1],
      searchAbortController.signal,
    );
    const remoteItems = (res.items || []).filter((item) =>
      isValidCoordinate(item.latitude, item.longitude),
    );
    const seenKeys = new Set(
      remoteItems.map((i) => `${(i.title || '').trim()}|${i.latitude.toFixed(4)}|${i.longitude.toFixed(4)}`),
    );
    const merged = [
      ...remoteItems,
      ...localMatches.filter(
        (m) => !seenKeys.has(`${(m.title || '').trim()}|${m.latitude.toFixed(4)}|${m.longitude.toFixed(4)}`),
      ),
    ];
    searchResults.value = merged;
    showResults.value = true;
  } catch (err) {
    if ((err as { name?: string })?.name === 'CanceledError' || searchAbortController.signal.aborted) {
      return;
    }
    searchResults.value = localMatches;
    showResults.value = true;
  } finally {
    isSearching.value = false;
  }
}

function clearSearch(): void {
  if (searchDebounceTimer) {
    clearTimeout(searchDebounceTimer);
    searchDebounceTimer = null;
  }
  searchTerm.value = '';
  searchResults.value = [];
  showResults.value = false;
}

function pickSearchResult(item: NeshanSearchItemDTO): void {
  suppressNextWatchSearch = true;
  searchTerm.value = item.title || item.address || searchTerm.value;
  showResults.value = false;
  if (!isValidCoordinate(item.latitude, item.longitude)) return;
  if (item.address) detectedAddress.value = item.address;
  if (item.neighbourhood) detectedNeighborhood.value = item.neighbourhood;
  updatePinAndNotify(item.latitude, item.longitude, true);
}

function handleDocumentClickOutside(evt: MouseEvent): void {
  if (searchWrapRef.value && !searchWrapRef.value.contains(evt.target as Node)) {
    showResults.value = false;
  }
}

watch(searchTerm, (val) => {
  if (suppressNextWatchSearch) {
    suppressNextWatchSearch = false;
    return;
  }
  if (searchDebounceTimer) {
    clearTimeout(searchDebounceTimer);
    searchDebounceTimer = null;
  }
  const trimmed = val.trim();
  if (!trimmed) {
    searchResults.value = [];
    showResults.value = false;
    return;
  }
  if (trimmed.length < 2) {
    return;
  }
  searchDebounceTimer = setTimeout(() => {
    void runSearch();
  }, 350);
});

onMounted(() => {
  document.addEventListener('click', handleDocumentClickOutside);
});

function setLocationFromGps(lat: number, lng: number): void {
  if (!isValidCoordinate(lat, lng)) return;
  updatePinAndNotify(lat, lng, true);
}

function locateDeviceGps(): void {
  if (isLocating.value) return;
  isLocating.value = true;

  requestCurrentBrowserPosition({
    onSuccess: (pos) => {
      isLocating.value = false;
      if (isInAhvazBounds(pos.latitude, pos.longitude) || isValidCoordinate(pos.latitude, pos.longitude)) {
        updatePinAndNotify(pos.latitude, pos.longitude, true);
        emit('gps-captured', [pos.latitude, pos.longitude]);
        $q.notify({
          type: 'positive',
          message: 'موقعیت فعلی شما با موفقیت روی نقشه ثبت شد.',
          position: 'top',
          timeout: 2500,
        });
      }
    },
    onError: (err) => {
      isLocating.value = false;
      $q.notify({
        type: err.code === 'permission_denied' || err.code === 'insecure_context' ? 'warning' : 'negative',
        message: err.message,
        ...(err.caption ? { caption: err.caption } : {}),
        position: 'top',
        timeout: 5500,
      });
    },
  });
}

defineExpose({
  setLocationFromGps,
  locateDeviceGps,
});

watch(
  () => props.latLng,
  ([newLat, newLng]) => {
    if (!isValidCoordinate(newLat, newLng)) return;
    if (
      Math.abs(newLat - currentCoords.value[0]) > 0.0001 ||
      Math.abs(newLng - currentCoords.value[1]) > 0.0001
    ) {
      const roundedLat = Number(newLat.toFixed(6));
      const roundedLng = Number(newLng.toFixed(6));
      currentCoords.value = [roundedLat, roundedLng];
      if (pinFeature) {
        pinFeature.getGeometry()?.setCoordinates(toOlCoord(roundedLat, roundedLng));
      }
      if (mapInstance) {
        flyToLatLng(mapInstance, roundedLat, roundedLng, 16);
      }
      void resolveReverseGeocode(roundedLat, roundedLng);
    }
  },
);

onBeforeUnmount(() => {
  document.removeEventListener('click', handleDocumentClickOutside);
  if (searchDebounceTimer) {
    clearTimeout(searchDebounceTimer);
  }
  reverseAbortController?.abort();
  searchAbortController?.abort();
  if (mapInstance && translateInteraction) {
    mapInstance.removeInteraction(translateInteraction);
  }
  if (mapInstance && pinLayer) {
    mapInstance.removeLayer(pinLayer);
  }
  translateInteraction = null;
  pinLayer = null;
  pinFeature = null;
  mapInstance = null;
});
</script>

<template>
  <div class="neshan-location-picker" dir="rtl" data-testid="neshan-location-picker">
    <!-- Top bar: detected info + GPS button -->
    <div class="picker-top-bar">
      <div class="coords-display">
        <MapPin class="icon-xs text-primary" />
        <span class="lbl">موقعیت انتخابی:</span>
        <span v-if="detectedNeighborhood" class="neigh-pill">
          محله: <strong>{{ detectedNeighborhood }}</strong>
        </span>
        <span v-if="isReversing" class="reversing-badge">
          <Loader2 class="icon-xxs spin" />
          در حال استعلام آدرس...
        </span>
      </div>

      <button
        v-if="props.showTopGpsButton"
        type="button"
        class="tool-btn"
        :disabled="isLocating"
        data-testid="picker-gps-btn"
        title="دریافت موقعیت فعلی با GPS"
        @click="locateDeviceGps"
      >
        <Crosshair class="icon-xs" />
        <span>{{ isLocating ? 'در حال مکان‌یابی...' : 'موقعیت من (GPS)' }}</span>
      </button>
    </div>

    <!-- Authenticated proxy Search input -->
    <div ref="searchWrapRef" class="picker-search-wrap">
      <div class="search-row">
        <Search class="search-icon" />
        <input
          v-model="searchTerm"
          type="text"
          class="search-input"
          placeholder="جستجوی خیابان، محله یا نام مکان در اهواز..."
          data-testid="picker-search-input"
          @focus="searchResults.length > 0 && (showResults = true)"
          @keydown.enter.prevent="runSearch"
        />
        <button
          v-if="searchTerm"
          type="button"
          class="search-clear-btn"
          aria-label="پاک کردن جستجو"
          data-testid="picker-search-clear-btn"
          @click="clearSearch"
        >
          <X class="icon-xs" />
        </button>
        <button
          type="button"
          class="search-submit-btn"
          :disabled="isSearching"
          data-testid="picker-search-btn"
          @click="runSearch"
        >
          {{ isSearching ? '...' : 'جستجو' }}
        </button>
      </div>

      <div v-if="showResults" class="search-results-dropdown" data-testid="picker-search-results">
        <button
          v-for="(item, idx) in searchResults"
          :key="`${item.latitude}-${item.longitude}-${idx}`"
          type="button"
          class="search-result-item"
          @mousedown.prevent="pickSearchResult(item)"
          @click="pickSearchResult(item)"
        >
          <strong class="res-title">{{ item.title || item.address }}</strong>
          <span v-if="item.address" class="res-addr">{{ item.address }}</span>
        </button>
        <div v-if="searchResults.length === 0" class="search-empty">
          موردی یافت نشد. نقطه را مستقیماً روی نقشه انتخاب کنید.
        </div>
      </div>
    </div>

    <!-- Map frame (NO neighborhood heat polygons) -->
    <div class="map-view-wrapper" :style="{ height: props.height }">
      <NeshanMapWrapper
        ref="wrapperRef"
        :center="mapCenter"
        :zoom="14"
        :height="props.height"
        :min-height="props.height"
        :hide-search-container="true"
        :reverse-on-click="false"
        @ready="handleMapReady"
        @map-click="handleMapClick"
      />

      <div class="custom-zoom-controls">
        <button
          type="button"
          class="zoom-btn"
          title="بزرگ‌نمایی"
          @click="wrapperRef?.zoomIn()"
        >
          <Plus class="icon-xs" />
        </button>
        <button
          type="button"
          class="zoom-btn"
          title="کوچک‌نمایی"
          @click="wrapperRef?.zoomOut()"
        >
          <Minus class="icon-xs" />
        </button>
        <button
          type="button"
          class="zoom-btn gps-btn"
          :class="{ 'is-locating': isLocating }"
          :disabled="isLocating"
          data-testid="picker-map-gps-btn"
          title="نمایش موقعیت فعلی با GPS"
          @click="locateDeviceGps"
        >
          <Loader2 v-if="isLocating" class="icon-xs spin text-primary" />
          <Crosshair v-else class="icon-xs" />
        </button>
      </div>
    </div>

    <div v-if="detectedAddress" class="resolved-address-line" data-testid="picker-reverse-address">
      نشانی استعلام‌شده از نشان: <strong>{{ detectedAddress }}</strong>
    </div>
  </div>
</template>

<style scoped lang="scss">
.neshan-location-picker {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
  width: 100%;
}

.picker-top-bar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 0.5rem;
}

.coords-display {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.4rem;
  font-size: 0.8rem;
  color: var(--foreground);
}

.lbl {
  font-weight: 600;
  color: var(--muted-foreground);
}

.neigh-pill {
  background: var(--muted);
  border: 1px solid var(--border);
  padding: 0.15rem 0.5rem;
  border-radius: var(--radius-sm);
  font-size: 0.775rem;
  color: var(--foreground);

  strong {
    color: var(--primary);
  }
}

.reversing-badge {
  display: inline-flex;
  align-items: center;
  gap: 0.25rem;
  font-size: 0.72rem;
  color: var(--primary);
}

.tool-btn {
  display: inline-flex;
  align-items: center;
  gap: 0.3rem;
  padding: 0.3rem 0.65rem;
  border-radius: var(--radius-sm);
  border: 1px solid var(--border);
  background: var(--card);
  color: var(--foreground);
  font-size: 0.75rem;
  font-weight: 600;
  cursor: pointer;

  &:hover:not(:disabled) {
    background: var(--muted);
    border-color: var(--primary);
    color: var(--primary);
  }

  &:disabled {
    opacity: 0.6;
    cursor: not-allowed;
  }
}

.picker-search-wrap {
  position: relative;
}

.search-row {
  position: relative;
  display: flex;
  align-items: center;
  gap: 0.35rem;
}

.search-icon {
  position: absolute;
  inset-inline-start: 0.65rem;
  width: 0.9rem;
  height: 0.9rem;
  color: var(--muted-foreground);
  pointer-events: none;
}

.search-input {
  flex: 1;
  height: 2.2rem;
  border-radius: var(--radius-md, 0.5rem);
  border: 1px solid var(--border);
  background: var(--card);
  color: var(--foreground);
  padding-inline-start: 2rem;
  padding-inline-end: 0.75rem;
  font-size: 0.8rem;
  outline: none;

  &:focus {
    border-color: var(--primary);
  }
}

.search-clear-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 2rem;
  height: 2.2rem;
  border-radius: var(--radius-md, 0.5rem);
  border: 1px solid var(--border);
  background: var(--card);
  color: var(--muted-foreground);
  cursor: pointer;

  &:hover {
    color: var(--foreground);
    background: var(--muted);
  }
}

.search-submit-btn {
  height: 2.2rem;
  padding-inline: 0.85rem;
  border-radius: var(--radius-md, 0.5rem);
  border: 1px solid var(--primary);
  background: var(--primary);
  color: var(--primary-foreground, #fff);
  font-size: 0.78rem;
  font-weight: 600;
  cursor: pointer;
}

.search-results-dropdown {
  position: absolute;
  top: calc(100% + 4px);
  inset-inline: 0;
  z-index: 1000;
  max-height: 210px;
  overflow-y: auto;
  background: var(--card);
  border: 1px solid var(--border);
  border-radius: var(--radius-md, 0.5rem);
  box-shadow: 0 10px 25px rgba(15, 23, 42, 0.16);
}

.search-result-item {
  width: 100%;
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: 0.15rem;
  padding: 0.55rem 0.75rem;
  border: none;
  border-bottom: 1px solid var(--border);
  background: transparent;
  color: var(--foreground);
  text-align: right;
  cursor: pointer;

  &:hover {
    background: var(--muted);
  }

  .res-title {
    font-size: 0.8rem;
  }

  .res-addr {
    font-size: 0.72rem;
    color: var(--muted-foreground);
  }
}

.search-empty {
  padding: 0.75rem;
  font-size: 0.78rem;
  color: var(--muted-foreground);
  text-align: center;
}

.map-view-wrapper {
  position: relative;
  width: 100%;
  border-radius: var(--radius-lg, 0.75rem);
  overflow: hidden;
  border: 1px solid var(--border);
}

.custom-zoom-controls {
  position: absolute;
  bottom: 2.75rem; /* Safe clearance from Neshan attribution bar and links */
  left: 0.75rem;
  z-index: 20;
  display: flex;
  flex-direction: column;
  border-radius: 0.5rem;
  overflow: hidden;
  background: var(--card);
  border: 1px solid var(--border);
  box-shadow: 0 2px 6px rgba(0, 0, 0, 0.15);
}

.zoom-btn {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 1.95rem;
  height: 1.95rem;
  background: var(--card);
  border: none;
  border-bottom: 1px solid var(--border);
  color: var(--foreground);
  cursor: pointer;
  transition: all 0.15s ease;

  &:last-child {
    border-bottom: none;
  }

  &:hover {
    background: var(--muted);
    color: var(--primary);
  }

  &.gps-btn:hover {
    color: #2563eb;
  }
}

.resolved-address-line {
  font-size: 0.76rem;
  color: var(--muted-foreground);
  background: var(--muted);
  border: 1px solid var(--border);
  border-radius: var(--radius-sm);
  padding: 0.35rem 0.65rem;

  strong {
    color: var(--foreground);
  }
}

.icon-xs {
  width: 0.95rem;
  height: 0.95rem;
}

.icon-xxs {
  width: 0.8rem;
  height: 0.8rem;
}

.spin {
  animation: spin 1s linear infinite;
}

@keyframes spin {
  to {
    transform: rotate(360deg);
  }
}
</style>
