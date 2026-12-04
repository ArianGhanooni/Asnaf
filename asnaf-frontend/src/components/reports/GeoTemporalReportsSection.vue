<script setup lang="ts">
import { computed } from 'vue';
import { Map as MapIcon, Filter as FilterIcon, TrendingUp, AlertTriangle, CheckCircle2 } from 'lucide-vue-next';
import type {
  CaseSlaAgingReportItemDTO,
  LifecycleFunnelStageDTO,
  NeighborhoodCoverageReportItemDTO,
} from 'src/api/dashboardApi';
import type { MonthlyTrendDisplayRow, ReportTabKey, StageLabelResolver } from 'src/types/reports';
import { fa } from 'src/utils/fa';
import ReportPaginationBar from 'src/components/reports/ReportPaginationBar.vue';
import { useServerReportTable, type ReportTableFilters } from 'src/composables/useServerReportTable';

interface Props {
  readonly activeTab: ReportTabKey;
  readonly filters?: ReportTableFilters;
  readonly neighborhoodCoverages: NeighborhoodCoverageReportItemDTO[];
  readonly onlyUncoveredNeighborhoods: boolean;
  readonly funnelStages: LifecycleFunnelStageDTO[];
  readonly slaAgingItems: CaseSlaAgingReportItemDTO[];
  readonly onlySlaBreached: boolean;
  readonly monthlyTrends: MonthlyTrendDisplayRow[];
  readonly getStageLabel: StageLabelResolver;
}

const props = defineProps<Props>();

const emit = defineEmits<{
  (e: 'update:onlyUncoveredNeighborhoods', val: boolean): void;
  (e: 'update:onlySlaBreached', val: boolean): void;
}>();

const regionalTable = useServerReportTable<NeighborhoodCoverageReportItemDTO>(
  'regional_coverage',
  () => props.filters ?? {},
  10,
  () => props.activeTab === 'regional_coverage',
);

const slaTable = useServerReportTable<CaseSlaAgingReportItemDTO>(
  'sla_aging',
  () => props.filters ?? {},
  10,
  () => props.activeTab === 'sla_funnel',
);

const monthlyTable = useServerReportTable<MonthlyTrendDisplayRow>(
  'monthly_trends',
  () => props.filters ?? {},
  10,
  () => props.activeTab === 'monthly_trends',
);

const maxNeighborhoodHeat = computed(() => {
  let maxVal = 1;
  for (const n of props.neighborhoodCoverages) {
    const score = n.totalMissions + n.totalShops;
    if (score > maxVal) maxVal = score;
  }
  return maxVal;
});

const maxMonthlyMissions = computed(() => {
  let maxVal = 1;
  for (const m of props.monthlyTrends) {
    if (m.missionCount > maxVal) maxVal = m.missionCount;
  }
  return maxVal;
});

function formatDurationFa(hours: number): string {
  if (hours <= 0) return 'کمتر از ۱ ساعت';
  if (hours < 24) return `${fa(hours)} ساعت`;
  const days = Math.floor(hours / 24);
  const remHours = hours % 24;
  return remHours > 0 ? `${fa(days)} روز و ${fa(remHours)} ساعت` : `${fa(days)} روز`;
}
</script>

