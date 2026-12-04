<script setup lang="ts">
import { ref, computed, watch, onMounted, onBeforeUnmount } from 'vue';
import type Feature from '@neshan-maps-platform/ol/Feature';
import type { FeatureLike } from '@neshan-maps-platform/ol/Feature';
import type OlMap from '@neshan-maps-platform/ol/Map';
import type MapBrowserEvent from '@neshan-maps-platform/ol/MapBrowserEvent';
import type Point from '@neshan-maps-platform/ol/geom/Point';
import type Polygon from '@neshan-maps-platform/ol/geom/Polygon';
import VectorLayer from '@neshan-maps-platform/ol/layer/Vector';
import VectorSource from '@neshan-maps-platform/ol/source/Vector';
import { Layers, RotateCcw, MapPin } from 'lucide-vue-next';
import NeshanMapWrapper from './NeshanMapWrapper.vue';
import {
  createCircleMarkerFeature,
  createNeighborhoodFeature,
  escapeHtml,
  extractRealCoords,
  flyToLatLng,
  resetAhvazView,
  resolveItemNeighborhoodId,
} from './olHelpers';
import {
  getNeighborhoodHeatStyle,
  INSPECTOR_MARKER_COLOR,
  isPointInPolygon,
  isValidCoordinate,
  UNIT_MARKER_COLOR,
  type AhvazNeighborhood,
} from 'src/utils/ahvazNeighborhoods';
import { useZonesStore } from 'src/stores/zones';
import type { InspectorMonitoringDTO } from 'src/api/inspectorsApi';
import { fa } from 'src/utils/fa';

export type MonitoringRecord = any;

interface Props {
  readonly missions?: ReadonlyArray<any>;
  readonly units?: ReadonlyArray<any>;
  readonly inspectors?: ReadonlyArray<InspectorMonitoringDTO>;
  readonly neighborhoods?: ReadonlyArray<AhvazNeighborhood>;
  readonly selectedMissionId?: string | number | null;
  readonly selectedUnitId?: string | number | null;
  readonly selectedInspectorId?: string | null;
  readonly fromDatePersian?: string | null;
  readonly toDatePersian?: string | null;
  readonly height?: string;
  readonly autoFitInspectors?: boolean;
}

const props = withDefaults(defineProps<Props>(), {
  missions: () => [],
  units: () => [],
  inspectors: () => [],
  selectedMissionId: null,
  selectedUnitId: null,
  selectedInspectorId: null,
  fromDatePersian: null,
  toDatePersian: null,
  height: '520px',
  autoFitInspectors: false,
});

const zonesStore = useZonesStore();

onMounted(() => {
  void zonesStore.loadZones();
});

const activeZones = computed<ReadonlyArray<AhvazNeighborhood>>(() => {
  if (props.neighborhoods && props.neighborhoods.length > 0) {
    return props.neighborhoods;
  }
  return zonesStore.monitoringNeighborhoods;
});

const emit = defineEmits<{
  (e: 'select-mission', mission: any): void;
  (e: 'select-unit', unit: any): void;
  (e: 'select-inspector', inspector: any): void;
  (e: 'select-neighborhood', neighborhood: any): void;
}>();

const wrapperRef = ref<InstanceType<typeof NeshanMapWrapper> | null>(null);
const showPolygons = ref(true);
const selectedNeighborhoodFilter = ref<string>('all');

let mapInstance: OlMap | null = null;
let polygonSource: VectorSource<Polygon> | null = null;
let polygonLayer: VectorLayer<VectorSource<Polygon>> | null = null;
let unitSource: VectorSource<Point> | null = null;
let unitLayer: VectorLayer<VectorSource<Point>> | null = null;
let inspectorSource: VectorSource<Point> | null = null;
let inspectorLayer: VectorLayer<VectorSource<Point>> | null = null;

// Heat counts come from active missions (or units if no missions passed, e.g. union-scoped map)
const neighborhoodCounts = computed<Record<string, number>>(() => {
  const counts: Record<string, number> = {};
  for (const n of activeZones.value) {
    counts[n.constantId] = 0;
  }

  const sourceList = props.missions.length > 0 ? props.missions : props.units;
  for (const item of sourceList) {
    const coords = extractRealCoords(item);
    let matchedId: string | null = null;
    if (coords) {
      const containingZone = activeZones.value.find((z) => isPointInPolygon(coords, z.polygon));
      if (containingZone) {
        matchedId = containingZone.constantId;
      }
    }
    if (!matchedId) {
      matchedId = resolveItemNeighborhoodId(item, activeZones.value) ?? null;
    }
    if (matchedId) {
      counts[matchedId] = (counts[matchedId] ?? 0) + 1;
    }
  }
  return counts;
});

