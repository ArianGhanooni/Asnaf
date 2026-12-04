<script setup lang="ts">
import { ref, computed, watch, onMounted, onBeforeUnmount } from 'vue';
import { useQuasar } from 'quasar';
import AutoCompleteSelect from 'src/components/common/AutoCompleteSelect.vue';
import type OlMap from '@neshan-maps-platform/ol/Map';
import type Feature from '@neshan-maps-platform/ol/Feature';
import type { FeatureLike } from '@neshan-maps-platform/ol/Feature';
import type MapBrowserEvent from '@neshan-maps-platform/ol/MapBrowserEvent';
import type Polygon from '@neshan-maps-platform/ol/geom/Polygon';
import Draw, { type DrawEvent } from '@neshan-maps-platform/ol/interaction/Draw';
import VectorLayer from '@neshan-maps-platform/ol/layer/Vector';
import VectorSource from '@neshan-maps-platform/ol/source/Vector';
import Fill from '@neshan-maps-platform/ol/style/Fill';
import Stroke from '@neshan-maps-platform/ol/style/Stroke';
import Style from '@neshan-maps-platform/ol/style/Style';
import CircleStyle from '@neshan-maps-platform/ol/style/Circle';
import NeshanMapWrapper from 'src/components/map/NeshanMapWrapper.vue';
import {
  createNeighborhoodFeature,
  escapeHtml,
  flyToLatLng,
  fromOlCoord,
  hexWithAlpha,
  resetAhvazView,
} from 'src/components/map/olHelpers';
import {
  useZonesStore,
  customZoneToNeighborhood,
  type CustomZone,
  type TargetMapType,
} from 'src/stores/zones';
import { fa } from 'src/utils/fa';
import {
  PenTool,
  Trash2,
  Save,
  RotateCcw,
  Layers,
  MapPin,
  X,
  Edit3,
  CheckCircle2,
  Crosshair,
} from 'lucide-vue-next';

const $q = useQuasar();
const zonesStore = useZonesStore();

const wrapperRef = ref<InstanceType<typeof NeshanMapWrapper> | null>(null);
const isDrawing = ref(false);
const editingZoneId = ref<string | null>(null);

const zoneName = ref('');
const zoneRegion = ref('منطقه ۱');
const zoneColor = ref('#2563eb');
const zoneDescription = ref('');
const selectedTargetMaps = ref<TargetMapType[]>(['monitoring', 'heatmap', 'regional']);
const drawnPolygonCoords = ref<[number, number][]>([]);
const isSaving = ref(false);

const regionOptions = [
  'منطقه ۱',
  'منطقه ۲',
  'منطقه ۳',
  'منطقه ۴',
  'منطقه ۵',
  'منطقه ۶',
  'منطقه ۷',
  'منطقه ۸',
  'سایر مناطق اهواز',
];

const colorPalette = [
  { hex: '#2563eb', label: 'آبی' },
  { hex: '#059669', label: 'سبز' },
  { hex: '#d97706', label: 'کهربایی' },
  { hex: '#dc2626', label: 'قرمز' },
  { hex: '#7c3aed', label: 'بنفش' },
  { hex: '#0d9488', label: 'فیروزه‌ای' },
  { hex: '#db2777', label: 'صورتی' },
];

const targetMapOptions: Array<{ key: TargetMapType; label: string }> = [
  { key: 'monitoring', label: 'نقشه پایش زنده ماموریت‌ها (حرارتی)' },
  { key: 'heatmap', label: 'نقشه حرارتی پرونده‌های بازرسی' },
  { key: 'regional', label: 'نقشه تخصیص سرکشی منطقه‌ای' },
];

let mapInstance: OlMap | null = null;
let savedSource: VectorSource<Polygon> | null = null;
let savedLayer: VectorLayer<VectorSource<Polygon>> | null = null;
let draftSource: VectorSource<Polygon> | null = null;
let draftLayer: VectorLayer<VectorSource<Polygon>> | null = null;
let drawInteraction: Draw | null = null;

