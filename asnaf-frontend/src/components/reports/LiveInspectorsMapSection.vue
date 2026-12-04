<script setup lang="ts">
import { ref, computed, onMounted, onBeforeUnmount, nextTick } from 'vue';
import { Radio, RefreshCw, MapPin, UserCheck, Building2 } from 'lucide-vue-next';
import type { InspectorMonitoringDTO } from 'src/api/inspectorsApi';
import type { Mission, Unit } from 'src/types/asnaf';
import NeshanMonitoringMap from 'src/components/map/NeshanMonitoringMap.vue';
import { isValidCoordinate } from 'src/utils/ahvazNeighborhoods';
import { formatGregorianToJalali } from 'src/utils/jalali';
import { fa } from 'src/utils/fa';
import ReportPaginationBar from 'src/components/reports/ReportPaginationBar.vue';
import { useServerReportTable, type ReportTableFilters } from 'src/composables/useServerReportTable';

interface Props {
  readonly filters?: ReportTableFilters;
  readonly inspectors: InspectorMonitoringDTO[];
  readonly missions: Mission[];
  readonly units: Unit[];
  readonly onRefreshInspectors: () => Promise<void>;
}

const props = defineProps<Props>();

const liveInspectorsTable = useServerReportTable<InspectorMonitoringDTO>(
  'live_inspectors',
  () => props.filters ?? {},
  10,
);

const selectedInspectorId = ref<string | null>(null);
const refreshing = ref(false);
const showUnitsOnMap = ref(false);
const showMissionsOnMap = ref(false);
const lastSyncAt = ref<string>('');
const POLL_MS = 5_000;
let pollTimer: ReturnType<typeof setInterval> | null = null;

const onlineInspectors = computed(() =>
  props.inspectors.filter(
    (ins) =>
      ins.isOnline === true &&
      typeof ins.lastLatitude === 'number' &&
      typeof ins.lastLongitude === 'number' &&
      isValidCoordinate(ins.lastLatitude, ins.lastLongitude),
  ),
);

async function refreshLive(silent = true): Promise<void> {
  if (!silent) refreshing.value = true;
  try {
    await props.onRefreshInspectors();
    lastSyncAt.value = new Intl.DateTimeFormat('fa-IR', {
      hour: '2-digit',
      minute: '2-digit',
      second: '2-digit',
      hour12: false,
    }).format(new Date());
  } finally {
    if (!silent) refreshing.value = false;
  }
}

async function selectInspectorChip(ins: InspectorMonitoringDTO): Promise<void> {
  if (selectedInspectorId.value === ins.inspectorId) {
    selectedInspectorId.value = null;
    await nextTick();
  }
  selectedInspectorId.value = ins.inspectorId;
}

function handleMapInspectorSelect(ins: InspectorMonitoringDTO): void {
  selectedInspectorId.value = ins.inspectorId;
}

onMounted(() => {
  void refreshLive(true);
  pollTimer = setInterval(() => {
    if (typeof document !== 'undefined' && document.visibilityState === 'hidden') return;
    void refreshLive(true);
  }, POLL_MS);
});

onBeforeUnmount(() => {
  if (pollTimer !== null) {
    clearInterval(pollTimer);
    pollTimer = null;
  }
});
</script>