const maxHeatCount = computed<number>(() => {
  const values = Object.values(neighborhoodCounts.value);
  return values.length > 0 ? Math.max(...values, 0) : 0;
});

const unitPointsCount = computed<number>(() => {
  return buildUniqueUnitPoints().length;
});

const onlineInspectors = computed<InspectorMonitoringDTO[]>(() => {
  return props.inspectors.filter((ins) => {
    if (ins.isOnline !== true) return false;
    if (
      typeof ins.lastLatitude !== 'number' ||
      typeof ins.lastLongitude !== 'number' ||
      !isValidCoordinate(ins.lastLatitude, ins.lastLongitude)
    ) {
      return false;
    }
    return true;
  });
});

const liveInspectorCount = computed<number>(() => {
  return onlineInspectors.value.length;
});

function formatInspectorLastUpdate(iso?: string | null): string {
  if (!iso) return 'لحظاتی پیش';
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return 'لحظاتی پیش';
  try {
    return new Intl.DateTimeFormat('fa-IR', {
      hour: '2-digit',
      minute: '2-digit',
      second: '2-digit',
      hour12: false,
    }).format(d);
  } catch {
    return 'لحظاتی پیش';
  }
}

function showInspectorPopup(ins: InspectorMonitoringDTO): void {
  if (typeof ins.lastLatitude !== 'number' || typeof ins.lastLongitude !== 'number') return;
  const lastUpdateText = formatInspectorLastUpdate(ins.lastLocationAt);
  wrapperRef.value?.showPopup(
    ins.lastLatitude,
    ins.lastLongitude,
    `<div style="display:flex;align-items:center;gap:6px;margin-bottom:4px;">` +
      `<span style="display:inline-flex;align-items:center;gap:4px;font-size:0.68rem;font-weight:700;color:#15803d;background:#dcfce7;padding:1px 6px;border-radius:9999px;">● آنلاین</span>` +
      `<span style="font-weight:700;color:#7c3aed;">بازرس: ${escapeHtml(ins.fullName)}</span>` +
      `</div>` +
      (ins.unionName ? `<div style="font-size:0.74rem;margin-bottom:2px;">${escapeHtml(ins.unionName)}</div>` : '') +
      (ins.phoneNumber
        ? `<div style="font-size:0.72rem;color:#475569;direction:ltr;text-align:right;margin-bottom:2px;">${escapeHtml(fa(ins.phoneNumber))}</div>`
        : '') +
      `<div style="color:#64748b;font-size:0.72rem;">ماموریت فعال: ${fa(ins.activeMissionsCount)} · آخرین بروزرسانی: ${escapeHtml(lastUpdateText)}</div>`,
  );
}

interface UnitPointEntry {
  coords: [number, number];
  payload: MonitoringRecord;
  sourceKind: 'unit' | 'mission';
  idKey: string;
}

function buildUniqueUnitPoints(): UnitPointEntry[] {
  const list: UnitPointEntry[] = [];
  const seenKeys = new Set<string>();

  for (const unit of props.units) {
    const coords = extractRealCoords(unit);
    if (!coords) continue;
    const rawId = unit.id != null ? String(unit.id) : `${coords[0]},${coords[1]}`;
    const coordKey = `${coords[0]},${coords[1]}`;
    const backendId = unit.backendId != null ? String(unit.backendId) : null;
    if (seenKeys.has(rawId) || (backendId && seenKeys.has(backendId)) || seenKeys.has(coordKey)) {
      continue;
    }
    seenKeys.add(rawId);
    seenKeys.add(coordKey);
    if (backendId) {
      seenKeys.add(backendId);
    }
    list.push({ coords, payload: unit, sourceKind: 'unit', idKey: rawId });
  }

  // Also include mission shop coordinates if not already represented in units
  for (const mission of props.missions) {
    const coords = extractRealCoords(mission);
    if (!coords) continue;
    const shopId = mission.shopId != null ? String(mission.shopId) : null;
    const coordKey = `${coords[0]},${coords[1]}`;
    if ((shopId && seenKeys.has(shopId)) || seenKeys.has(coordKey)) continue;
    seenKeys.add(shopId || coordKey);
    seenKeys.add(coordKey);
    list.push({ coords, payload: mission, sourceKind: 'mission', idKey: coordKey });
  }

  return list;
}