const canSave = computed(() => {
  return (
    zoneName.value.trim().length > 0 &&
    drawnPolygonCoords.value.length >= 3 &&
    selectedTargetMaps.value.length > 0 &&
    !isSaving.value
  );
});

const vertexCount = computed(() => {
  const pts = drawnPolygonCoords.value;
  if (pts.length <= 1) return pts.length;
  const first = pts[0];
  const last = pts[pts.length - 1];
  if (first && last && first[0] === last[0] && first[1] === last[1]) {
    return pts.length - 1;
  }
  return pts.length;
});

onMounted(() => {
  void zonesStore.loadZones();
});

function renderSavedZones(): void {
  if (!savedSource) return;
  savedSource.clear();

  const features = zonesStore.zones.map((zone) => {
    const neighLike = customZoneToNeighborhood(zone);
    const isEditing = editingZoneId.value === zone.id;
    return createNeighborhoodFeature(neighLike, {
      fillColor: zone.color,
      fillAlpha: isEditing ? 0.42 : 0.25,
      strokeColor: isEditing ? '#0f172a' : zone.color,
      strokeWidth: isEditing ? 3 : 2,
      extraProps: { customZone: zone },
    });
  });

  savedSource.addFeatures(features);
}

function getDraftStyle(): Style {
  return new Style({
    fill: new Fill({
      color: hexWithAlpha(zoneColor.value, 0.3),
    }),
    stroke: new Stroke({
      color: zoneColor.value,
      width: 2.5,
      lineDash: [6, 4],
    }),
    image: new CircleStyle({
      radius: 5,
      fill: new Fill({ color: zoneColor.value }),
      stroke: new Stroke({ color: '#ffffff', width: 2 }),
    }),
  });
}

function stopDrawingInteraction(): void {
  if (mapInstance && drawInteraction) {
    mapInstance.removeInteraction(drawInteraction);
    drawInteraction = null;
  }
  isDrawing.value = false;
}

function startDrawing(): void {
  if (!mapInstance || !draftSource) return;
  stopDrawingInteraction();
  draftSource.clear();
  drawnPolygonCoords.value = [];

  drawInteraction = new Draw({
    source: draftSource,
    type: 'Polygon',
    style: getDraftStyle(),
  });

  drawInteraction.on('drawend', (evt: DrawEvent) => {
    const geom = evt.feature.getGeometry() as Polygon | undefined;
    if (geom) {
      const rings = geom.getCoordinates();
      const outerRing = rings[0] || [];
      const latLngRing: [number, number][] = outerRing.map((c) => fromOlCoord(c));
      drawnPolygonCoords.value = latLngRing;
      evt.feature.setStyle(getDraftStyle());
    }
    stopDrawingInteraction();
    $q.notify({
      type: 'positive',
      message: 'حریم با موفقیت ترسیم شد. اکنون نام و مشخصات آن را تکمیل و ذخیره کنید.',
      position: 'top',
      timeout: 2500,
    });
  });

  mapInstance.addInteraction(drawInteraction);
  isDrawing.value = true;
}

function clearDraft(): void {
  stopDrawingInteraction();
  draftSource?.clear();
  drawnPolygonCoords.value = [];
}

function resetForm(): void {
  clearDraft();
  editingZoneId.value = null;
  zoneName.value = '';
  zoneRegion.value = 'منطقه ۱';
  zoneColor.value = '#2563eb';
  zoneDescription.value = '';
  selectedTargetMaps.value = ['monitoring', 'heatmap', 'regional'];
  renderSavedZones();
}

function toggleTargetMap(key: TargetMapType): void {
  const idx = selectedTargetMaps.value.indexOf(key);
  if (idx >= 0) {
    selectedTargetMaps.value = selectedTargetMaps.value.filter((k) => k !== key);
  } else {
    selectedTargetMaps.value = [...selectedTargetMaps.value, key];
  }
}

