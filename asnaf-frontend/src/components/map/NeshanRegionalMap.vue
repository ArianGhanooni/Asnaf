<script setup lang="ts">
import { ref, computed, watch, onMounted, onBeforeUnmount } from 'vue';
import type Feature from '@neshan-maps-platform/ol/Feature';
import type { FeatureLike } from '@neshan-maps-platform/ol/Feature';
import type OlMap from '@neshan-maps-platform/ol/Map';
import type MapBrowserEvent from '@neshan-maps-platform/ol/MapBrowserEvent';
import type Polygon from '@neshan-maps-platform/ol/geom/Polygon';
import VectorLayer from '@neshan-maps-platform/ol/layer/Vector';
import VectorSource from '@neshan-maps-platform/ol/source/Vector';
import NeshanMapWrapper from './NeshanMapWrapper.vue';
import { createNeighborhoodFeature, escapeHtml, fitAhvazExtent } from './olHelpers';
import {
  getRegionalAssignmentColor,
  normalizeNeighborhoodName,
  type AhvazNeighborhood,
} from 'src/utils/ahvazNeighborhoods';
import { useZonesStore } from 'src/stores/zones';
import type { RegionalNeighborhoodAssignmentDTO } from 'src/api/missionsApi';
import { fa } from 'src/utils/fa';

interface Props {
  readonly assignedNeighborhoodIds?: ReadonlyArray<string>;
  readonly selectedNeighborhoodIds?: ReadonlyArray<string>;
  readonly assignments?: ReadonlyArray<RegionalNeighborhoodAssignmentDTO>;
  readonly neighborhoods?: ReadonlyArray<AhvazNeighborhood>;
  readonly height?: string;
}

const props = withDefaults(defineProps<Props>(), {
  assignedNeighborhoodIds: () => [],
  selectedNeighborhoodIds: () => [],
  assignments: () => [],
  height: '600px',
});

const zonesStore = useZonesStore();

onMounted(() => {
  void zonesStore.loadZones();
});

const activeZones = computed<ReadonlyArray<AhvazNeighborhood>>(() => {
  if (props.neighborhoods && props.neighborhoods.length > 0) {
    return props.neighborhoods;
  }
  return zonesStore.regionalNeighborhoods;
});

const emit = defineEmits<{
  (e: 'select-neighborhood', neighborhood: AhvazNeighborhood): void;
}>();

const wrapperRef = ref<InstanceType<typeof NeshanMapWrapper> | null>(null);
let mapInstance: OlMap | null = null;
let polygonSource: VectorSource<Polygon> | null = null;
let polygonLayer: VectorLayer<VectorSource<Polygon>> | null = null;

const assignedSet = computed<Set<string>>(() => {
  const set = new Set<string>();
  for (const val of props.assignedNeighborhoodIds) {
    if (!val) continue;
    set.add(val.trim().toLowerCase());
    set.add(normalizeNeighborhoodName(val));
  }
  for (const a of props.assignments) {
    if (a.assignedInspectorId || a.activeMissionsCount > 0) {
      set.add(a.neighborhoodConstantId.trim().toLowerCase());
      if (a.neighborhoodName) set.add(normalizeNeighborhoodName(a.neighborhoodName));
    }
  }
  return set;
});

const selectedSet = computed<Set<string>>(() => {
  const set = new Set<string>();
  for (const val of props.selectedNeighborhoodIds) {
    if (!val) continue;
    set.add(val.trim().toLowerCase());
    set.add(normalizeNeighborhoodName(val));
  }
  return set;
});

function isAssigned(n: AhvazNeighborhood): boolean {
  return (
    assignedSet.value.has(n.constantId.toLowerCase()) ||
    assignedSet.value.has(n.id.toLowerCase()) ||
    assignedSet.value.has(normalizeNeighborhoodName(n.name))
  );
}

