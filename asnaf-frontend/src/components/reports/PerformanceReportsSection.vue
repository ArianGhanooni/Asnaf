<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { UserCheck, MapPin, Building2, Navigation } from 'lucide-vue-next';
import type { UnionPerformanceReportItemDTO } from 'src/api/dashboardApi';
import type {
  InspectorGpsPresenceRow,
  InspectorPerformanceRow,
  ReportTabKey,
} from 'src/types/reports';
import { fa } from 'src/utils/fa';
import ReportPaginationBar from 'src/components/reports/ReportPaginationBar.vue';
import { useServerReportTable, type ReportTableFilters } from 'src/composables/useServerReportTable';

interface Props {
  readonly activeTab: ReportTabKey;
  readonly filters?: ReportTableFilters;
  readonly inspectorPerformance: InspectorPerformanceRow[];
  readonly inspectorGpsRows: InspectorGpsPresenceRow[];
  readonly unionPerformances: UnionPerformanceReportItemDTO[];
}

const props = defineProps<Props>();

const unionsTable = useServerReportTable<UnionPerformanceReportItemDTO>(
  'unions_performance',
  () => props.filters ?? {},
  10,
  () => props.activeTab === 'unions_performance',
);

const insPerfPage = ref(1);
const insPerfPageSize = ref(10);
const insPerfTotalPages = computed(() => Math.max(1, Math.ceil(props.inspectorPerformance.length / insPerfPageSize.value)));
const pagedInspectorPerf = computed(() => {
  const start = (insPerfPage.value - 1) * insPerfPageSize.value;
  return props.inspectorPerformance.slice(start, start + insPerfPageSize.value);
});

const insGpsPage = ref(1);
const insGpsPageSize = ref(10);
const insGpsTotalPages = computed(() => Math.max(1, Math.ceil(props.inspectorGpsRows.length / insGpsPageSize.value)));
const pagedInspectorGps = computed(() => {
  const start = (insGpsPage.value - 1) * insGpsPageSize.value;
  return props.inspectorGpsRows.slice(start, start + insGpsPageSize.value);
});

watch(() => props.inspectorPerformance.length, () => { insPerfPage.value = 1; });
watch(() => props.inspectorGpsRows.length, () => { insGpsPage.value = 1; });

const maxUnionCases = computed(() => {
  let maxVal = 1;
  for (const u of props.unionPerformances) {
    if (u.totalShopsCount > maxVal) maxVal = u.totalShopsCount;
  }
  return maxVal;
});

function formatCoords(lat: number | null, lng: number | null): string {
  if (lat === null || lng === null) return 'ثبت نشده';
  return `${lat.toFixed(4)}, ${lng.toFixed(4)}`;
}
</script>