async function handleSaveZone(): Promise<void> {
  if (!canSave.value) {
    $q.notify({
      type: 'warning',
      message: 'لطفاً نام حریم، حداقل یک نقشه هدف و یک پلی‌گون معتبر روی نقشه ترسیم کنید.',
      position: 'top',
    });
    return;
  }

  isSaving.value = true;
  try {
    if (editingZoneId.value) {
      await zonesStore.updateZone(editingZoneId.value, {
        name: zoneName.value.trim(),
        region: zoneRegion.value,
        color: zoneColor.value,
        description: zoneDescription.value.trim(),
        polygon: drawnPolygonCoords.value,
        targetMaps: [...selectedTargetMaps.value],
      });
      $q.notify({
        type: 'positive',
        message: `حریم «${zoneName.value.trim()}» با موفقیت بروزرسانی شد.`,
        position: 'top',
      });
    } else {
      await zonesStore.addZone({
        name: zoneName.value.trim(),
        region: zoneRegion.value,
        color: zoneColor.value,
        description: zoneDescription.value.trim(),
        polygon: drawnPolygonCoords.value,
        targetMaps: [...selectedTargetMaps.value],
      });
      $q.notify({
        type: 'positive',
        message: `حریم «${zoneName.value.trim()}» ذخیره شد و در نقشه‌های انتخابی فعال گردید.`,
        position: 'top',
      });
    }
    resetForm();
    renderSavedZones();
  } finally {
    isSaving.value = false;
  }
}

function handleEditZone(zone: CustomZone): void {
  stopDrawingInteraction();
  draftSource?.clear();

  editingZoneId.value = zone.id;
  zoneName.value = zone.name;
  zoneRegion.value = zone.region;
  zoneColor.value = zone.color;
  zoneDescription.value = zone.description;
  selectedTargetMaps.value = [...zone.targetMaps];
  drawnPolygonCoords.value = [...zone.polygon];

  renderSavedZones();
  if (mapInstance) {
    flyToLatLng(mapInstance, zone.center[0], zone.center[1], 14);
  }
}

function handleZoomToZone(zone: CustomZone): void {
  if (!mapInstance) return;
  flyToLatLng(mapInstance, zone.center[0], zone.center[1], 14);
}

function handleDeleteZone(zone: CustomZone): void {
  $q.dialog({
    title: 'حذف حریم منطقه',
    message: `آیا از حذف حریم «${zone.name}» اطمینان دارید؟ این حریم از تمامی نقشه‌ها حذف خواهد شد.`,
    cancel: { label: 'انصراف', flat: true },
    ok: { label: 'حذف حریم', color: 'negative', unelevated: true },
    persistent: false,
  }).onOk(() => {
    void (async () => {
      if (editingZoneId.value === zone.id) {
        resetForm();
      }
      await zonesStore.removeZone(zone.id);
      renderSavedZones();
      $q.notify({
        type: 'info',
        message: `حریم «${zone.name}» حذف شد.`,
        position: 'top',
      });
    })();
  });
}

function handleMapReady(map: OlMap): void {
  mapInstance = map;

  savedSource = new VectorSource<Polygon>();
  savedLayer = new VectorLayer({
    source: savedSource,
    zIndex: 10,
  });

  draftSource = new VectorSource<Polygon>();
  draftLayer = new VectorLayer({
    source: draftSource,
    style: () => getDraftStyle(),
    zIndex: 20,
  });

  map.addLayer(savedLayer);
  map.addLayer(draftLayer);
  renderSavedZones();
}