function renderNeighborhoodPolygons(): void {
  if (!polygonSource) return;
  polygonSource.clear();
  if (!showPolygons.value) return;

  const features = activeZones.value.map((n) => {
    const count = neighborhoodCounts.value[n.constantId] ?? 0;
    const heat = getNeighborhoodHeatStyle(count, maxHeatCount.value);
    return createNeighborhoodFeature(n, {
      fillColor: heat.color,
      fillAlpha: heat.fillOpacity,
      strokeColor: heat.borderColor,
      strokeWidth: count > 0 ? 2 : 1.5,
      extraProps: { heatCount: count },
    });
  });

  polygonSource.addFeatures(features);
}

function renderUnitCircles(): void {
  if (!unitSource) return;
  unitSource.clear();

  const entries = buildUniqueUnitPoints();
  const features = entries.map((entry) => {
    const p = entry.payload;
    const isSelected =
      (props.selectedUnitId != null && p.id === props.selectedUnitId) ||
      (props.selectedMissionId != null &&
        (p.id === props.selectedMissionId || p.shopId === props.selectedUnitId));

    // Strictly GREEN circles for all business units — zero other status colors
    return createCircleMarkerFeature({
      lat: entry.coords[0],
      lng: entry.coords[1],
      fillColor: UNIT_MARKER_COLOR,
      radius: isSelected ? 10 : 7.5,
      strokeColor: '#ffffff',
      strokeWidth: isSelected ? 3 : 2,
      zIndex: isSelected ? 35 : 20,
      featureKind: 'unit',
      payload: { sourceKind: entry.sourceKind, record: p },
    });
  });

  unitSource.addFeatures(features);
}

function renderInspectorCircles(): void {
  if (!inspectorSource) return;
  inspectorSource.clear();

  const features: Feature<Point>[] = [];
  for (const ins of onlineInspectors.value) {
    if (
      typeof ins.lastLatitude !== 'number' ||
      typeof ins.lastLongitude !== 'number' ||
      !isValidCoordinate(ins.lastLatitude, ins.lastLongitude)
    ) {
      continue;
    }

    const isSelected =
      props.selectedInspectorId != null &&
      (ins.inspectorId === props.selectedInspectorId || ins.baseProfileId === props.selectedInspectorId);

    features.push(
      createCircleMarkerFeature({
        lat: ins.lastLatitude,
        lng: ins.lastLongitude,
        fillColor: INSPECTOR_MARKER_COLOR,
        radius: isSelected ? 12 : 9.5,
        strokeColor: '#ffffff',
        strokeWidth: isSelected ? 3.5 : 2.5,
        zIndex: isSelected ? 45 : 40,
        label: ins.fullName,
        featureKind: 'inspector',
        payload: ins,
      }),
    );
  }

  inspectorSource.addFeatures(features);
}

let hasAutoFittedInspectors = false;

function fitToOnlineInspectorsIfNeeded(): void {
  if (!props.autoFitInspectors || hasAutoFittedInspectors || !mapInstance || !inspectorSource) {
    return;
  }
  const features = inspectorSource.getFeatures();
  if (features.length === 0) return;

  hasAutoFittedInspectors = true;
  if (features.length === 1) {
    const first = onlineInspectors.value[0];
    if (first && typeof first.lastLatitude === 'number' && typeof first.lastLongitude === 'number') {
      flyToLatLng(mapInstance, first.lastLatitude, first.lastLongitude, 13.5);
    }
    return;
  }

  const extent = inspectorSource.getExtent();
  mapInstance.getView().fit(extent, {
    padding: [80, 80, 80, 80],
    maxZoom: 14,
    duration: 500,
  });
}

function handleMapReady(map: OlMap): void {
  mapInstance = map;

  polygonSource = new VectorSource<Polygon>();
  polygonLayer = new VectorLayer({ source: polygonSource, zIndex: 10 });

  unitSource = new VectorSource<Point>();
  unitLayer = new VectorLayer({ source: unitSource, zIndex: 25 });

  inspectorSource = new VectorSource<Point>();
  inspectorLayer = new VectorLayer({ source: inspectorSource, zIndex: 35 });

  map.addLayer(polygonLayer);
  map.addLayer(unitLayer);
  map.addLayer(inspectorLayer);

  renderNeighborhoodPolygons();
  renderUnitCircles();
  renderInspectorCircles();
  fitToOnlineInspectorsIfNeeded();
}