<template>
  <div class="report-section-wrap">
    <!-- TAB 5: INSPECTORS PERFORMANCE -->
    <template v-if="activeTab === 'inspectors'">
      <div class="section-heading">
        <div class="section-heading-main">
          <UserCheck class="w-4 h-4 text-emerald" />
          <h2>کارنامه و ارزیابی عملکرد بازرسان میدانی ({{ fa(inspectorPerformance.length) }} بازرس)</h2>
        </div>
      </div>

      <div class="table-wrap">
        <table class="report-table" data-testid="table-inspectors-performance">
          <thead>
            <tr>
              <th>نام بازرس</th>
              <th>پرونده‌های ثبتی</th>
              <th>مأموریت‌های تخصیصی</th>
              <th>اخطار ۷۲ ساعته</th>
              <th>پلمپ</th>
              <th>منع پیگیری</th>
              <th>مناطق تحت پوشش</th>
            </tr>
          </thead>
          <tbody>
            <tr v-if="inspectorPerformance.length === 0">
              <td colspan="7" class="empty-cell">اطلاعات عملکردی برای بازرسان یافت نشد.</td>
            </tr>
            <tr
              v-for="row in pagedInspectorPerf"
              :key="row.inspector"
              :data-testid="`row-inspector-${row.inspector}`"
            >
              <td data-label="نام بازرس" class="font-bold">{{ row.inspector }}</td>
              <td data-label="پرونده‌های ثبتی">{{ fa(row.totalUnits) }}</td>
              <td data-label="مأموریت‌ها">{{ fa(row.totalMissions) }}</td>
              <td data-label="اخطار ۷۲ ساعته">{{ fa(row.warningsCount) }}</td>
              <td data-label="پلمپ">{{ fa(row.sealedCount) }}</td>
              <td data-label="منع پیگیری">{{ fa(row.dismissedCount) }}</td>
              <td data-label="مناطق تحت پوشش">{{ row.regions }}</td>
            </tr>
          </tbody>
        </table>
      </div>

      <ReportPaginationBar
        :page="insPerfPage"
        :page-size="insPerfPageSize"
        :total-count="inspectorPerformance.length"
        :total-pages="insPerfTotalPages"
        test-id="inspectors-perf-pagination-bar"
        @update:page="(v) => { insPerfPage = v; }"
        @update:page-size="(v) => { insPerfPageSize = v; insPerfPage = 1; }"
      />
    </template>

    <!-- TAB 6: INSPECTOR GPS & WORKLOAD -->
    <template v-else-if="activeTab === 'inspector_gps'">
      <div class="section-heading">
        <div class="section-heading-main">
          <MapPin class="w-4 h-4 text-primary" />
          <h2>پایش حضور میدانی، وضعیت GPS و بار کاری بازرسان ({{ fa(inspectorGpsRows.length) }} نفر)</h2>
        </div>
      </div>

      <div class="table-wrap">
        <table class="report-table" data-testid="table-inspector-gps">
          <thead>
            <tr>
              <th>نام بازرس</th>
              <th>اتحادیه / رده</th>
              <th>شماره تماس</th>
              <th>وضعیت حضور GPS</th>
              <th>آخرین مختصات</th>
              <th>آخرین بروزرسانی موقعیت</th>
              <th>مأموریت‌های باز</th>
              <th>امتیاز</th>
            </tr>
          </thead>
          <tbody>
            <tr v-if="inspectorGpsRows.length === 0">
              <td colspan="8" class="empty-cell">اطلاعات بازرسی در سیستم یافت نشد.</td>
            </tr>
            <tr
              v-for="row in pagedInspectorGps"
              :key="row.inspectorId"
              :data-testid="`row-inspector-gps-${row.inspectorId}`"
            >
              <td data-label="نام بازرس" class="font-bold">
                <div class="inspector-name-cell">
                  <span>{{ row.fullName }}</span>
                  <span v-if="!row.isActive" class="stage-pill neutral">غیرفعال</span>
                </div>
              </td>
              <td data-label="اتحادیه / رده">{{ row.unionName }}</td>
              <td data-label="شماره تماس" class="mono-code">{{ row.phoneNumber }}</td>
              <td data-label="وضعیت GPS">
                <span v-if="row.isOnline" class="stage-pill emerald">آنلاین (لحظه‌ای)</span>
                <span v-else-if="row.hasActiveLocation" class="stage-pill">ثبت‌شده</span>
                <span v-else class="stage-pill neutral">بدون موقعیت</span>
              </td>
              <td data-label="آخرین مختصات">
                <span class="coord-chip">
                  <Navigation class="w-3 h-3" />
                  <span class="mono-code">{{ formatCoords(row.lastLatitude, row.lastLongitude) }}</span>
                </span>
              </td>
              <td data-label="آخرین بروزرسانی">{{ row.lastLocationAtPersian }}</td>
              <td data-label="مأموریت باز">
                <span class="stage-pill" :class="{ warn: row.activeMissionsCount > 5 }">
                  {{ fa(row.activeMissionsCount) }} پرونده
                </span>
              </td>
              <td data-label="امتیاز">{{ fa(row.score) }}</td>
            </tr>
          </tbody>
        </table>
      </div>

      <ReportPaginationBar
        :page="insGpsPage"
        :page-size="insGpsPageSize"
        :total-count="inspectorGpsRows.length"
        :total-pages="insGpsTotalPages"
        test-id="inspector-gps-pagination-bar"
        @update:page="(v) => { insGpsPage = v; }"
        @update:page-size="(v) => { insGpsPageSize = v; insGpsPage = 1; }"
      />
    </template>

    <!-- TAB 7: UNIONS PERFORMANCE COMPARISON -->
    <template v-else-if="activeTab === 'unions_performance'">
      <div class="section-heading">
        <div class="section-heading-main">
          <Building2 class="w-4 h-4 text-teal" />
          <h2>مقایسه و کارنامه عملکرد اتحادیه‌های صنفی ({{ fa(unionPerformances.length) }} اتحادیه)</h2>
        </div>
      </div>

      <div v-if="unionPerformances.length > 0" class="summary-bars-grid">
        <div
          v-for="u in unionPerformances.slice(0, 6)"
          :key="u.unionId"
          class="bar-row"
        >
          <div class="bar-meta">
            <span>{{ u.unionName }}</span>
            <span>
              {{ fa(u.totalShopsCount) }} پرونده | مختومه‌سازی: {{ fa(u.resolutionRatePercent) }}٪
            </span>
          </div>
          <div class="bar-track">
            <div
              class="bar-fill tone-emerald"
              :style="{
                width:
                  u.totalShopsCount > 0
                    ? `${Math.max(5, Math.round((u.totalShopsCount / maxUnionCases) * 100))}%`
                    : '0%',
              }"
            />
          </div>
        </div>
      </div>

      <div class="table-wrap">
        <table class="report-table" data-testid="table-unions-performance">
          <thead>
            <tr>
              <th>نام اتحادیه</th>
              <th>رسته</th>
              <th>رئیس اتحادیه</th>
              <th>بازرسان / کاربران</th>
              <th>کل پرونده‌ها</th>
              <th>مأموریت‌ها</th>
              <th>اخطار ۷۲ساعته</th>
              <th>اماکن</th>
              <th>پلمپ</th>
              <th>فک پلمپ / منع</th>
              <th>نرخ مختومه‌سازی</th>
            </tr>
          </thead>
          <tbody>
            <tr v-if="unionsTable.items.value.length === 0">
              <td colspan="11" class="empty-cell">اطلاعات عملکردی اتحادیه‌ها یافت نشد.</td>
            </tr>
            <tr
              v-for="u in unionsTable.items.value"
              :key="u.unionId"
              :data-testid="`row-union-perf-${u.unionId}`"
            >
              <td data-label="نام اتحادیه" class="font-bold">{{ u.unionName }}</td>
              <td data-label="رسته">{{ u.categoryTitle }}</td>
              <td data-label="رئیس اتحادیه">{{ u.presidentName }}</td>
              <td data-label="بازرسان / کاربران">
                {{ fa(u.activeInspectorsCount) }} بازرس / {{ fa(u.unionUsersCount) }} کاربر
              </td>
              <td data-label="کل پرونده‌ها">{{ fa(u.totalShopsCount) }}</td>
              <td data-label="مأموریت‌ها">{{ fa(u.totalMissionsCount) }}</td>
              <td data-label="اخطار ۷۲ ساعته">{{ fa(u.warnings72hCount) }}</td>
              <td data-label="اماکن">{{ fa(u.amakenCount) }}</td>
              <td data-label="پلمپ">
                <span class="stage-pill purple">{{ fa(u.sealedCount) }}</span>
              </td>
              <td data-label="فک / منع">
                {{ fa(u.unsealedCount) }} فک / {{ fa(u.dismissedCount) }} منع
              </td>
              <td data-label="نرخ مختومه‌سازی">
                <span class="stage-pill emerald">{{ fa(u.resolutionRatePercent) }}٪</span>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <ReportPaginationBar
        :page="unionsTable.page.value"
        :page-size="unionsTable.pageSize.value"
        :total-count="unionsTable.totalCount.value"
        :total-pages="unionsTable.totalPages.value"
        :loading="unionsTable.loading.value"
        test-id="unions-perf-pagination-bar"
        @update:page="(v) => { unionsTable.page.value = v; }"
        @update:page-size="(v) => { unionsTable.pageSize.value = v; }"
      />
    </template>
  </div>
</template>

<style scoped lang="scss">
@use './_reports-shared.scss';

.font-bold {
  font-weight: 700;
}

.text-emerald {
  color: #059669;
}

.text-teal {
  color: #0d9488;
}

.inspector-name-cell {
  display: inline-flex;
  align-items: center;
  gap: 0.4rem;
  flex-wrap: wrap;
}

.coord-chip {
  display: inline-flex;
  align-items: center;
  gap: 0.3rem;
  color: var(--muted-foreground);
}
</style>
