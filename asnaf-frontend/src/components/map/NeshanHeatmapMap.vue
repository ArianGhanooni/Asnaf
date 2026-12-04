<script setup lang="ts" generic="TUnit extends MapUnitRecord = MapUnitRecord, TMission extends MapUnitRecord = MapMissionRecord">
import { ref, computed, watch, onMounted, onBeforeUnmount } from 'vue';
import type Feature from '@neshan-maps-platform/ol/Feature';
import type { FeatureLike } from '@neshan-maps-platform/ol/Feature';
import type OlMap from '@neshan-maps-platform/ol/Map';
import type MapBrowserEvent from '@neshan-maps-platform/ol/MapBrowserEvent';
import type Point from '@neshan-maps-platform/ol/geom/Point';
import type Polygon from '@neshan-maps-platform/ol/geom/Polygon';
import VectorLayer from '@neshan-maps-platform/ol/layer/Vector';
import VectorSource from '@neshan-maps-platform/ol/source/Vector';
import { Layers, RotateCcw } from 'lucide-vue-next';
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
  isPointInPolygon,
  UNIT_MARKER_COLOR,
  type AhvazNeighborhood,
} from 'src/utils/ahvazNeighborhoods';
import { useZonesStore } from 'src/stores/zones';
import { useUnitsStore } from 'src/stores/units';
import { resolveRiskLevelLabel } from 'src/utils/fuzzyRiskEngine';
import type { RiskLevel } from 'src/types/asnaf';
import { fa } from 'src/utils/fa';

export interface MapUnitRecord {
  id?: string | number | undefined;
  businessUnitName?: string | undefined;
  name?: string | undefined;
  unionName?: string | undefined;
  union?: string | undefined;
  businessUnitAddress?: string | undefined;
  address?: string | undefined;
  latitude?: number | null | undefined;
  longitude?: number | null | undefined;
  lastLatitude?: number | null | undefined;
  lastLongitude?: number | null | undefined;
  x?: number | undefined;
  y?: number | undefined;
  neighborhoodConstantId?: string | null | undefined;
  neighborhoodName?: string | null | undefined;
  riskLevel?: RiskLevel | string | null | undefined;
  riskScore?: number | undefined;
  riskLevelTitlePersian?: string | null | undefined;
  riskActionRecommendation?: string | null | undefined;
}
export type MapMissionRecord = MapUnitRecord;

interface Props {
  readonly units?: ReadonlyArray<TUnit>;
  readonly missions?: ReadonlyArray<TMission>;
  readonly neighborhoods?: ReadonlyArray<AhvazNeighborhood>;
  readonly selectedUnitId?: string | number | null;
  readonly height?: string;
  readonly stageTitle?: string;
}

const props = withDefaults(defineProps<Props>(), {
  units: () => [],
  missions: () => [],
  selectedUnitId: null,
  height: '420px',
  stageTitle: 'نقشه حرارتی و موقعیت واحدهای صنفی',
});

const zonesStore = useZonesStore();
const unitsStore = useUnitsStore();

onMounted(() => {
  void zonesStore.loadZones();
  void unitsStore.fetchFuzzyRiskSettings();
});

const RISK_MARKER_COLORS: Record<RiskLevel, string> = {
  low: '#16a34a',
  medium: '#ca8a04',
  high: '#f97316',
  critical: '#dc2626',
};

function normalizeMapRiskLevel(raw?: string | null): RiskLevel {
  switch ((raw || '').trim().toLowerCase()) {
    case 'critical':
      return 'critical';
    case 'high':
      return 'high';
    case 'medium':
      return 'medium';
    default:
      return 'low';
  }
}

function resolveMarkerFillColor(unit: MapUnitRecord): string {
  if (!unit.riskLevel && unit.riskScore === undefined) {
    return UNIT_MARKER_COLOR;
  }
  return RISK_MARKER_COLORS[normalizeMapRiskLevel(unit.riskLevel)];
}