function handleFeatureClick(info: { feature: FeatureLike }): void {
  const kind = info.feature.get('featureKind') as string | undefined;

  if (kind === 'inspector') {
    const ins = info.feature.get('payload') as InspectorMonitoringDTO | undefined;
    if (ins && typeof ins.lastLatitude === 'number' && typeof ins.lastLongitude === 'number') {
      showInspectorPopup(ins);
      emit('select-inspector', ins);
    }
    return;
  }

  if (kind === 'unit') {
    const wrapped = info.feature.get('payload') as
      | { sourceKind: 'unit' | 'mission'; record: MonitoringRecord }
      | undefined;
    if (!wrapped) return;
    const rec = wrapped.record;
    const coords = extractRealCoords(rec);
    if (coords) {
      const title = escapeHtml(
        rec.businessUnitName || rec.shopName || rec.targetUnit || rec.name || 'واحد صنفی',
      );
      const unionTitle = escapeHtml(rec.unionName || rec.union || '');
      const operatorName = escapeHtml(rec.operatorName || rec.operator || '');
      const addr = escapeHtml(rec.businessUnitAddress || rec.address || rec.place || '');
      const isRegisteredUnit =
        rec.status === 'new_inspection' ||
        rec.status === 'field_inspection' ||
        rec.status === 'warning_1' ||
        rec.latestStatus === 'new_inspection';
      const statusBadgeHtml = isRegisteredUnit
        ? '<span style="display:inline-flex;align-items:center;gap:4px;font-size:0.68rem;font-weight:700;color:#15803d;background:#dcfce7;padding:1px 6px;border-radius:9999px;margin-bottom:4px;">واحد صنفی ثبت‌شده</span>'
        : '';
      wrapperRef.value?.showPopup(
        coords[0],
        coords[1],
        `${statusBadgeHtml}<div style="font-weight:700;margin-bottom:4px;">${title}</div>${
          unionTitle
            ? `<div style="color:#16a34a;font-size:0.74rem;margin-bottom:3px;">${unionTitle}</div>`
            : ''
        }${
          operatorName
            ? `<div style="color:#475569;font-size:0.72rem;margin-bottom:2px;">متصدی: ${operatorName}</div>`
            : ''
        }${addr ? `<div style="color:#64748b;font-size:0.72rem;">${addr}</div>` : ''}`,
      );
    }
    if (wrapped.sourceKind === 'mission') {
      emit('select-mission', rec);
    } else {
      emit('select-unit', rec);
    }
    return;
  }

  if (kind === 'neighborhood') {
    wrapperRef.value?.hidePopup();
    const neigh = info.feature.get('neighborhood') as AhvazNeighborhood | undefined;
    if (neigh) {
      selectedNeighborhoodFilter.value = neigh.constantId;
      if (mapInstance) flyToLatLng(mapInstance, neigh.center[0], neigh.center[1], 14);
      emit('select-neighborhood', neigh);
    }
  }
}

function countMissionsForUnit(wrapped: { sourceKind: 'unit' | 'mission'; record: MonitoringRecord } | undefined): number {
  if (!wrapped) return 0;
  const rec = wrapped.record;
  const keys = new Set<string>();
  const add = (v: unknown): void => {
    if (v != null && v !== '') keys.add(String(v));
  };
  if (wrapped.sourceKind === 'mission') {
    add(rec.shopId);
  } else {
    add(rec.id);
    add(rec.backendId);
  }
  if (keys.size === 0) return wrapped.sourceKind === 'mission' ? 1 : 0;
  const matched = props.missions.filter((m) => m.shopId != null && keys.has(String(m.shopId)));
  if (matched.length > 0) return matched.length;
  // Fallback: the unit record itself may carry its mission link.
  return rec.missionId != null || wrapped.sourceKind === 'mission' ? 1 : 0;
}