<template>
  <div class="live-inspectors-section" data-testid="live-inspectors-map-section">
    <div class="section-heading">
      <div class="section-heading-main">
        <Radio class="w-4 h-4 text-emerald-600" />
        <h2>رویت وضعیت زنده موقعیت بازرسان بر روی نقشه نشان</h2>
        <span class="live-pill">
          <span class="live-dot" />
          {{ fa(onlineInspectors.length) }} بازرس آنلاین
        </span>
        <span v-if="lastSyncAt" class="sync-time-text">
          آخرین همگام‌سازی: {{ fa(lastSyncAt) }}
        </span>
      </div>

      <div class="section-sub-actions">
        <label class="map-layer-toggle">
          <input v-model="showMissionsOnMap" type="checkbox" />
          <span>نمایش ماموریت‌ها</span>
        </label>
        <label class="map-layer-toggle">
          <input v-model="showUnitsOnMap" type="checkbox" />
          <span>نمایش واحدهای صنفی</span>
        </label>
        <button
          type="button"
          class="btn-refresh-live"
          :disabled="refreshing"
          data-testid="btn-refresh-live-report-map"
          @click="refreshLive(false)"
        >
          <RefreshCw class="w-3.5 h-3.5" :class="{ 'spin-icon': refreshing }" />
          <span>بروزرسانی</span>
        </button>
      </div>
    </div>

    <!-- Online Inspector Chips -->
    <div class="online-chips-bar">
      <button
        v-for="ins in onlineInspectors"
        :key="ins.inspectorId"
        type="button"
        class="inspector-chip"
        :class="{ active: selectedInspectorId === ins.inspectorId }"
        @click="selectInspectorChip(ins)"
      >
        <span class="chip-dot" />
        <span>{{ ins.fullName }}</span>
        <span v-if="ins.unionName" class="chip-union">({{ ins.unionName }})</span>
      </button>
      <span v-if="onlineInspectors.length === 0" class="no-online-note">
        در حال حاضر بازرسی موقعیت GPS فعال روی نقشه ارسال نکرده است.
      </span>
    </div>

    <!-- Neshan Live Map -->
    <div class="neshan-map-frame">
      <NeshanMonitoringMap
        :missions="showMissionsOnMap ? missions : []"
        :units="showUnitsOnMap ? units : []"
        :inspectors="onlineInspectors"
        :selected-inspector-id="selectedInspectorId"
        :auto-fit-inspectors="true"
        height="540px"
        @select-inspector="handleMapInspectorSelect"
      />
    </div>

    <!-- Inspectors Live Status Table -->
    <div class="table-wrap" tabindex="0" role="region" aria-label="وضعیت زنده بازرسان">
      <table class="report-table" data-testid="table-live-inspectors-status">
        <thead>
          <tr>
            <th>نام بازرس</th>
            <th>اتحادیه</th>
            <th>وضعیت آنلاین</th>
            <th>مختصات GPS</th>
            <th>آخرین بروزرسانی</th>
            <th>ماموریت‌های فعال</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="liveInspectorsTable.items.value.length === 0">
            <td colspan="6" class="empty-cell">بازرسی مطابق با فیلترهای انتخابی یافت نشد.</td>
          </tr>
          <tr
            v-for="ins in liveInspectorsTable.items.value"
            :key="ins.inspectorId"
            :class="{ 'row-highlighted': selectedInspectorId === ins.inspectorId }"
            @click="ins.isOnline && selectInspectorChip(ins)"
          >
            <td data-label="نام بازرس">
              <div class="cell-with-icon">
                <UserCheck class="w-3.5 h-3.5 text-primary" />
                <span>{{ ins.fullName }}</span>
              </div>
            </td>
            <td data-label="اتحادیه">
              <div class="cell-with-icon">
                <Building2 class="w-3.5 h-3.5 text-muted" />
                <span>{{ ins.unionName || '—' }}</span>
              </div>
            </td>
            <td data-label="وضعیت آنلاین">
              <span class="status-badge" :class="ins.isOnline ? 'is-online' : 'is-offline'">
                {{ ins.isOnline ? 'آنلاین (برخط)' : 'آفلاین' }}
              </span>
            </td>
            <td data-label="مختصات GPS" dir="ltr">
              <span v-if="typeof ins.lastLatitude === 'number' && typeof ins.lastLongitude === 'number'">
                {{ ins.lastLatitude.toFixed(5) }}, {{ ins.lastLongitude.toFixed(5) }}
              </span>
              <span v-else>—</span>
            </td>
            <td data-label="آخرین بروزرسانی">{{ ins.lastLocationAt ? fa(formatGregorianToJalali(ins.lastLocationAt)) : '—' }}</td>
            <td data-label="ماموریت‌های فعال">{{ fa(ins.activeMissionsCount ?? 0) }}</td>
          </tr>
        </tbody>
      </table>
    </div>

    <ReportPaginationBar
      :page="liveInspectorsTable.page.value"
      :page-size="liveInspectorsTable.pageSize.value"
      :total-count="liveInspectorsTable.totalCount.value"
      :total-pages="liveInspectorsTable.totalPages.value"
      :loading="liveInspectorsTable.loading.value"
      test-id="live-inspectors-pagination-bar"
      @update:page="(v) => { liveInspectorsTable.page.value = v; }"
      @update:page-size="(v) => { liveInspectorsTable.pageSize.value = v; }"
    />
  </div>