const riskLegendItems = computed(() => {
  const levels: RiskLevel[] = ['low', 'medium', 'high', 'critical'];
  return levels.map((lvl) => ({
    level: lvl,
    color: RISK_MARKER_COLORS[lvl],
    label: resolveRiskLevelLabel(lvl, unitsStore.fuzzyRiskSettings),
  }));
});

const activeZones = computed<ReadonlyArray<AhvazNeighborhood>>(() => {
  if (props.neighborhoods && props.neighborhoods.length > 0) {
    return props.neighborhoods;
  }
  return zonesStore.heatmapNeighborhoods;
});

const emit = defineEmits<{
  (e: 'select-unit', unit: TUnit): void;
}>();

const wrapperRef = ref<InstanceType<typeof NeshanMapWrapper> | null>(null);
const showHeatmap = ref(true);

let mapInstance: OlMap | null = null;
let polygonSource: VectorSource<Polygon> | null = null;
let polygonLayer: VectorLayer<VectorSource<Polygon>> | null = null;
let unitSource: VectorSource<Point> | null = null;
let unitLayer: VectorLayer<VectorSource<Point>> | null = null;

const neighborhoodCounts = computed<Record<string, number>>(() => {
  const counts: Record<string, number> = {};
  for (const n of activeZones.value) {
    counts[n.constantId] = 0;
  }

  // Scale spectrum by user's missions when supplied, or by stage units when no mission array is passed
  const densitySource = props.missions.length > 0 ? props.missions : props.units;
  for (const item of densitySource) {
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

const maxCount = computed<number>(() => {
  const values = Object.values(neighborhoodCounts.value);
  return values.length > 0 ? Math.max(...values, 0) : 0;
});

const validUnitCount = computed<number>(() => {
  let count = 0;
  for (const u of props.units) {
    if (extractRealCoords(u)) count += 1;
  }
  return count;
});

function renderHeatPolygons(): void {
  if (!polygonSource) return;
  polygonSource.clear();

  if (!showHeatmap.value) return;

  const features = activeZones.value.map((n) => {
    const count = neighborhoodCounts.value[n.constantId] ?? 0;
    const heat = getNeighborhoodHeatStyle(count, maxCount.value);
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

  const features: Feature<Point>[] = [];
  for (const unit of props.units) {
    const coords = extractRealCoords(unit);
    if (!coords) continue;

    const unitId = unit.id as string | number | undefined;
    const isSelected = props.selectedUnitId != null && unitId === props.selectedUnitId;

    features.push(
      createCircleMarkerFeature({
        lat: coords[0],
        lng: coords[1],
        fillColor: resolveMarkerFillColor(unit),
        radius: isSelected ? 10 : 7.5,
        strokeColor: '#ffffff',
        strokeWidth: isSelected ? 3 : 2,
        zIndex: isSelected ? 40 : 20,
        featureKind: 'unit',
        payload: unit,
      }),
    );
  }

  unitSource.addFeatures(features);
}

function handleMapReady(map: OlMap): void {
  mapInstance = map;

  polygonSource = new VectorSource<Polygon>();
  polygonLayer = new VectorLayer({
    source: polygonSource,
    zIndex: 10,
  });

  unitSource = new VectorSource<Point>();
  unitLayer = new VectorLayer({
    source: unitSource,
    zIndex: 30,
  });

  map.addLayer(polygonLayer);
  map.addLayer(unitLayer);

  renderHeatPolygons();
  renderUnitCircles();
}

function handleFeatureClick(info: { feature: FeatureLike; event: MapBrowserEvent<UIEvent> }): void {
  const kind = info.feature.get('featureKind') as string | undefined;
  if (kind !== 'unit') {
    wrapperRef.value?.hidePopup();
    return;
  }

  const unit = info.feature.get('payload') as TUnit | undefined;
  if (!unit) return;

  const coords = extractRealCoords(unit);
  if (coords) {
    const title = escapeHtml(unit.businessUnitName || unit.name || 'واحد صنفی');
    const unionTitle = escapeHtml(unit.unionName || unit.union || '');
    const addr = escapeHtml(unit.businessUnitAddress || unit.address || '');
    const lvl = normalizeMapRiskLevel(unit.riskLevel);
    const lvlLabel = escapeHtml(
      unit.riskLevelTitlePersian || resolveRiskLevelLabel(lvl, unitsStore.fuzzyRiskSettings),
    );
    const riskColor = RISK_MARKER_COLORS[lvl];
    const scorePart = typeof unit.riskScore === 'number' ? ` (${fa(unit.riskScore)})` : '';
    const actionPart = escapeHtml(unit.riskActionRecommendation || '');
    wrapperRef.value?.showPopup(
      coords[0],
      coords[1],
      `<div style="font-weight:700;margin-bottom:4px;">${title}</div>${
        unionTitle ? `<div style="color:#16a34a;font-size:0.74rem;margin-bottom:3px;">${unionTitle}</div>` : ''
      }<div style="font-size:0.74rem;font-weight:700;color:${riskColor};margin-bottom:3px;">ریسک فازی: ${lvlLabel}${scorePart}</div>${
        actionPart ? `<div style="color:#334155;font-size:0.71rem;margin-bottom:3px;">${actionPart}</div>` : ''
      }${addr ? `<div style="color:#64748b;font-size:0.72rem;">${addr}</div>` : ''}`,
    );
  }

  emit('select-unit', unit);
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
  if (kind === 'unit') {
    const unit = info.feature.get('payload') as TUnit | undefined;
    const label = escapeHtml(unit?.businessUnitName || unit?.name || 'واحد صنفی');
    const lvl = normalizeMapRiskLevel(unit?.riskLevel);
    const lvlLabel = escapeHtml(
      unit?.riskLevelTitlePersian || resolveRiskLevelLabel(lvl, unitsStore.fuzzyRiskSettings),
    );
    const scorePart = typeof unit?.riskScore === 'number' ? ` · ${fa(unit.riskScore)}` : '';
    wrapperRef.value?.showTooltip(
      info.event.pixel,
      `<strong>${label}</strong> · <span>${lvlLabel}${scorePart}</span>`,
    );
    return;
  }

  if (kind === 'neighborhood') {
    const neigh = info.feature.get('neighborhood') as AhvazNeighborhood | undefined;
    const count = (info.feature.get('heatCount') as number | undefined) ?? 0;
    if (neigh) {
      wrapperRef.value?.showTooltip(
        info.event.pixel,
        `<strong>${escapeHtml(neigh.name)}</strong> (${escapeHtml(neigh.region)}) · ${fa(count)} مورد`,
      );
    }
    return;
  }

  wrapperRef.value?.hideTooltip();
}

function toggleHeatmap(): void {
  showHeatmap.value = !showHeatmap.value;
  renderHeatPolygons();
}

function resetView(): void {
  wrapperRef.value?.hidePopup();
  if (mapInstance) {
    resetAhvazView(mapInstance);
  }
}

watch(
  [() => props.units, () => props.missions, activeZones],
  () => {
    renderHeatPolygons();
    renderUnitCircles();
  },
  { deep: true },
);

watch(
  () => props.selectedUnitId,
  (newId) => {
    renderUnitCircles();
    if (newId == null || !mapInstance) return;
    const match = props.units.find((u) => u.id === newId);
    if (!match) return;
    const coords = extractRealCoords(match);
    if (coords) {
      flyToLatLng(mapInstance, coords[0], coords[1], 15);
    }
  },
);

onBeforeUnmount(() => {
  if (mapInstance && polygonLayer) mapInstance.removeLayer(polygonLayer);
  if (mapInstance && unitLayer) mapInstance.removeLayer(unitLayer);
  polygonSource = null;
  polygonLayer = null;
  unitSource = null;
  unitLayer = null;
  mapInstance = null;
});
</script>

<template>
  <div class="heatmap-panel-wrapper" dir="rtl" data-testid="neshan-heatmap-map">
    <div class="heatmap-header">
      <div class="header-info">
        <span class="header-title">{{ props.stageTitle }}</span>
        <span class="units-count-chip">{{ fa(validUnitCount) }} واحد روی نقشه</span>
      </div>

      <div class="header-actions">
        <div class="heat-legend-inline">
          <span class="legend-text">خلوت</span>
          <span class="heat-gradient-bar" />
          <span class="legend-text">پرتراکم</span>
          <span
            v-for="item in riskLegendItems"
            :key="item.level"
            class="unit-dot-legend"
            :data-testid="`map-risk-legend-${item.level}`"
          >
            <span class="dot-risk" :style="{ backgroundColor: item.color }" />
            {{ item.label }}
          </span>
        </div>

        <button
          type="button"
          :class="['control-btn', { 'is-active': showHeatmap }]"
          title="نمایش / مخفی‌سازی طیف محله‌ها"
          @click="toggleHeatmap"
        >
          <Layers class="icon-xs" />
          <span>حریم محله‌ها</span>
        </button>

        <button
          type="button"
          class="control-btn"
          title="بازنشانی نمای نقشه اهواز"
          @click="resetView"
        >
          <RotateCcw class="icon-xs" />
          <span>اهواز</span>
        </button>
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
.heatmap-panel-wrapper {
  display: flex;
  flex-direction: column;
  border-radius: 1rem;
  border: 1px solid var(--border);
  background: var(--card);
  overflow: hidden;
  box-shadow: 0 4px 16px rgba(0, 0, 0, 0.06);
}

.heatmap-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0.75rem 1rem;
  border-bottom: 1px solid var(--border);
  background: var(--card);
  gap: 0.75rem;
  flex-wrap: wrap;
}

.header-info {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.header-title {
  font-size: 0.875rem;
  font-weight: 700;
  color: var(--foreground);
}

.units-count-chip {
  font-size: 0.72rem;
  font-weight: 600;
  padding: 0.15rem 0.5rem;
  border-radius: 9999px;
  background: rgba(22, 163, 74, 0.12);
  color: #16a34a;
}

.header-actions {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  flex-wrap: wrap;
}

.heat-legend-inline {
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  padding: 0.25rem 0.55rem;
  border-radius: 0.5rem;
  background: var(--muted);
  border: 1px solid var(--border);
  font-size: 0.72rem;
  color: var(--muted-foreground);
}

.heat-gradient-bar {
  width: 56px;
  height: 8px;
  border-radius: 9999px;
  background: linear-gradient(90deg, #ef4444 0%, #f97316 35%, #0ea5e9 70%, #2563eb 100%);
}

.unit-dot-legend {
  display: inline-flex;
  align-items: center;
  gap: 0.25rem;
  margin-inline-start: 0.4rem;
  padding-inline-start: 0.4rem;
  border-inline-start: 1px solid var(--border);
  color: var(--foreground);
  font-weight: 600;
}

.dot-risk {
  width: 9px;
  height: 9px;
  border-radius: 9999px;
  border: 1.5px solid #ffffff;
}

.control-btn {
  display: flex;
  align-items: center;
  gap: 0.35rem;
  background: var(--muted);
  border: 1px solid var(--border);
  border-radius: 0.5rem;
  color: var(--foreground);
  padding: 0.35rem 0.65rem;
  font-size: 0.75rem;
  font-weight: 600;
  cursor: pointer;

  &:hover {
    border-color: var(--primary);
    color: var(--primary);
  }

  &.is-active {
    background: var(--primary);
    color: #ffffff;
    border-color: var(--primary);
  }
}

.icon-xs {
  width: 0.85rem;
  height: 0.85rem;
}
</style>