function isSelected(n: AhvazNeighborhood): boolean {
  return (
    selectedSet.value.has(n.constantId.toLowerCase()) ||
    selectedSet.value.has(n.id.toLowerCase()) ||
    selectedSet.value.has(normalizeNeighborhoodName(n.name))
  );
}

function renderNeighborhoodPolygons(): void {
  if (!polygonSource) return;
  polygonSource.clear();

  const features = activeZones.value.map((n) => {
    const assigned = isAssigned(n);
    const selected = isSelected(n);
    const colorStyle = getRegionalAssignmentColor(assigned);
    const assignmentRecord = props.assignments.find(
      (a) => a.neighborhoodConstantId.toLowerCase() === n.constantId.toLowerCase(),
    );

    return createNeighborhoodFeature(n, {
      fillColor: colorStyle.fillColor,
      fillAlpha: selected ? Math.min(0.55, colorStyle.fillOpacity + 0.18) : colorStyle.fillOpacity,
      strokeColor: selected ? '#0f172a' : colorStyle.strokeColor,
      strokeWidth: selected ? 3 : 2,
      extraProps: {
        assigned,
        inspectorName: assignmentRecord?.assignedInspectorName || null,
        activeCount: assignmentRecord?.activeMissionsCount ?? 0,
      },
    });
  });

  polygonSource.addFeatures(features);
}

function handleMapReady(map: OlMap): void {
  mapInstance = map;

  polygonSource = new VectorSource<Polygon>();
  polygonLayer = new VectorLayer({
    source: polygonSource,
    zIndex: 10,
  });

  // Strictly polygons ONLY — ZERO unit circles and ZERO inspector circles
  map.addLayer(polygonLayer);
  fitAhvazExtent(map);
  renderNeighborhoodPolygons();
}

function handleFeatureClick(info: { feature: FeatureLike }): void {
  const neigh = info.feature.get('neighborhood') as AhvazNeighborhood | undefined;
  if (!neigh) return;
  emit('select-neighborhood', neigh);
}

function handleFeatureHover(info: {
  feature: FeatureLike | null;
  event: MapBrowserEvent<UIEvent>;
}): void {
  if (!info.feature) {
    wrapperRef.value?.hideTooltip();
    return;
  }
  const neigh = info.feature.get('neighborhood') as AhvazNeighborhood | undefined;
  if (!neigh) {
    wrapperRef.value?.hideTooltip();
    return;
  }

  const assigned = Boolean(info.feature.get('assigned'));
  const inspectorName = info.feature.get('inspectorName') as string | null | undefined;
  const activeCount = (info.feature.get('activeCount') as number | undefined) ?? 0;

  const statusHtml = assigned
    ? `<span style="color:#16a34a;font-weight:700;">دارای بازرس${
        inspectorName ? `: ${escapeHtml(inspectorName)}` : ''
      }${activeCount > 0 ? ` (${fa(activeCount)} مأموریت)` : ''}</span>`
    : '<span style="color:#2563eb;font-weight:700;">بدون بازرس تخصیص‌یافته</span>';

  wrapperRef.value?.showTooltip(
    info.event.pixel,
    `<div style="font-weight:700;margin-bottom:2px;">${escapeHtml(neigh.name)} (${escapeHtml(
      neigh.region,
    )})</div><div>${statusHtml}</div>`,
  );
}

watch(
  [() => props.assignedNeighborhoodIds, () => props.selectedNeighborhoodIds, () => props.assignments, activeZones],
  () => {
    renderNeighborhoodPolygons();
  },
  { deep: true },
);

onBeforeUnmount(() => {
  if (mapInstance && polygonLayer) {
    mapInstance.removeLayer(polygonLayer);
  }
  polygonSource = null;
  polygonLayer = null;
  mapInstance = null;
});
</script>

<template>
  <div class="neshan-regional-map" dir="rtl" data-testid="neshan-regional-map">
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
.neshan-regional-map {
  width: 100%;
  position: relative;
}
</style>