function handleFeatureHover(info: {
  feature: FeatureLike | null;
  event: MapBrowserEvent<UIEvent>;
}): void {
  if (isDrawing.value || !info.feature) {
    wrapperRef.value?.hideTooltip();
    return;
  }
  const zone = info.feature.get('customZone') as CustomZone | undefined;
  if (!zone) {
    wrapperRef.value?.hideTooltip();
    return;
  }

  wrapperRef.value?.showTooltip(
    info.event.pixel,
    `<strong>${escapeHtml(zone.name)}</strong> (${escapeHtml(zone.region)})`,
  );
}

function handleResetView(): void {
  if (mapInstance) {
    resetAhvazView(mapInstance);
  }
}

function getTargetMapBadgeLabel(key: TargetMapType): string {
  if (key === 'monitoring') return 'پایش زنده';
  if (key === 'heatmap') return 'حرارتی';
  return 'تخصیص منطقه‌ای';
}

watch(
  () => zonesStore.zones,
  () => {
    renderSavedZones();
  },
  { deep: true },
);

watch(zoneColor, () => {
  if (draftSource) {
    const feats = draftSource.getFeatures() as Feature<Polygon>[];
    for (const f of feats) {
      f.setStyle(getDraftStyle());
    }
  }
});

onBeforeUnmount(() => {
  stopDrawingInteraction();
  if (mapInstance && savedLayer) mapInstance.removeLayer(savedLayer);
  if (mapInstance && draftLayer) mapInstance.removeLayer(draftLayer);
  savedSource = null;
  savedLayer = null;
  draftSource = null;
  draftLayer = null;
  mapInstance = null;
});
</script>