function handleFeatureHover(info: {
  feature: FeatureLike | null;
  event: MapBrowserEvent<UIEvent>;
}): void {
  if (!info.feature) {
    wrapperRef.value?.hideTooltip();
    return;
  }

  const kind = info.feature.get('featureKind') as string | undefined;
  if (kind === 'inspector') {
    const ins = info.feature.get('payload') as InspectorMonitoringDTO | undefined;
    if (ins) {
      wrapperRef.value?.showTooltip(
        info.event.pixel,
        `<strong style="color:#7c3aed;">● آنلاین · بازرس: ${escapeHtml(ins.fullName)}</strong>`,
      );
    }
    return;
  }

  if (kind === 'unit') {
    const wrapped = info.feature.get('payload') as { record: MonitoringRecord } | undefined;
    const rec = wrapped?.record;
    const label = escapeHtml(
      rec?.businessUnitName || rec?.shopName || rec?.targetUnit || rec?.name || 'واحد صنفی',
    );
    const missionCount = countMissionsForUnit(
      info.feature.get('payload') as { sourceKind: 'unit' | 'mission'; record: MonitoringRecord } | undefined,
    );
    wrapperRef.value?.showTooltip(
      info.event.pixel,
      `<strong style="color:#16a34a;">${label}</strong>` +
        `<div style="font-size:0.72rem;color:#475569;margin-top:2px;">تعداد ماموریت: ${fa(missionCount)}</div>`,
    );
    return;
  }

  if (kind === 'neighborhood') {
    const neigh = info.feature.get('neighborhood') as AhvazNeighborhood | undefined;
    const count = (info.feature.get('heatCount') as number | undefined) ?? 0;
    if (neigh) {
      wrapperRef.value?.showTooltip(
        info.event.pixel,
        `<strong>${escapeHtml(neigh.name)}</strong> (${escapeHtml(neigh.region)}) · ${fa(
          count,
        )} مأموریت`,
      );
    }
    return;
  }

  wrapperRef.value?.hideTooltip();
}

function onNeighborhoodDropdownChange(): void {
  if (selectedNeighborhoodFilter.value === 'all') {
    resetView();
    return;
  }
  const neigh = activeZones.value.find(
    (n) => n.constantId === selectedNeighborhoodFilter.value,
  );
  if (neigh && mapInstance) {
    flyToLatLng(mapInstance, neigh.center[0], neigh.center[1], 14);
    emit('select-neighborhood', neigh);
  }
}

function togglePolygons(): void {
  showPolygons.value = !showPolygons.value;
  renderNeighborhoodPolygons();
}

function resetView(): void {
  selectedNeighborhoodFilter.value = 'all';
  wrapperRef.value?.hidePopup();
  if (mapInstance) {
    resetAhvazView(mapInstance);
  }
}

watch(
  [() => props.missions, () => props.units, () => props.inspectors, activeZones],
  () => {
    renderNeighborhoodPolygons();
    renderUnitCircles();
    renderInspectorCircles();
    fitToOnlineInspectorsIfNeeded();
  },
  { deep: true },
);

watch([() => props.selectedMissionId, () => props.selectedUnitId], ([missionId, unitId]) => {
  renderUnitCircles();
  if (!mapInstance) return;

  const target =
    (unitId != null ? props.units.find((u) => u.id === unitId) : undefined) ||
    (missionId != null ? props.missions.find((m) => m.id === missionId) : undefined);

  if (target) {
    const coords = extractRealCoords(target);
    if (coords) {
      flyToLatLng(mapInstance, coords[0], coords[1], 15);
    }
  }
});

watch(
  () => props.selectedInspectorId,
  (inspectorId) => {
    renderInspectorCircles();
    if (!mapInstance || !inspectorId) return;

    const target = onlineInspectors.value.find(
      (ins) => ins.inspectorId === inspectorId || ins.baseProfileId === inspectorId,
    );
    if (
      target &&
      typeof target.lastLatitude === 'number' &&
      typeof target.lastLongitude === 'number' &&
      isValidCoordinate(target.lastLatitude, target.lastLongitude)
    ) {
      flyToLatLng(mapInstance, target.lastLatitude, target.lastLongitude, 15);
      showInspectorPopup(target);
    }
  },
);

onBeforeUnmount(() => {
  if (mapInstance && polygonLayer) mapInstance.removeLayer(polygonLayer);
  if (mapInstance && unitLayer) mapInstance.removeLayer(unitLayer);
  if (mapInstance && inspectorLayer) mapInstance.removeLayer(inspectorLayer);
  polygonSource = null;
  polygonLayer = null;
  unitSource = null;
  unitLayer = null;
  inspectorSource = null;
  inspectorLayer = null;
  mapInstance = null;
});
</script>

