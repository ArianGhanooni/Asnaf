<script setup lang="ts">
import { computed, ref } from 'vue';
import { FileSpreadsheet, ClipboardCheck, Navigation as NavigationIcon, History, Clock, Lock, Repeat, ShieldAlert } from 'lucide-vue-next';
import type { RepeatOffenderReportItemDTO, RiskDistributionSummaryDTO } from 'src/api/dashboardApi';
import type { ShopDTO } from 'src/api/shopsApi';
import type { MissionDTO } from 'src/api/missionsApi';
import type { Mission, Unit } from 'src/types/asnaf';
import type { ReportTabKey, StageLabelResolver, ViolationGroupSummary } from 'src/types/reports';
import RiskPill from 'src/components/gov/RiskPill.vue';
import MissionDetailDialog from 'src/components/missions/MissionDetailDialog.vue';
import ShopRiskDetailDialog from 'src/components/missions/ShopRiskDetailDialog.vue';
import ReportPaginationBar from 'src/components/reports/ReportPaginationBar.vue';
import { useServerReportTable, type ReportTableFilters } from 'src/composables/useServerReportTable';
import { mapMissionDtoToMission, mapShopDtoToUnit, useUnitsStore } from 'src/stores/units';
import { fa } from 'src/utils/fa';

interface Props {
  readonly activeTab: ReportTabKey;
  readonly filters?: ReportTableFilters;
  readonly filteredUnits: Unit[];
  readonly filteredMissions: Mission[];
  readonly completedInspections: Mission[];
  readonly violationGroups: ViolationGroupSummary[];
  readonly warningAndAmakenUnits: Unit[];
  readonly enforcementUnits: Unit[];
  readonly repeatOffenders: RepeatOffenderReportItemDTO[];
  readonly riskSummary?: RiskDistributionSummaryDTO | undefined;
  readonly getUnitInspector: (unit: Unit) => string;
  readonly getStageLabel: StageLabelResolver;
}

const props = defineProps<Props>();
const unitsStore = useUnitsStore();

const violationsTable = useServerReportTable<ShopDTO>(
  'violations',
  () => props.filters ?? {},
  10,
  () => props.activeTab === 'violations',
);
const pagedViolationUnits = computed(() =>
  violationsTable.items.value.map((dto) => mapShopDtoToUnit(dto, unitsStore.fuzzyRiskSettings)),
);

const missionsTable = useServerReportTable<MissionDTO>(
  'registered_missions',
  () => props.filters ?? {},
  10,
  () => props.activeTab === 'registered_missions',
);
const pagedMissions = computed(() => missionsTable.items.value.map(mapMissionDtoToMission));

const completedTable = useServerReportTable<MissionDTO>(
  'completed_inspections',
  () => props.filters ?? {},
  10,
  () => props.activeTab === 'completed_inspections',
);
const pagedCompletedMissions = computed(() => completedTable.items.value.map(mapMissionDtoToMission));

const warningsTable = useServerReportTable<ShopDTO>(
  'warnings',
  () => props.filters ?? {},
  10,
  () => props.activeTab === 'warnings',
);
const pagedWarningUnits = computed(() =>
  warningsTable.items.value.map((dto) => mapShopDtoToUnit(dto, unitsStore.fuzzyRiskSettings)),
);

const enforcementTable = useServerReportTable<ShopDTO>(
  'enforcement',
  () => props.filters ?? {},
  10,
  () => props.activeTab === 'enforcement',
);
const pagedEnforcementUnits = computed(() =>
  enforcementTable.items.value.map((dto) => mapShopDtoToUnit(dto, unitsStore.fuzzyRiskSettings)),
);

const repeatOffendersTable = useServerReportTable<RepeatOffenderReportItemDTO>(
  'repeat_offenders',
  () => props.filters ?? {},
  10,
  () => props.activeTab === 'repeat_offenders',
);

const showTraceDialog = ref(false);
const selectedMissionForTrace = ref<Mission | null>(null);
const showRiskDetailDialog = ref(false);
const selectedRiskUnit = ref<Unit | null>(null);

function selectRiskUnit(u: Unit): void {
  selectedRiskUnit.value = u;
}

function openRiskDetail(u?: Unit | null): void {
  const target = u || selectedRiskUnit.value;
  if (!target) return;
  selectedRiskUnit.value = target;
  showRiskDetailDialog.value = true;
}

function openMissionTrace(mission: Mission): void {
  selectedMissionForTrace.value = mission;
  showTraceDialog.value = true;
}
</script>