<template>
  <div class="zones-management-page" dir="rtl" data-testid="zones-management-page">
    <!-- Page Header -->
    <div class="page-header-bar">
      <div class="header-title-group">
        <div class="header-icon-badge">
          <Layers class="w-5 h-5" />
        </div>
        <div>
          <h1 class="page-title">مدیریت حریم منطقه و زون‌های حرارتی</h1>
          <p class="page-subtitle">
            حریم‌های جغرافیایی دلخواه را روی نقشه ترسیم و نام‌گذاری کنید تا در نقشه‌های انتخابی و فرآیند حرارتی اعمال شوند.
          </p>
        </div>
      </div>

      <div class="header-stats">
        <span class="stat-pill">
          <MapPin class="w-4 h-4 text-primary" />
          <span>تعداد حریم‌های ثبت‌شده: <strong>{{ fa(zonesStore.zones.length) }}</strong></span>
        </span>
      </div>
    </div>

    <!-- Main Workspace: Map + Editor Form -->
    <div class="zones-workspace-grid">
      <!-- Interactive Drawing Map -->
      <div class="map-panel shadow-card">
        <div class="map-toolbar">
          <div class="toolbar-left">
            <button
              v-if="!isDrawing"
              type="button"
              class="btn-draw-primary"
              data-testid="btn-start-draw-zone"
              @click="startDrawing"
            >
              <PenTool class="w-4 h-4" />
              <span>{{ drawnPolygonCoords.length >= 3 ? 'ترسیم مجدد حریم' : 'شروع ترسیم حریم روی نقشه' }}</span>
            </button>

            <button
              v-else
              type="button"
              class="btn-draw-cancel"
              data-testid="btn-cancel-draw-zone"
              @click="stopDrawingInteraction"
            >
              <X class="w-4 h-4" />
              <span>توقف ترسیم</span>
            </button>

            <button
              v-if="drawnPolygonCoords.length > 0"
              type="button"
              class="btn-secondary"
              data-testid="btn-clear-draft-zone"
              @click="clearDraft"
            >
              <Trash2 class="w-4 h-4" />
              <span>پاک کردن ترسیم</span>
            </button>
          </div>

          <button
            type="button"
            class="btn-secondary"
            title="بازنشانی نمای نقشه اهواز"
            @click="handleResetView"
          >
            <RotateCcw class="w-4 h-4" />
            <span>اهواز</span>
          </button>
        </div>

        <div v-if="isDrawing" class="drawing-guide-banner">
          <PenTool class="w-4 h-4 shrink-0" />
          <span>
            حالت ترسیم فعال است: روی نقاط مرزی محدوده مورد نظر کلیک کنید و برای بستن و تکمیل حریم، روی آخرین نقطه <strong>دبل‌کلیک</strong> کنید.
          </span>
        </div>

        <div class="map-canvas-wrap">
          <NeshanMapWrapper
            ref="wrapperRef"
            height="540px"
            :zoom="12"
            @ready="handleMapReady"
            @feature-hover="handleFeatureHover"
          />
        </div>
      </div>

      <!-- Zone Definition Form -->
      <div class="editor-panel shadow-card">
        <div class="editor-header">
          <h2 class="editor-title">
            {{ editingZoneId ? 'ویرایش مشخصات حریم' : 'تعریف و ذخیره حریم جدید' }}
          </h2>
          <button
            v-if="editingZoneId"
            type="button"
            class="btn-link-reset"
            @click="resetForm"
          >
            انصراف از ویرایش
          </button>
        </div>

        <form class="editor-form" @submit.prevent="handleSaveZone">
          <div class="form-field">
            <label class="field-label">نام حریم / محدوده <span class="req">*</span></label>
            <input
              v-model="zoneName"
              type="text"
              class="standard-input"
              placeholder="مثلاً: هسته مرکزی بازار نادری"
              data-testid="zone-name-input"
              required
            />
          </div>

          <div class="form-field">
            <label class="field-label">منطقه شهرداری</label>
            <AutoCompleteSelect
              :model-value="zoneRegion"
              :options="regionOptions"
              test-id="zone-region-select"
              placeholder="جستجو و انتخاب منطقه..."
              @update:model-value="(val) => { zoneRegion = String(val || ''); }"
            />
          </div>

          <div class="form-field">
            <label class="field-label">رنگ نمایشی پایه حریم</label>
            <div class="color-swatches">
              <button
                v-for="c in colorPalette"
                :key="c.hex"
                type="button"
                class="color-swatch-btn"
                :class="{ active: zoneColor === c.hex }"
                :style="{ backgroundColor: c.hex }"
                :title="c.label"
                @click="zoneColor = c.hex"
              />
            </div>
          </div>

          <div class="form-field">
            <label class="field-label">نقشه‌های هدف (اعمال حریم و فرآیند حرارتی) <span class="req">*</span></label>
            <div class="target-maps-list">
              <label
                v-for="opt in targetMapOptions"
                :key="opt.key"
                class="checkbox-card"
                :class="{ checked: selectedTargetMaps.includes(opt.key) }"
              >
                <input
                  type="checkbox"
                  :checked="selectedTargetMaps.includes(opt.key)"
                  @change="toggleTargetMap(opt.key)"
                />
                <span>{{ opt.label }}</span>
              </label>
            </div>
          </div>

          <div class="form-field">
            <label class="field-label">توضیحات تکمیلی</label>
            <textarea
              v-model="zoneDescription"
              rows="2"
              class="standard-input"
              placeholder="توضیحات اختیاری درباره محدوده..."
              data-testid="zone-desc-input"
            />
          </div>

          <!-- Geometry status box -->
          <div class="geometry-status" :class="{ ready: drawnPolygonCoords.length >= 3 }">
            <CheckCircle2 v-if="drawnPolygonCoords.length >= 3" class="w-4 h-4 shrink-0" />
            <PenTool v-else class="w-4 h-4 shrink-0" />
            <span v-if="drawnPolygonCoords.length >= 3">
              پلی‌گون حریم آماده است ({{ fa(vertexCount) }} رأس جغرافیایی ثبت شده)
            </span>
            <span v-else>
              هنوز محدوده‌ای روی نقشه ترسیم نشده است. دکمه «شروع ترسیم حریم روی نقشه» را بزنید.
            </span>
          </div>

          <button
            type="submit"
            class="btn-save-zone"
            :disabled="!canSave"
            data-testid="btn-save-zone"
          >
            <Save class="w-4 h-4" />
            <span>{{ editingZoneId ? 'بروزرسانی حریم' : 'ذخیره داینامیک حریم' }}</span>
          </button>
        </form>
      </div>
    </div>

    <!-- Saved Dynamic Zones Table -->
    <div class="saved-zones-card shadow-card">
      <div class="saved-header">
        <h2 class="saved-title">فهرست حریم‌های ثبت‌شده ({{ fa(zonesStore.zones.length) }} مورد)</h2>
        <span v-if="zonesStore.lastSyncError" class="sync-warning-badge">
          {{ zonesStore.lastSyncError }}
        </span>
      </div>

      <div v-if="zonesStore.zones.length === 0" class="empty-zones-state">
        <Layers class="w-10 h-10 text-muted" />
        <p class="empty-title">هیچ حریم منطقه‌ای ثبت نشده است</p>
        <p class="empty-desc">
          تمام حریم‌های پیش‌فرض حذف شده‌اند. با استفاده از ابزار ترسیم نقشه در بالا، اولین حریم نظارتی خود را ایجاد کنید.
        </p>
      </div>

      <div v-else class="zones-table-wrap">
        <table class="zones-table">
          <thead>
            <tr>
              <th>نام حریم</th>
              <th>منطقه</th>
              <th>نقشه‌های فعال</th>
              <th>تعداد رئوس</th>
              <th>عملیات</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="zone in zonesStore.zones" :key="zone.id" :data-testid="`zone-row-${zone.id}`">
              <td>
                <div class="zone-name-cell">
                  <span class="zone-color-dot" :style="{ backgroundColor: zone.color }" />
                  <div>
                    <div class="zone-name-text">{{ zone.name }}</div>
                    <div v-if="zone.description" class="zone-desc-sub">{{ zone.description }}</div>
                  </div>
                </div>
              </td>
              <td>{{ zone.region }}</td>
              <td>
                <div class="map-badges-wrap">
                  <span
                    v-for="m in zone.targetMaps"
                    :key="m"
                    class="map-badge"
                  >
                    {{ getTargetMapBadgeLabel(m) }}
                  </span>
                </div>
              </td>
              <td>{{ fa(Math.max(0, zone.polygon.length - 1)) }} نقطه</td>
              <td>
                <div class="row-actions">
                  <button
                    type="button"
                    class="icon-action-btn"
                    title="نمایش روی نقشه"
                    @click="handleZoomToZone(zone)"
                  >
                    <Crosshair class="w-4 h-4" />
                  </button>
                  <button
                    type="button"
                    class="icon-action-btn"
                    title="ویرایش مشخصات"
                    @click="handleEditZone(zone)"
                  >
                    <Edit3 class="w-4 h-4" />
                  </button>
                  <button
                    type="button"
                    class="icon-action-btn danger"
                    title="حذف حریم"
                    @click="handleDeleteZone(zone)"
                  >
                    <Trash2 class="w-4 h-4" />
                  </button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  </div>