<template>
  <div class="report-section-wrap">
    <!-- TAB 8: REGIONAL & NEIGHBORHOOD COVERAGE -->
    <template v-if="activeTab === 'regional_coverage'">
      <div class="section-heading">
        <div class="section-heading-main">
          <MapIcon class="w-4 h-4 text-primary" />
          <h2>گزارش پوشش جغرافیایی مناطق و محلات اهواز ({{ fa(neighborhoodCoverages.length) }} محله)</h2>
        </div>
        <div class="section-sub-actions">
          <button
            type="button"
            class="toggle-chip"
            :class="{ active: onlyUncoveredNeighborhoods }"
            data-testid="btn-toggle-uncovered-neighborhoods"
            @click="emit('update:onlyUncoveredNeighborhoods', !onlyUncoveredNeighborhoods)"
          >
            <AlertTriangle class="w-3.5 h-3.5" />
            <span>فقط محلات بدون پوشش بازرسی</span>
          </button>
        </div>
      </div>

      <div v-if="neighborhoodCoverages.length > 0 && !onlyUncoveredNeighborhoods" class="summary-bars-grid">
        <div
          v-for="n in neighborhoodCoverages.slice(0, 8)"
          :key="n.neighborhoodId"
          class="bar-row"
        >
          <div class="bar-meta">
            <span>{{ n.neighborhoodName }} ({{ n.districtName }})</span>
            <span>{{ fa(n.totalMissions) }} مأموریت / {{ fa(n.totalShops) }} پرونده</span>
          </div>
          <div class="bar-track">
            <div
              class="bar-fill"
              :style="{
                width:
                  n.totalMissions + n.totalShops > 0
                    ? `${Math.max(4, Math.round(((n.totalMissions + n.totalShops) / maxNeighborhoodHeat) * 100))}%`
                    : '0%',
              }"
            />
          </div>
        </div>
      </div>

      <div class="table-wrap">
        <table class="report-table" data-testid="table-regional-coverage">
          <thead>
            <tr>
              <th>نام محله</th>
              <th>منطقه شهرداری</th>
              <th>وضعیت پوشش</th>
              <th>تعداد مأموریت</th>
              <th>واحدهای ثبتی</th>
              <th>اخطارها</th>
              <th>پلمپ</th>
              <th>بازرسان فعال</th>
              <th>آخرین سرکشی</th>
            </tr>
          </thead>
          <tbody>
            <tr v-if="regionalTable.items.value.length === 0">
              <td colspan="9" class="empty-cell">محله‌ای مطابق با فیلترهای انتخابی یافت نشد.</td>
            </tr>
            <tr
              v-for="n in regionalTable.items.value"
              :key="n.neighborhoodId"
              :data-testid="`row-neighborhood-${n.neighborhoodId}`"
            >
              <td data-label="نام محله" class="font-bold">{{ n.neighborhoodName }}</td>
              <td data-label="منطقه">{{ n.districtName }}</td>
              <td data-label="وضعیت پوشش">
                <span v-if="n.isCovered" class="stage-pill emerald">دارای پوشش</span>
                <span v-else class="stage-pill danger">بدون پوشش بازرسی</span>
              </td>
              <td data-label="مأموریت‌ها">{{ fa(n.totalMissions) }}</td>
              <td data-label="واحدهای ثبتی">{{ fa(n.totalShops) }}</td>
              <td data-label="اخطارها">{{ fa(n.warningsCount) }}</td>
              <td data-label="پلمپ">{{ fa(n.sealedCount) }}</td>
              <td data-label="بازرسان">{{ fa(n.assignedInspectorsCount) }}</td>
              <td data-label="آخرین سرکشی">{{ fa(n.lastInspectionDatePersian) }}</td>
            </tr>
          </tbody>
        </table>
      </div>

      <ReportPaginationBar
        :page="regionalTable.page.value"
        :page-size="regionalTable.pageSize.value"
        :total-count="regionalTable.totalCount.value"
        :total-pages="regionalTable.totalPages.value"
        :loading="regionalTable.loading.value"
        test-id="regional-coverage-pagination-bar"
        @update:page="(v) => { regionalTable.page.value = v; }"
        @update:page-size="(v) => { regionalTable.pageSize.value = v; }"
      />
    </template>

    <!-- TAB 9: SLA AGING & CONVERSION FUNNEL -->
    <template v-else-if="activeTab === 'sla_funnel'">
      <div class="sub-cards-split">
        <!-- Lifecycle Funnel Block -->
        <div class="sub-block-card">
          <div class="section-heading">
            <div class="section-heading-main">
              <FilterIcon class="w-4 h-4 text-primary" />
              <h2>قیف تبدیل مراحل پرونده‌های صنفی</h2>
            </div>
          </div>

          <div v-if="funnelStages.length > 0" class="funnel-grid" data-testid="funnel-stages-grid">
            <div
              v-for="(stage, idx) in funnelStages"
              :key="stage.stageKey"
              class="funnel-step-card"
            >
              <div class="funnel-step-top">
                <span class="funnel-step-index">{{ fa(idx + 1) }}</span>
                <span class="funnel-step-title">{{ stage.stageTitle }}</span>
                <span class="funnel-step-pct">{{ fa(stage.conversionPercent) }}٪</span>
              </div>
              <div class="bar-track">
                <div
                  class="bar-fill"
                  :class="{ 'tone-emerald': stage.stageKey === 'resolved', 'tone-amber': stage.stageKey === 'warning_72h', 'tone-red': stage.stageKey === 'sealed' }"
                  :style="{
                    width:
                      stage.conversionPercent > 0
                        ? `${Math.min(100, Math.max(4, stage.conversionPercent))}%`
                        : '0%',
                  }"
                />
              </div>
              <div class="funnel-step-meta">
                <span>تعداد: <strong>{{ fa(stage.casesCount) }}</strong> پرونده</span>
                <span v-if="stage.avgDurationHours > 0">
                  میانگین زمان: {{ formatDurationFa(stage.avgDurationHours) }}
                </span>
              </div>
            </div>
          </div>
        </div>

        <!-- SLA Aging Table Block -->
        <div class="sub-block-card">
          <div class="section-heading">
            <div class="section-heading-main">
              <AlertTriangle class="w-4 h-4 text-amber" />
              <h2>پایش رسوب و تاخیر پرونده‌ها (SLA Aging — {{ fa(slaAgingItems.length) }} پرونده باز)</h2>
            </div>
            <div class="section-sub-actions">
              <button
                type="button"
                class="toggle-chip"
                :class="{ active: onlySlaBreached }"
                data-testid="btn-toggle-sla-breached"
                @click="emit('update:onlySlaBreached', !onlySlaBreached)"
              >
                <AlertTriangle class="w-3.5 h-3.5" />
                <span>فقط پرونده‌های دارای تخطی SLA</span>
              </button>
            </div>
          </div>

          <div class="table-wrap">
            <table class="report-table" data-testid="table-sla-aging">
              <thead>
                <tr>
                  <th>واحد صنفی</th>
                  <th>متصدی</th>
                  <th>اتحادیه</th>
                  <th>بازرس</th>
                  <th>مرحله فعلی</th>
                  <th>تاریخ ورود به مرحله</th>
                  <th>مدت ماندگاری</th>
                  <th>وضعیت مهلت (SLA)</th>
                </tr>
              </thead>
              <tbody>
                <tr v-if="slaTable.items.value.length === 0">
                  <td colspan="8" class="empty-cell">پرونده باز یا رسوبی مطابق فیلترها یافت نشد.</td>
                </tr>
                <tr
                  v-for="item in slaTable.items.value"
                  :key="item.shopId"
                  :data-testid="`row-sla-${item.shopId}`"
                >
                  <td data-label="واحد صنفی" class="font-bold">{{ item.shopName }}</td>
                  <td data-label="متصدی">{{ item.operatorName || '—' }}</td>
                  <td data-label="اتحادیه">{{ item.unionName }}</td>
                  <td data-label="بازرس">{{ item.inspectorName }}</td>
                  <td data-label="مرحله فعلی">
                    <span class="stage-pill">{{ getStageLabel(item.currentStatus) }}</span>
                  </td>
                  <td data-label="تاریخ ورود">{{ fa(item.stageEnteredAtPersian) }}</td>
                  <td data-label="مدت ماندگاری">
                    {{ formatDurationFa(item.hoursInCurrentStage) }}
                    <span class="sla-limit-hint">(سقف: {{ fa(item.slaThresholdHours) }} ساعت)</span>
                  </td>
                  <td data-label="وضعیت SLA">
                    <span v-if="item.severity === 'critical'" class="stage-pill danger">تاخیر بحرانی</span>
                    <span v-else-if="item.isBreached || item.severity === 'warning'" class="stage-pill warn">نزدیک / تخطی از مهلت</span>
                    <span v-else class="stage-pill emerald">
                      <CheckCircle2 class="w-3 h-3" />
                      در مهلت مجاز
                    </span>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>

          <ReportPaginationBar
            :page="slaTable.page.value"
            :page-size="slaTable.pageSize.value"
            :total-count="slaTable.totalCount.value"
            :total-pages="slaTable.totalPages.value"
            :loading="slaTable.loading.value"
            test-id="sla-aging-pagination-bar"
            @update:page="(v) => { slaTable.page.value = v; }"
            @update:page-size="(v) => { slaTable.pageSize.value = v; }"
          />
        </div>
      </div>
    </template>

    <!-- TAB 10: MONTHLY TRENDS -->
    <template v-else-if="activeTab === 'monthly_trends'">
      <div class="section-heading">
        <div class="section-heading-main">
          <TrendingUp class="w-4 h-4 text-primary" />
          <h2>روندهای زمانی و تحلیل ماهانه مأموریت‌ها و پلمپ ({{ fa(monthlyTrends.length) }} ماه)</h2>
        </div>
      </div>

      <div v-if="monthlyTrends.length > 0" class="summary-bars-grid" data-testid="monthly-trends-bars">
        <div v-for="m in monthlyTrends" :key="m.month" class="bar-row">
          <div class="bar-meta">
            <span class="mono-code">{{ fa(m.month) }}</span>
            <span>{{ fa(m.missionCount) }} مأموریت | {{ fa(m.sealCount) }} پلمپ ({{ fa(m.sealRatePercent) }}٪)</span>
          </div>
          <div class="bar-track">
            <div
              class="bar-fill"
              :style="{
                width:
                  m.missionCount > 0
                    ? `${Math.max(5, Math.round((m.missionCount / maxMonthlyMissions) * 100))}%`
                    : '0%',
              }"
            />
          </div>
        </div>
      </div>

      <div class="table-wrap">
        <table class="report-table" data-testid="table-monthly-trends">
          <thead>
            <tr>
              <th>ماه شمسی</th>
              <th>تعداد کل مأموریت‌ها</th>
              <th>تعداد پلمپ اجراشده</th>
              <th>نرخ تبدیل به پلمپ</th>
              <th>تغییر مأموریت نسبت به ماه قبل</th>
            </tr>
          </thead>
          <tbody>
            <tr v-if="monthlyTable.items.value.length === 0">
              <td colspan="5" class="empty-cell">داده سری زمانی ماهانه در این بازه ثبت نشده است.</td>
            </tr>
            <tr v-for="m in monthlyTable.items.value" :key="m.month" :data-testid="`row-month-${m.month}`">
              <td data-label="ماه شمسی" class="font-bold mono-code">{{ fa(m.month) }}</td>
              <td data-label="تعداد مأموریت">{{ fa(m.missionCount) }}</td>
              <td data-label="تعداد پلمپ">{{ fa(m.sealCount) }}</td>
              <td data-label="نرخ پلمپ">
                <span class="stage-pill purple">{{ fa(m.sealRatePercent) }}٪</span>
              </td>
              <td data-label="تغییر ماهانه">
                <span v-if="m.deltaFromPrev === null" class="stage-pill neutral">نقطه مبنا</span>
                <span v-else-if="m.deltaFromPrev > 0" class="stage-pill emerald">+{{ fa(m.deltaFromPrev) }}</span>
                <span v-else-if="m.deltaFromPrev < 0" class="stage-pill danger">{{ fa(m.deltaFromPrev) }}</span>
                <span v-else class="stage-pill neutral">بدون تغییر</span>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <ReportPaginationBar
        :page="monthlyTable.page.value"
        :page-size="monthlyTable.pageSize.value"
        :total-count="monthlyTable.totalCount.value"
        :total-pages="monthlyTable.totalPages.value"
        :loading="monthlyTable.loading.value"
        test-id="monthly-trends-pagination-bar"
        @update:page="(v) => { monthlyTable.page.value = v; }"
        @update:page-size="(v) => { monthlyTable.pageSize.value = v; }"
      />
    </template>
  </div>