<template>
  <div class="report-section-wrap">
    <div
      v-if="riskSummary && riskSummary.totalEvaluatedShops > 0"
      class="risk-summary-strip"
      data-testid="reports-risk-summary-strip"
    >
      <span class="risk-summary-item is-critical">بحرانی: <strong>{{ fa(riskSummary.criticalCount) }}</strong></span>
      <span class="risk-summary-item is-high">بالا: <strong>{{ fa(riskSummary.highCount) }}</strong></span>
      <span class="risk-summary-item is-medium">متوسط: <strong>{{ fa(riskSummary.mediumCount) }}</strong></span>
      <span class="risk-summary-item is-low">کم: <strong>{{ fa(riskSummary.lowCount) }}</strong></span>
      <span class="risk-summary-item is-avg">میانگین ریسک: <strong>{{ fa(riskSummary.averageRiskScore) }}</strong></span>
    </div>

    <!-- TAB 1: VIOLATIONS -->
    <template v-if="activeTab === 'violations'">
      <div class="section-heading">
        <div class="section-heading-main">
          <FileSpreadsheet class="w-4 h-4 text-primary" />
          <h2>گزارش تفکیکی تخلفات صنفی ثبت‌شده ({{ fa(filteredUnits.length) }} پرونده)</h2>
        </div>
        <div class="section-sub-actions">
          <button
            type="button"
            class="toggle-chip"
            :disabled="!selectedRiskUnit"
            @click="openRiskDetail()"
            data-testid="report-violations-risk-btn"
          >
            <ShieldAlert class="w-3.5 h-3.5" />
            <span>جزئیات ریسک</span>
          </button>
        </div>
      </div>

      <div v-if="violationGroups.length > 0" class="summary-bars-grid">
        <div v-for="grp in violationGroups" :key="grp.label" class="bar-row">
          <div class="bar-meta">
            <span>{{ grp.label }}</span>
            <span>{{ fa(grp.count) }} مورد ({{ fa(grp.percent) }}٪)</span>
          </div>
          <div class="bar-track">
            <div class="bar-fill" :style="{ width: `${grp.percent}%` }" />
          </div>
        </div>
      </div>

      <div class="table-wrap" tabindex="0" role="region" aria-label="جدول تفکیکی تخلفات صنفی">
        <table class="report-table" data-testid="table-violations">
          <thead>
            <tr>
              <th>عنوان تخلف</th>
              <th>نام واحد صنفی</th>
              <th>سطح ریسک</th>
              <th>اتحادیه</th>
              <th>منطقه</th>
              <th>بازرس</th>
              <th>تاریخ ثبت</th>
              <th>وضعیت پرونده</th>
            </tr>
          </thead>
          <tbody>
            <tr v-if="pagedViolationUnits.length === 0">
              <td colspan="8" class="empty-cell">اطلاعاتی مطابق با فیلترهای انتخابی یافت نشد.</td>
            </tr>
            <tr
              v-for="u in pagedViolationUnits"
              :key="u.id"
              :class="{ 'row-selected': selectedRiskUnit?.id === u.id }"
              @click="selectRiskUnit(u)"
              :data-testid="`row-violation-${u.id}`"
            >
              <td data-label="عنوان تخلف" class="font-bold">{{ u.violation || 'سایر موارد' }}</td>
              <td data-label="واحد صنفی">{{ u.name }}</td>
              <td data-label="سطح ریسک">
                <RiskPill
                  :level="u.riskLevel || 'low'"
                  :score="u.riskScore"
                  :label="u.riskLevelTitlePersian"
                />
              </td>
              <td data-label="اتحادیه">{{ u.union }}</td>
              <td data-label="منطقه">{{ u.region }}</td>
              <td data-label="بازرس">{{ getUnitInspector(u) }}</td>
              <td data-label="تاریخ ثبت">{{ fa(u.warning1Date || u.date || '—') }}</td>
              <td data-label="وضعیت پرونده">
                <span class="stage-pill">{{ getStageLabel(u.status) }}</span>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <ReportPaginationBar
        :page="violationsTable.page.value"
        :page-size="violationsTable.pageSize.value"
        :total-count="violationsTable.totalCount.value"
        :total-pages="violationsTable.totalPages.value"
        :loading="violationsTable.loading.value"
        test-id="violations-pagination-bar"
        @update:page="(v) => { violationsTable.page.value = v; }"
        @update:page-size="(v) => { violationsTable.pageSize.value = v; }"
      />
    </template>

    <!-- TAB 1A: REGISTERED MISSIONS & TRACKING -->
    <template v-else-if="activeTab === 'registered_missions'">
      <div class="section-heading">
        <div class="section-heading-main">
          <NavigationIcon class="w-4 h-4 text-primary" />
          <h2>گزارش و ردگیری مأموریت‌های ثبت‌شده ({{ fa(filteredMissions.length) }} مأموریت)</h2>
        </div>
      </div>

      <!-- ۱. نسخه دسکتاپ: جدول مأموریت‌های ثبت‌شده -->
      <div class="table-wrap desktop-only-report" tabindex="0" role="region" aria-label="جدول مأموریت‌های ثبت‌شده و ردگیری">
        <table class="report-table table-missions-fit" data-testid="table-registered-missions">
          <thead>
            <tr>
              <th class="col-mission-title">عنوان مأموریت</th>
              <th>بازرس مسئول</th>
              <th>اتحادیه</th>
              <th class="col-neighborhoods">منطقه / محلات مجاز</th>
              <th>بازه زمانی</th>
              <th>واحد صنفی / نوع</th>
              <th>وضعیت فعلی</th>
              <th>چرخه کاری</th>
            </tr>
          </thead>
          <tbody>
            <tr v-if="filteredMissions.length === 0">
              <td colspan="8" class="empty-cell">مأموریت ثبت‌شده‌ای مطابق با فیلترهای انتخابی یافت نشد.</td>
            </tr>
            <tr
              v-for="m in pagedMissions"
              :key="m.backendId || m.id"
              :data-testid="`row-registered-mission-${m.id}`"
            >
              <td data-label="عنوان مأموریت" class="font-bold col-mission-title">
                {{ m.title || m.type || 'مأموریت بازرسی' }}
              </td>
              <td data-label="بازرس مسئول">{{ m.inspector }}</td>
              <td data-label="اتحادیه">{{ m.union }}</td>
              <td data-label="منطقه / محلات مجاز" class="col-neighborhoods">
                <template v-if="m.allowedNeighborhoodNames && m.allowedNeighborhoodNames.length > 0">
                  <span class="neigh-region-prefix">{{ m.region }}:</span>
                  <span>{{ m.allowedNeighborhoodNames.slice(0, 4).join('، ') }}</span>
                  <span
                    v-if="m.allowedNeighborhoodNames.length > 4"
                    class="more-neigh-badge"
                    :title="m.allowedNeighborhoodNames.join('، ')"
                  >
                    +{{ fa(m.allowedNeighborhoodNames.length - 4) }} محله دیگر
                  </span>
                </template>
                <template v-else>
                  {{ m.region }}{{ m.place ? ` - ${m.place}` : '' }}
                </template>
              </td>
              <td data-label="بازه زمانی" class="col-nowrap">
                {{ fa(m.startDate || m.date || '—') }}
                <template v-if="m.endDate && m.endDate !== (m.startDate || m.date)">
                  تا {{ fa(m.endDate) }}
                </template>
              </td>
              <td data-label="واحد صنفی / نوع">{{ m.targetUnit || 'گشت منطقه‌ای' }}</td>
              <td data-label="وضعیت فعلی">
                <span class="stage-pill">{{ getStageLabel(m.latestStatus || m.status) }}</span>
              </td>
              <td data-label="چرخه کاری">
                <button
                  type="button"
                  class="trace-cycle-btn"
                  :data-testid="`btn-mission-trace-${m.id}`"
                  @click="openMissionTrace(m)"
                >
                  <History class="w-3.5 h-3.5" />
                  <span>چرخه کاری ({{ fa(Math.max(m.traceCount ?? 0, m.traces?.length ?? 0)) }})</span>
                </button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <!-- ۲. نسخه موبایل: کارت‌های اختصاصی مأموریت‌های ثبت‌شده -->
      <div class="mobile-only-report" data-testid="cards-registered-missions-mobile">
        <div v-if="filteredMissions.length === 0" class="empty-cell">
          مأموریت ثبت‌شده‌ای مطابق با فیلترهای انتخابی یافت نشد.
        </div>
        <div
          v-for="m in pagedMissions"
          :key="`mob-reg-${m.backendId || m.id}`"
          class="report-mobile-card"
        >
          <div class="rmc-header">
            <h3 class="rmc-title">{{ m.title || m.type || 'مأموریت بازرسی' }}</h3>
            <span class="stage-pill">{{ getStageLabel(m.latestStatus || m.status) }}</span>
          </div>
          <div class="rmc-body">
            <div class="rmc-row">
              <span class="rmc-label">بازرس مسئول:</span>
              <span class="rmc-value font-bold">{{ m.inspector }}</span>
            </div>
            <div class="rmc-row">
              <span class="rmc-label">اتحادیه:</span>
              <span class="rmc-value">{{ m.union }}</span>
            </div>
            <div class="rmc-row">
              <span class="rmc-label">بازه زمانی:</span>
              <span class="rmc-value">
                {{ fa(m.startDate || m.date || '—') }}
                <template v-if="m.endDate && m.endDate !== (m.startDate || m.date)">
                  تا {{ fa(m.endDate) }}
                </template>
              </span>
            </div>
            <div class="rmc-row">
              <span class="rmc-label">واحد صنفی / نوع:</span>
              <span class="rmc-value">{{ m.targetUnit || 'گشت منطقه‌ای' }}</span>
            </div>
            <div class="rmc-row is-col">
              <span class="rmc-label">منطقه و محلات مجاز:</span>
              <div class="rmc-badges">
                <template v-if="m.allowedNeighborhoodNames && m.allowedNeighborhoodNames.length > 0">
                  <span
                    v-for="nName in m.allowedNeighborhoodNames"
                    :key="nName"
                    class="rmc-neigh-chip"
                  >
                    {{ nName }}
                  </span>
                </template>
                <span v-else class="rmc-neigh-chip">{{ m.region }}{{ m.place ? ` - ${m.place}` : '' }}</span>
              </div>
            </div>
          </div>
          <div class="rmc-footer">
            <button
              type="button"
              class="trace-cycle-btn is-full"
              @click="openMissionTrace(m)"
            >
              <History class="w-3.5 h-3.5" />
              <span>مشاهده چرخه کاری ({{ fa(Math.max(m.traceCount ?? 0, m.traces?.length ?? 0)) }} اقدام)</span>
            </button>
          </div>
        </div>
      </div>

      <ReportPaginationBar
        :page="missionsTable.page.value"
        :page-size="missionsTable.pageSize.value"
        :total-count="missionsTable.totalCount.value"
        :total-pages="missionsTable.totalPages.value"
        :loading="missionsTable.loading.value"
        test-id="registered-missions-pagination-bar"
        @update:page="(v) => { missionsTable.page.value = v; }"
        @update:page-size="(v) => { missionsTable.pageSize.value = v; }"
      />
    </template>

    <!-- TAB 1B: COMPLETED FIELD INSPECTIONS -->
    <template v-else-if="activeTab === 'completed_inspections'">
      <div class="section-heading">
        <div class="section-heading-main">
          <ClipboardCheck class="w-4 h-4 text-primary" />
          <h2>گزارش سرکشی‌های انجام‌شده ({{ fa(completedInspections.length) }} مورد)</h2>
        </div>
      </div>

      <!-- ۱. نسخه دسکتاپ: جدول سرکشی‌های انجام‌شده -->
      <div class="table-wrap desktop-only-report" tabindex="0" role="region" aria-label="جدول سرکشی‌های انجام‌شده">
        <table class="report-table table-missions-fit" data-testid="table-completed-inspections">
          <thead>
            <tr>
              <th class="col-mission-title">عنوان سرکشی</th>
              <th>نام واحد صنفی</th>
              <th>متصدی</th>
              <th>سطح ریسک</th>
              <th>اتحادیه</th>
              <th class="col-neighborhoods">منطقه / محله</th>
              <th>بازرس</th>
              <th>تاریخ و ساعت</th>
              <th>وضعیت فعلی</th>
              <th>چرخه کاری</th>
            </tr>
          </thead>
          <tbody>
            <tr v-if="completedInspections.length === 0">
              <td colspan="10" class="empty-cell">سرکشی انجام‌شده‌ای مطابق با فیلترهای انتخابی یافت نشد.</td>
            </tr>
            <tr
              v-for="m in pagedCompletedMissions"
              :key="m.backendId || m.id"
              :data-testid="`row-completed-inspection-${m.id}`"
            >
              <td data-label="عنوان سرکشی" class="font-bold col-mission-title">
                {{ m.title || m.type || 'سرکشی میدانی' }}
              </td>
              <td data-label="نام واحد صنفی">{{ m.targetUnit || '—' }}</td>
              <td data-label="متصدی">{{ m.operatorName || '—' }}</td>
              <td data-label="سطح ریسک">
                <RiskPill
                  v-if="m.riskLevel"
                  :level="m.riskLevel"
                  :score="m.riskScore"
                />
                <span v-else>—</span>
              </td>
              <td data-label="اتحادیه">{{ m.union }}</td>
              <td data-label="منطقه / محله" class="col-neighborhoods">
                {{ m.region }}{{ m.neighborhoodName ? ` - ${m.neighborhoodName}` : '' }}
              </td>
              <td data-label="بازرس">{{ m.inspector }}</td>
              <td data-label="تاریخ و ساعت" class="col-nowrap">
                {{ fa(m.date || '—') }}{{ m.time ? ` (${fa(m.time)})` : '' }}
              </td>
              <td data-label="وضعیت فعلی">
                <span class="stage-pill">{{ getStageLabel(m.latestStatus || m.status) }}</span>
              </td>
              <td data-label="چرخه کاری">
                <button
                  type="button"
                  class="trace-cycle-btn"
                  :data-testid="`btn-inspection-trace-${m.id}`"
                  @click="openMissionTrace(m)"
                >
                  <History class="w-3.5 h-3.5" />
                  <span>چرخه کاری ({{ fa(Math.max(m.traceCount ?? 0, m.traces?.length ?? 0)) }})</span>
                </button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <!-- ۲. نسخه موبایل: کارت‌های اختصاصی سرکشی‌های انجام‌شده -->
      <div class="mobile-only-report" data-testid="cards-completed-inspections-mobile">
        <div v-if="completedInspections.length === 0" class="empty-cell">
          سرکشی انجام‌شده‌ای مطابق با فیلترهای انتخابی یافت نشد.
        </div>
        <div
          v-for="m in pagedCompletedMissions"
          :key="`mob-comp-${m.backendId || m.id}`"
          class="report-mobile-card"
        >
          <div class="rmc-header">
            <h3 class="rmc-title">{{ m.title || m.type || 'سرکشی میدانی' }}</h3>
            <span class="stage-pill">{{ getStageLabel(m.latestStatus || m.status) }}</span>
          </div>
          <div class="rmc-body">
            <div class="rmc-row">
              <span class="rmc-label">نام واحد صنفی:</span>
              <span class="rmc-value font-bold">{{ m.targetUnit || '—' }}</span>
            </div>
            <div class="rmc-row">
              <span class="rmc-label">متصدی:</span>
              <span class="rmc-value">{{ m.operatorName || '—' }}</span>
            </div>
            <div class="rmc-row">
              <span class="rmc-label">سطح ریسک:</span>
              <span class="rmc-value">
                <RiskPill
                  v-if="m.riskLevel"
                  :level="m.riskLevel"
                  :score="m.riskScore"
                />
                <span v-else>—</span>
              </span>
            </div>
            <div class="rmc-row">
              <span class="rmc-label">اتحادیه:</span>
              <span class="rmc-value">{{ m.union }}</span>
            </div>
            <div class="rmc-row">
              <span class="rmc-label">منطقه / محله:</span>
              <span class="rmc-value">{{ m.region }}{{ m.neighborhoodName ? ` - ${m.neighborhoodName}` : '' }}</span>
            </div>
            <div class="rmc-row">
              <span class="rmc-label">بازرس:</span>
              <span class="rmc-value">{{ m.inspector }}</span>
            </div>
            <div class="rmc-row">
              <span class="rmc-label">تاریخ و ساعت:</span>
              <span class="rmc-value">{{ fa(m.date || '—') }}{{ m.time ? ` (${fa(m.time)})` : '' }}</span>
            </div>
          </div>
          <div class="rmc-footer">
            <button
              type="button"
              class="trace-cycle-btn is-full"
              @click="openMissionTrace(m)"
            >
              <History class="w-3.5 h-3.5" />
              <span>مشاهده چرخه کاری ({{ fa(Math.max(m.traceCount ?? 0, m.traces?.length ?? 0)) }} اقدام)</span>
            </button>
          </div>
        </div>
      </div>

      <ReportPaginationBar
        :page="completedTable.page.value"
        :page-size="completedTable.pageSize.value"
        :total-count="completedTable.totalCount.value"
        :total-pages="completedTable.totalPages.value"
        :loading="completedTable.loading.value"
        test-id="completed-inspections-pagination-bar"
        @update:page="(v) => { completedTable.page.value = v; }"
        @update:page-size="(v) => { completedTable.pageSize.value = v; }"
      />
    </template>

    <!-- TAB 2: WARNINGS & AMAKEN -->
    <template v-else-if="activeTab === 'warnings'">
      <div class="section-heading">
        <div class="section-heading-main">
          <Clock class="w-4 h-4 text-amber" />
          <h2>گزارش اخطاریه‌های ۷۲ ساعته و ارجاع به اماکن ({{ fa(warningAndAmakenUnits.length) }} پرونده)</h2>
        </div>
        <div class="section-sub-actions">
          <button
            type="button"
            class="toggle-chip"
            :disabled="!selectedRiskUnit"
            @click="openRiskDetail()"
            data-testid="report-warnings-risk-btn"
          >
            <ShieldAlert class="w-3.5 h-3.5" />
            <span>جزئیات ریسک</span>
          </button>
        </div>
      </div>

      <div class="table-wrap" tabindex="0" role="region" aria-label="جدول اخطاریه‌های ۷۲ ساعته و اماکن">
        <table class="report-table" data-testid="table-warnings">
          <thead>
            <tr>
              <th>نام واحد صنفی</th>
              <th>سطح ریسک</th>
              <th>متصدی</th>
              <th>اتحادیه</th>
              <th>منطقه / محله</th>
              <th>شماره اخطار</th>
              <th>تاریخ ابلاغ</th>
              <th>مرحله فعلی</th>
            </tr>
          </thead>
          <tbody>
            <tr v-if="pagedWarningUnits.length === 0">
              <td colspan="8" class="empty-cell">پرونده اخطاریه یا اماکنی در این بازه یافت نشد.</td>
            </tr>
            <tr
              v-for="u in pagedWarningUnits"
              :key="u.id"
              :class="{ 'row-selected': selectedRiskUnit?.id === u.id }"
              @click="selectRiskUnit(u)"
              :data-testid="`row-warning-${u.id}`"
            >
              <td data-label="واحد صنفی" class="font-bold">{{ u.name }}</td>
              <td data-label="سطح ریسک">
                <RiskPill
                  :level="u.riskLevel || 'low'"
                  :score="u.riskScore"
                  :label="u.riskLevelTitlePersian"
                />
              </td>
              <td data-label="متصدی">{{ u.operator }}</td>
              <td data-label="اتحادیه">{{ u.union }}</td>
              <td data-label="منطقه / محله">
                {{ u.region }} {{ u.neighborhoodName ? `- ${u.neighborhoodName}` : '' }}
              </td>
              <td data-label="شماره اخطار" class="mono-code">{{ u.warningNo || '—' }}</td>
              <td data-label="تاریخ ابلاغ">{{ fa(u.warning1Date || u.date || '—') }}</td>
              <td data-label="مرحله فعلی">
                <span class="stage-pill warn">{{ getStageLabel(u.status) }}</span>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <ReportPaginationBar
        :page="warningsTable.page.value"
        :page-size="warningsTable.pageSize.value"
        :total-count="warningsTable.totalCount.value"
        :total-pages="warningsTable.totalPages.value"
        :loading="warningsTable.loading.value"
        test-id="warnings-report-pagination-bar"
        @update:page="(v) => { warningsTable.page.value = v; }"
        @update:page-size="(v) => { warningsTable.pageSize.value = v; }"
      />
    </template>

    <!-- TAB 3: ENFORCEMENT -->
    <template v-else-if="activeTab === 'enforcement'">
      <div class="section-heading">
        <div class="section-heading-main">
          <Lock class="w-4 h-4 text-purple" />
          <h2>گزارش اقدامات پلمپ، فک پلمپ و منع پیگیری ({{ fa(enforcementUnits.length) }} پرونده)</h2>
        </div>
        <div class="section-sub-actions">
          <button
            type="button"
            class="toggle-chip"
            :disabled="!selectedRiskUnit"
            @click="openRiskDetail()"
            data-testid="report-enforcement-risk-btn"
          >
            <ShieldAlert class="w-3.5 h-3.5" />
            <span>جزئیات ریسک</span>
          </button>
        </div>
      </div>

      <div class="table-wrap" tabindex="0" role="region" aria-label="جدول اقدامات پلمپ و فک پلمپ">
        <table class="report-table" data-testid="table-enforcement">
          <thead>
            <tr>
              <th>نام واحد صنفی</th>
              <th>سطح ریسک</th>
              <th>متصدی</th>
              <th>اتحادیه</th>
              <th>منطقه</th>
              <th>بازرس اقدام‌کننده</th>
              <th>تاریخ</th>
              <th>نتیجه انتظامی</th>
            </tr>
          </thead>
          <tbody>
            <tr v-if="pagedEnforcementUnits.length === 0">
              <td colspan="8" class="empty-cell">پرونده پلمپ، فک پلمپ یا منع پیگیری در این بازه یافت نشد.</td>
            </tr>
            <tr
              v-for="u in pagedEnforcementUnits"
              :key="u.id"
              :class="{ 'row-selected': selectedRiskUnit?.id === u.id }"
              @click="selectRiskUnit(u)"
              :data-testid="`row-enforcement-${u.id}`"
            >
              <td data-label="واحد صنفی" class="font-bold">{{ u.name }}</td>
              <td data-label="سطح ریسک">
                <RiskPill
                  :level="u.riskLevel || 'low'"
                  :score="u.riskScore"
                  :label="u.riskLevelTitlePersian"
                />
              </td>
              <td data-label="متصدی">{{ u.operator }}</td>
              <td data-label="اتحادیه">{{ u.union }}</td>
              <td data-label="منطقه">{{ u.region }}</td>
              <td data-label="بازرس">{{ getUnitInspector(u) }}</td>
              <td data-label="تاریخ">{{ fa(u.warning1Date || u.date || '—') }}</td>
              <td data-label="نتیجه انتظامی">
                <span class="stage-pill purple">{{ getStageLabel(u.status) }}</span>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <ReportPaginationBar
        :page="enforcementTable.page.value"
        :page-size="enforcementTable.pageSize.value"
        :total-count="enforcementTable.totalCount.value"
        :total-pages="enforcementTable.totalPages.value"
        :loading="enforcementTable.loading.value"
        test-id="enforcement-pagination-bar"
        @update:page="(v) => { enforcementTable.page.value = v; }"
        @update:page-size="(v) => { enforcementTable.pageSize.value = v; }"
      />
    </template>

    <!-- TAB 4: REPEAT OFFENDERS -->
    <template v-else-if="activeTab === 'repeat_offenders'">
      <div class="section-heading">
        <div class="section-heading-main">
          <Repeat class="w-4 h-4 text-red" />
          <h2>گزارش واحدها و متصدیان پرتخلف و تکرار تخلف ({{ fa(repeatOffenders.length) }} مورد)</h2>
        </div>
      </div>

      <div class="table-wrap" tabindex="0" role="region" aria-label="جدول واحدهای پرتخلف و تکرار تخلف">
        <table class="report-table" data-testid="table-repeat-offenders">
          <thead>
            <tr>
              <th>واحد صنفی</th>
              <th>نام متصدی</th>
              <th>کد ملی / تماس</th>
              <th>اتحادیه</th>
              <th>محله</th>
              <th>تعداد کل سوابق</th>
              <th>اخطار / پلمپ</th>
              <th>آخرین وضعیت</th>
              <th>آخرین تاریخ</th>
            </tr>
          </thead>
          <tbody>
            <tr v-if="repeatOffenders.length === 0">
              <td colspan="9" class="empty-cell">
                موردی با سابقه تکرار تخلف (۲ پرونده یا بیشتر) مطابق فیلترها یافت نشد.
              </td>
            </tr>
            <tr
              v-for="item in repeatOffenders"
              :key="item.identifierKey"
              :data-testid="`row-repeat-${item.identifierKey}`"
            >
              <td data-label="واحد صنفی" class="font-bold">{{ item.shopName }}</td>
              <td data-label="متصدی">{{ item.operatorFullName || '—' }}</td>
              <td data-label="کد ملی / تماس">
                <span class="mono-code">
                  {{ item.operatorNationalCode || item.operatorPhoneNumber || '—' }}
                </span>
              </td>
              <td data-label="اتحادیه">{{ item.unionName }}</td>
              <td data-label="محله">{{ item.neighborhoodName }}</td>
              <td data-label="تعداد سوابق">
                <span class="stage-pill danger">{{ fa(item.totalCasesCount) }} بار</span>
              </td>
              <td data-label="اخطار / پلمپ">
                {{ fa(item.warningsCount) }} اخطار / {{ fa(item.sealedCount) }} پلمپ
              </td>
              <td data-label="آخرین وضعیت">
                <span class="stage-pill warn">{{ getStageLabel(item.latestStatus) }}</span>
              </td>
              <td data-label="آخرین تاریخ">{{ fa(item.lastIncidentDatePersian || '—') }}</td>
            </tr>
          </tbody>
        </table>
      </div>

      <ReportPaginationBar
        :page="repeatOffendersTable.page.value"
        :page-size="repeatOffendersTable.pageSize.value"
        :total-count="repeatOffendersTable.totalCount.value"
        :total-pages="repeatOffendersTable.totalPages.value"
        :loading="repeatOffendersTable.loading.value"
        test-id="repeat-offenders-pagination-bar"
        @update:page="(v) => { repeatOffendersTable.page.value = v; }"
        @update:page-size="(v) => { repeatOffendersTable.pageSize.value = v; }"
      />
    </template>

    <!-- دیالوگ نمایش چرخه کاری و سوابق ردگیری ماموریت (Trace) -->
    <MissionDetailDialog
      v-model="showTraceDialog"
      :mission="selectedMissionForTrace"
    />

    <ShopRiskDetailDialog
      v-model="showRiskDetailDialog"
      :unit="selectedRiskUnit"
    />
  </div>