</template>

<style scoped lang="scss">
.zones-management-page {
  display: flex;
  flex-direction: column;
  gap: 1.25rem;
  width: 100%;
  max-width: 84rem;
  margin-inline: auto;
}

.page-header-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  padding: 1.25rem 1.5rem;
  border-radius: 1.25rem;
  background: var(--card);
  border: 1px solid var(--border);
}

.header-title-group {
  display: flex;
  align-items: center;
  gap: 0.875rem;
}

.header-icon-badge {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 3rem;
  height: 3rem;
  border-radius: 0.875rem;
  background: rgba(37, 99, 235, 0.12);
  color: #2563eb;
  flex-shrink: 0;
}

.page-title {
  font-size: 1.15rem;
  font-weight: 800;
  color: var(--foreground);
  margin: 0 0 0.25rem 0;
}

.page-subtitle {
  font-size: 0.82rem;
  color: var(--muted-foreground);
  margin: 0;
}

.stat-pill {
  display: inline-flex;
  align-items: center;
  gap: 0.45rem;
  padding: 0.5rem 0.9rem;
  border-radius: 999px;
  background: var(--muted);
  font-size: 0.82rem;
  color: var(--foreground);
}

.zones-workspace-grid {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: 1.25rem;

  @media (min-width: 1024px) {
    grid-template-columns: minmax(0, 1.55fr) minmax(0, 1fr);
  }
}