<template>
  <div class="neshan-monitoring-wrapper" dir="rtl" data-testid="neshan-monitoring-map">
    <div class="monitoring-toolbar">
      <div class="toolbar-controls">
        <label class="neigh-select-wrap">
          <MapPin class="icon-xs text-primary" />
          <select
            v-model="selectedNeighborhoodFilter"
            class="toolbar-select"
            data-testid="monitoring-neighborhood-select"
            @change="onNeighborhoodDropdownChange"
          >
            <option value="all">همه حریم‌های تعریف‌شده ({{ fa(activeZones.length) }} حریم)</option>
            <option
              v-for="n in activeZones"
              :key="n.constantId"
              :value="n.constantId"
            >
              {{ n.name }} ({{ fa(n.region) }})
            </option>
          </select>
        </label>

        <button
          type="button"
          :class="['toolbar-btn', { active: showPolygons }]"
          title="نمایش / مخفی‌سازی حریم حرارتی محله‌ها"
          @click="togglePolygons"
        >
          <Layers class="icon-xs" />
          <span>حریم محله‌ها</span>
        </button>

        <button
          type="button"
          class="toolbar-btn"
          title="بازنشانی نمای نقشه اهواز"
          @click="resetView"
        >
          <RotateCcw class="icon-xs" />
          <span>اهواز</span>
        </button>
      </div>

      <div class="legend-strip">
        <div class="legend-heat">
          <span>خلوت</span>
          <span class="heat-spectrum-bar" />
          <span>پرمأموریت</span>
        </div>

        <span class="legend-badge">
          <span class="dot unit-dot" />
          <span>واحد صنفی ({{ fa(unitPointsCount) }})</span>
        </span>

        <span class="legend-badge">
          <span class="dot inspector-dot" />
          <span>مامور ({{ fa(liveInspectorCount) }})</span>
        </span>
      </div>
    </div>

    <NeshanMapWrapper
      ref="wrapperRef"
      :height="props.height"
      :min-height="props.height"
      :hide-search-container="true"
      :reverse-on-click="false"
      @ready="handleMapReady"
      @feature-click="handleFeatureClick"
      @feature-hover="handleFeatureHover"
    />
  </div>
</template>

<style scoped lang="scss">
.neshan-monitoring-wrapper {
  display: flex;
  flex-direction: column;
  width: 100%;
  border-radius: var(--radius-lg, 0.75rem);
  border: 1px solid var(--border);
  background: var(--card);
  overflow: hidden;
}

.monitoring-toolbar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 0.75rem;
  padding: 0.65rem 0.9rem;
  background: var(--secondary, #f8fafc);
  border-bottom: 1px solid var(--border);
}

.toolbar-controls {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.5rem;
}

.neigh-select-wrap {
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  padding: 0.25rem 0.55rem;
  background: var(--card);
  border: 1px solid var(--border);
  border-radius: 0.5rem;
}

.toolbar-select {
  border: none;
  background: transparent;
  color: var(--foreground);
  font-size: 0.78rem;
  outline: none;
  min-width: 170px;
}

.toolbar-btn {
  display: inline-flex;
  align-items: center;
  gap: 0.3rem;
  padding: 0.35rem 0.65rem;
  border-radius: 0.5rem;
  border: 1px solid var(--border);
  background: var(--card);
  color: var(--foreground);
  font-size: 0.75rem;
  font-weight: 600;
  cursor: pointer;

  &:hover {
    border-color: var(--primary);
    color: var(--primary);
  }

  &.active {
    background: var(--primary);
    color: #ffffff;
    border-color: var(--primary);
  }
}

.legend-strip {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.65rem;
  font-size: 0.74rem;
}

.legend-heat {
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  color: var(--muted-foreground);
}

.heat-spectrum-bar {
  width: 64px;
  height: 8px;
  border-radius: 9999px;
  background: linear-gradient(90deg, #ef4444 0%, #f97316 35%, #0ea5e9 70%, #2563eb 100%);
}

.legend-badge {
  display: inline-flex;
  align-items: center;
  gap: 0.3rem;
  padding: 0.2rem 0.5rem;
  border-radius: 9999px;
  background: var(--card);
  border: 1px solid var(--border);
  color: var(--foreground);
  font-weight: 600;
}

.dot {
  width: 9px;
  height: 9px;
  border-radius: 9999px;
  border: 1.5px solid #ffffff;
}

.unit-dot {
  background-color: #16a34a;
}

.inspector-dot {
  background-color: #7c3aed;
}

.icon-xs {
  width: 0.85rem;
  height: 0.85rem;
}
</style>