</template>

<style scoped lang="scss">
.live-inspectors-section {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.section-heading {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
}

.section-heading-main {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.65rem;

  h2 {
    margin: 0;
    font-size: 1rem;
    font-weight: 700;
    color: var(--foreground);
  }
}

.live-pill {
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  padding: 0.2rem 0.6rem;
  border-radius: 9999px;
  background: rgba(16, 185, 129, 0.12);
  color: #059669;
  font-size: 0.75rem;
  font-weight: 600;
}

.live-dot,
.chip-dot {
  width: 0.45rem;
  height: 0.45rem;
  border-radius: 9999px;
  background: #10b981;
}

.sync-time-text {
  font-size: 0.74rem;
  color: var(--muted-foreground);
}

.section-sub-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.75rem;
}

.map-layer-toggle {
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  font-size: 0.78rem;
  color: var(--muted-foreground);
  cursor: pointer;
}

.btn-refresh-live {
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  padding: 0.38rem 0.8rem;
  border-radius: 0.65rem;
  border: 1px solid var(--border);
  background: var(--card);
  color: var(--foreground);
  font-size: 0.78rem;
  font-weight: 600;
  cursor: pointer;

  &:hover:not(:disabled) {
    border-color: var(--primary);
    color: var(--primary);
  }

  &:disabled {
    opacity: 0.6;
    cursor: not-allowed;
  }
}

.online-chips-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.5rem;
}

.inspector-chip {
  display: inline-flex;
  align-items: center;
  gap: 0.4rem;
  padding: 0.35rem 0.75rem;
  border-radius: 9999px;
  border: 1px solid var(--border);
  background: var(--muted);
  color: var(--foreground);
  font-size: 0.76rem;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover,
  &.active {
    border-color: #0891b2;
    background: rgba(8, 145, 178, 0.12);
    color: #0e7490;
  }
}

.chip-union {
  font-weight: 400;
  color: var(--muted-foreground);
}

.no-online-note {
  font-size: 0.8rem;
  color: var(--muted-foreground);
}

.neshan-map-frame {
  border-radius: 1rem;
  overflow: hidden;
  border: 1px solid var(--border);
}

.table-wrap {
  overflow-x: auto;
}

.report-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 0.82rem;

  th,
  td {
    padding: 0.65rem 0.75rem;
    border-bottom: 1px solid var(--border);
    text-align: right;
  }

  th {
    font-weight: 700;
    color: var(--muted-foreground);
    background: var(--muted);
  }

  tr.row-highlighted {
    background: rgba(8, 145, 178, 0.08);
  }
}

.cell-with-icon {
  display: inline-flex;
  align-items: center;
  gap: 0.4rem;
}

.status-badge {
  display: inline-flex;
  padding: 0.15rem 0.55rem;
  border-radius: 9999px;
  font-size: 0.73rem;
  font-weight: 600;

  &.is-online {
    background: rgba(16, 185, 129, 0.14);
    color: #059669;
  }

  &.is-offline {
    background: rgba(100, 116, 139, 0.14);
    color: #64748b;
  }
}

.empty-cell {
  text-align: center !important;
  color: var(--muted-foreground);
  padding: 1.5rem !important;
}

.spin-icon {
  animation: live-spin 0.9s linear infinite;
}

@keyframes live-spin {
  from { transform: rotate(0deg); }
  to { transform: rotate(360deg); }
}
</style>