.map-panel,
.editor-panel,
.saved-zones-card {
  background: var(--card);
  border: 1px solid var(--border);
  border-radius: 1.25rem;
  overflow: hidden;
}

.map-toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 0.625rem;
  padding: 0.875rem 1rem;
  border-bottom: 1px solid var(--border);
  background: var(--muted);
}

.toolbar-left {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.5rem;
}

.btn-draw-primary {
  display: inline-flex;
  align-items: center;
  gap: 0.45rem;
  padding: 0.5rem 1rem;
  border-radius: 0.75rem;
  border: none;
  background: #2563eb;
  color: #ffffff;
  font-size: 0.82rem;
  font-weight: 700;
  cursor: pointer;
  transition: background-color 0.2s ease;

  &:hover {
    background: #1d4ed8;
  }
}

.btn-draw-cancel {
  display: inline-flex;
  align-items: center;
  gap: 0.45rem;
  padding: 0.5rem 1rem;
  border-radius: 0.75rem;
  border: none;
  background: #dc2626;
  color: #ffffff;
  font-size: 0.82rem;
  font-weight: 700;
  cursor: pointer;
}

.btn-secondary {
  display: inline-flex;
  align-items: center;
  gap: 0.4rem;
  padding: 0.45rem 0.85rem;
  border-radius: 0.75rem;
  border: 1px solid var(--border);
  background: var(--card);
  color: var(--foreground);
  font-size: 0.8rem;
  font-weight: 600;
  cursor: pointer;

  &:hover {
    background: var(--accent);
  }
}

.drawing-guide-banner {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  padding: 0.65rem 1rem;
  background: rgba(37, 99, 235, 0.1);
  color: #1d4ed8;
  font-size: 0.8rem;
  border-bottom: 1px solid rgba(37, 99, 235, 0.2);
}

.editor-panel {
  padding: 1.25rem;
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.editor-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.5rem;
}

.editor-title {
  font-size: 1rem;
  font-weight: 800;
  color: var(--foreground);
  margin: 0;
}

.btn-link-reset {
  background: none;
  border: none;
  color: #dc2626;
  font-size: 0.78rem;
  font-weight: 700;
  cursor: pointer;
}

.editor-form {
  display: flex;
  flex-direction: column;
  gap: 0.9rem;
}

.form-field {
  display: flex;
  flex-direction: column;
  gap: 0.4rem;
}

.field-label {
  font-size: 0.8rem;
  font-weight: 700;
  color: var(--foreground);

  .req {
    color: #dc2626;
  }
}

.standard-input {
  width: 100%;
  padding: 0.6rem 0.8rem;
  border-radius: 0.75rem;
  border: 1px solid var(--border);
  background: var(--background);
  color: var(--foreground);
  font-size: 0.85rem;
  font-family: inherit;
  box-sizing: border-box;

  &:focus {
    outline: none;
    border-color: #2563eb;
  }
}

.color-swatches {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
}

.color-swatch-btn {
  width: 1.85rem;
  height: 1.85rem;
  border-radius: 999px;
  border: 2px solid transparent;
  cursor: pointer;
  transition: transform 0.15s ease;

  &.active {
    transform: scale(1.15);
    border-color: var(--foreground);
    box-shadow: 0 0 0 2px var(--card);
  }
}