</template>

<style scoped lang="scss">
@use './_reports-shared.scss';

.table-missions-fit {
  th,
  td {
    padding: 0.625rem 0.65rem;
  }

  .col-mission-title {
    max-width: 13.5rem;
    white-space: normal;
    overflow-wrap: anywhere;
    line-height: 1.45;
  }

  .col-neighborhoods {
    max-width: 16rem;
    white-space: normal;
    overflow-wrap: anywhere;
    line-height: 1.45;
  }

  .col-nowrap {
    white-space: nowrap;
  }
}

.neigh-region-prefix {
  font-weight: 700;
  margin-inline-end: 0.25rem;
}

.more-neigh-badge {
  display: inline-block;
  margin-inline-start: 0.3rem;
  padding: 0.1rem 0.42rem;
  border-radius: 999px;
  font-size: 0.7rem;
  font-weight: 700;
  background-color: rgba(37, 99, 235, 0.12);
  color: var(--primary, #2563eb);
  cursor: help;
  white-space: nowrap;
}

.trace-cycle-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 0.3rem;
  padding: 0.28rem 0.65rem;
  border-radius: 0.45rem;
  border: 1px solid rgba(37, 99, 235, 0.3);
  background-color: rgba(37, 99, 235, 0.08);
  color: var(--primary, #2563eb);
  font-size: 0.74rem;
  font-weight: 700;
  white-space: nowrap;
  cursor: pointer;
  transition: all 0.15s ease;

  &.is-full {
    width: 100%;
    padding: 0.5rem;
  }

  &:hover {
    background-color: rgba(37, 99, 235, 0.16);
    border-color: var(--primary, #2563eb);
  }
}

.desktop-only-report {
  display: block;
}

.mobile-only-report {
  display: none;
}

@media (max-width: 768px) {
  .desktop-only-report {
    display: none;
  }

  .mobile-only-report {
    display: flex;
    flex-direction: column;
    gap: 0.75rem;
    width: 100%;
  }

  .report-mobile-card {
    display: flex;
    flex-direction: column;
    gap: 0.55rem;
    padding: 0.85rem 0.95rem;
    border-radius: 0.85rem;
    border: 1px solid var(--border);
    background-color: var(--background);
    box-sizing: border-box;
    width: 100%;
    overflow: hidden;
  }

  .rmc-header {
    display: flex;
    align-items: flex-start;
    justify-content: space-between;
    gap: 0.6rem;
    padding-bottom: 0.5rem;
    border-bottom: 1px solid var(--border);
  }

  .rmc-title {
    margin: 0;
    font-size: 0.84rem;
    font-weight: 700;
    line-height: 1.5;
    text-align: start;
    color: var(--foreground);
    overflow-wrap: anywhere;
  }

  .rmc-body {
    display: flex;
    flex-direction: column;
    gap: 0.42rem;
  }

  .rmc-row {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 0.5rem;
    font-size: 0.78rem;
    padding: 0.18rem 0;
    border-bottom: 1px dashed var(--border);

    &:last-child {
      border-bottom: none;
    }

    &.is-col {
      flex-direction: column;
      align-items: flex-start;
      gap: 0.35rem;
    }
  }

  .rmc-label {
    font-weight: 700;
    color: var(--muted-foreground);
    font-size: 0.74rem;
    flex-shrink: 0;
  }

  .rmc-value {
    text-align: start;
    color: var(--foreground);
    overflow-wrap: anywhere;
  }

  .rmc-badges {
    display: flex;
    flex-wrap: wrap;
    gap: 0.28rem;
    width: 100%;
  }

  .rmc-neigh-chip {
    display: inline-block;
    padding: 0.14rem 0.48rem;
    border-radius: 0.38rem;
    font-size: 0.71rem;
    background-color: var(--muted);
    border: 1px solid var(--border);
    color: var(--foreground);
  }

  .rmc-footer {
    padding-top: 0.35rem;
  }
}

.font-bold {
  font-weight: 700;
}

.text-amber {
  color: #d97706;
}

.text-purple {
  color: #7c3aed;
}

.text-red {
  color: #dc2626;
}

.risk-summary-strip {
  display: flex;
  flex-wrap: wrap;
  gap: 0.65rem;
  margin-block-end: 0.85rem;
  padding: 0.65rem 0.85rem;
  border-radius: 0.75rem;
  border: 1px solid var(--border);
  background: var(--muted);
}

.risk-summary-item {
  font-size: 0.78rem;
  padding: 0.2rem 0.6rem;
  border-radius: 9999px;
  background: var(--card);
  border: 1px solid var(--border);
  color: var(--foreground);

  &.is-critical strong { color: #dc2626; }
  &.is-high strong { color: #d97706; }
  &.is-medium strong { color: #ca8a04; }
  &.is-low strong { color: #16a34a; }
}
</style>