</template>

<style scoped lang="scss">
@use './_reports-shared.scss';

.font-bold {
  font-weight: 700;
}

.text-amber {
  color: #d97706;
}

.funnel-grid {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: 0.75rem;

  @media (min-width: 768px) {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  @media (min-width: 1120px) {
    grid-template-columns: repeat(3, minmax(0, 1fr));
  }
}

.funnel-step-card {
  display: flex;
  flex-direction: column;
  gap: 0.55rem;
  padding: 0.9rem;
  border-radius: 0.85rem;
  border: 1px solid var(--border);
  background: var(--card);
}

.funnel-step-top {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.funnel-step-index {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 1.55rem;
  height: 1.55rem;
  border-radius: 999px;
  background: rgba(37, 99, 235, 0.12);
  color: #2563eb;
  font-size: 0.75rem;
  font-weight: 800;
  flex-shrink: 0;
}

.funnel-step-title {
  font-size: 0.82rem;
  font-weight: 800;
  color: var(--foreground);
  flex: 1;
}

.funnel-step-pct {
  font-size: 0.8rem;
  font-weight: 800;
  color: var(--primary);
}

.funnel-step-meta {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  gap: 0.4rem;
  font-size: 0.74rem;
  color: var(--muted-foreground);
}

.sla-limit-hint {
  display: block;
  font-size: 0.71rem;
  color: var(--muted-foreground);
}
</style>