.target-maps-list {
  display: flex;
  flex-direction: column;
  gap: 0.45rem;
}

.checkbox-card {
  display: flex;
  align-items: center;
  gap: 0.55rem;
  padding: 0.55rem 0.75rem;
  border-radius: 0.75rem;
  border: 1px solid var(--border);
  background: var(--background);
  font-size: 0.8rem;
  color: var(--foreground);
  cursor: pointer;

  &.checked {
    border-color: #2563eb;
    background: rgba(37, 99, 235, 0.06);
  }
}

.geometry-status {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  padding: 0.7rem 0.85rem;
  border-radius: 0.75rem;
  background: rgba(217, 119, 6, 0.1);
  color: #b45309;
  font-size: 0.78rem;
  font-weight: 600;

  &.ready {
    background: rgba(5, 150, 105, 0.1);
    color: #047857;
  }
}

.btn-save-zone {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 0.5rem;
  padding: 0.75rem 1rem;
  border-radius: 0.85rem;
  border: none;
  background: #059669;
  color: #ffffff;
  font-size: 0.88rem;
  font-weight: 700;
  cursor: pointer;
  transition: background-color 0.2s ease;

  &:hover:not(:disabled) {
    background: #047857;
  }

  &:disabled {
    opacity: 0.5;
    cursor: not-allowed;
  }
}

.saved-zones-card {
  padding: 1.25rem;
}

.saved-header {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 0.5rem;
  margin-bottom: 1rem;
}

.saved-title {
  font-size: 1rem;
  font-weight: 800;
  color: var(--foreground);
  margin: 0;
}

.sync-warning-badge {
  font-size: 0.75rem;
  padding: 0.25rem 0.65rem;
  border-radius: 999px;
  background: rgba(217, 119, 6, 0.12);
  color: #b45309;
}

.empty-zones-state {
  display: flex;
  flex-direction: column;
  align-items: center;
  text-align: center;
  padding: 2.5rem 1rem;
  gap: 0.45rem;

  .empty-title {
    font-weight: 700;
    color: var(--foreground);
    margin: 0;
  }

  .empty-desc {
    font-size: 0.82rem;
    color: var(--muted-foreground);
    margin: 0;
    max-width: 30rem;
  }
}

.zones-table-wrap {
  overflow-x: auto;
}

.zones-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 0.83rem;

  th,
  td {
    padding: 0.75rem 0.85rem;
    text-align: right;
    border-bottom: 1px solid var(--border);
  }

  th {
    font-weight: 700;
    color: var(--muted-foreground);
    background: var(--muted);
  }
}

.zone-name-cell {
  display: flex;
  align-items: center;
  gap: 0.6rem;
}

.zone-color-dot {
  width: 0.85rem;
  height: 0.85rem;
  border-radius: 999px;
  flex-shrink: 0;
}

.zone-name-text {
  font-weight: 700;
  color: var(--foreground);
}

.zone-desc-sub {
  font-size: 0.74rem;
  color: var(--muted-foreground);
}

.map-badges-wrap {
  display: flex;
  flex-wrap: wrap;
  gap: 0.35rem;
}

.map-badge {
  padding: 0.2rem 0.55rem;
  border-radius: 999px;
  background: rgba(37, 99, 235, 0.1);
  color: #2563eb;
  font-size: 0.72rem;
  font-weight: 600;
}

.row-actions {
  display: flex;
  align-items: center;
  gap: 0.35rem;
}

.icon-action-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 2rem;
  height: 2rem;
  border-radius: 0.5rem;
  border: 1px solid var(--border);
  background: var(--background);
  color: var(--foreground);
  cursor: pointer;

  &:hover {
    background: var(--muted);
  }

  &.danger {
    color: #dc2626;
    &:hover {
      background: rgba(220, 38, 38, 0.1);
    }
  }
}
</style>
