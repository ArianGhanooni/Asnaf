<script setup lang="ts">
import { ref, computed, watch } from 'vue';
import { useUnitsStore } from 'src/stores/units';
import type { Unit } from 'src/types/asnaf';
import { fa } from 'src/utils/fa';
import FollowupTableFilters, { type FollowupRiskFilter } from 'src/components/assignments/FollowupTableFilters.vue';
import RiskPill from 'src/components/gov/RiskPill.vue';
import NonCoopBanner from 'src/components/gov/NonCoopBanner.vue';
import ShopRiskDetailDialog from 'src/components/missions/ShopRiskDetailDialog.vue';
import { sortByRiskDesc } from 'src/utils/fuzzyRiskEngine';
import { formatGregorianToJalali, parseJalaliToIso } from 'src/utils/jalali';
import { normalizeDigits } from 'src/utils/sharedValidators';
import {
  CheckSquare,
  Square,
  Send,
  ChevronRight,
  ChevronLeft,
  User,
  Calendar,
  Clock,
  Phone,
  MapPin,
  Building2,
  CheckCircle2,
  ShieldAlert,
  Edit3,
} from 'lucide-vue-next';

interface Props {
  readonly selectedUnitIds: number[];
}

const props = defineProps<Props>();

const emit = defineEmits<{
  (e: 'update:selectedUnitIds', ids: number[]): void;
  (e: 'openAssignModal', defaultAction: 'warning_72h' | 'seal_execution'): void;
  (e: 'editAssignment', unit: Unit): void;
}>();

const unitsStore = useUnitsStore();

const assignmentSectionTab = ref<'unassigned' | 'assigned'>('unassigned');
const searchQuery = ref('');
const statusFilter = ref<'all' | 'warning' | 'seal'>('all');
const regionFilter = ref('all');
const unionFilter = ref('all');
const riskFilter = ref<FollowupRiskFilter>('all');

const currentPage = ref(1);
const pageSize = ref(6);

const ELIGIBLE_FOLLOWUP_STATUSES = new Set([
  'new_inspection',
  'field_inspection',
  'warning_72h',
  'warning_1',
  'warning',
  'seal_ordered',
  'readySeal',
  'amaken_secondary',
  'warning_2',
]);

const EXCLUDED_FOLLOWUP_STATUSES = new Set([
  'dismissed',
  'sealed',
  'seal_requested',
  'licensed',
  'vacated',
  'unsealed',
  'completed',
  'done',
]);

const eligibleUnits = computed<Unit[]>(() => {
  return unitsStore.units.filter((u) => {
    if (EXCLUDED_FOLLOWUP_STATUSES.has(u.status)) {
      return false;
    }
    return ELIGIBLE_FOLLOWUP_STATUSES.has(u.status);
  });
});

function isSeal(u: Unit | string): boolean {
  if (typeof u !== 'string') {
    const relatedMission = unitsStore.missions.find(
      (m) =>
        (u.backendId && m.shopId && m.shopId === u.backendId) ||
        (u.missionId && (m.backendId === u.missionId || String(m.id) === u.missionId)),
    );
    const traceStatuses = relatedMission?.traces?.map((t) => (t.missionStatus || '').toLowerCase()) || [];
    if (
      traceStatuses.includes('amaken_secondary') ||
      traceStatuses.includes('warning_2') ||
      traceStatuses.includes('seal_ordered') ||
      ['amaken_secondary', 'warning_2', 'seal_ordered', 'readySeal'].includes(u.status)
    ) {
      return true;
    }
    return false;
  }
  return ['amaken_secondary', 'warning_2', 'seal_ordered', 'readySeal'].includes(u);
}

function countWorkingDaysBetween(startDate: Date, endDate: Date): number {
  const start = new Date(startDate.getFullYear(), startDate.getMonth(), startDate.getDate());
  const end = new Date(endDate.getFullYear(), endDate.getMonth(), endDate.getDate());
  if (end <= start) return 0;
  let workingDays = 0;
  const cursor = new Date(start);
  while (cursor < end) {
    cursor.setDate(cursor.getDate() + 1);
    // جمعه (day === 5) روز غیرکاری است
    if (cursor.getDay() !== 5) {
      workingDays++;
    }
  }
  return workingDays;
}

function resolveUnitStageStartDate(u: Unit): Date {
  if (u.createAt) {
    const parsedIso = new Date(u.createAt);
    if (!Number.isNaN(parsedIso.getTime())) return parsedIso;
  }
  const persianStr = isSeal(u)
    ? (u.warning2Date || u.sealRequestedDate || u.warning1Date || u.date)
    : (u.warning1Date || u.date);
  if (persianStr) {
    const iso = parseJalaliToIso(normalizeDigits(persianStr));
    if (iso) {
      const greg = new Date(iso);
      if (!Number.isNaN(greg.getTime())) return greg;
    }
  }
  return new Date();
}

function getRemainingDeadlineInfo(u: Unit): {
  label: string;
  subLabel: string;
  tone: 'is-early' | 'is-due' | 'is-overdue';
} {
  const sealStage = isSeal(u);
  const totalAllowedWorkingDays = sealStage ? 10 : 3;
  const startDate = resolveUnitStageStartDate(u);
  const elapsedWorkingDays = countWorkingDaysBetween(startDate, new Date());
  const remaining = totalAllowedWorkingDays - elapsedWorkingDays;

  if (remaining > 0) {
    return {
      label: `${fa(remaining)} روز کاری باقی‌مانده`,
      subLabel: `فرصت کل: ${fa(totalAllowedWorkingDays)} روز کاری`,
      tone: 'is-early',
    };
  }
  if (remaining === 0) {
    return {
      label: 'پایان مهلت (امروز)',
      subLabel: `اتمام مهلت ${fa(totalAllowedWorkingDays)} روز کاری`,
      tone: 'is-due',
    };
  }
  return {
    label: `${fa(Math.abs(remaining))} روز کاری گذشته از مهلت`,
    subLabel: `اتمام مهلت ${fa(totalAllowedWorkingDays)} روز کاری (اعزام فوری)`,
    tone: 'is-overdue',
  };
}

function getInspector(u: Unit): { name: string; label: string } {
  const seal = isSeal(u);
  const name = u.inspector || 'تعیین‌نشده';
  return { name, label: seal ? 'ثبت اخطار ۷۲ ساعته' : 'ثبت سرکشی' };
}

function getFollowupAssignmentInfo(u: Unit): {
  isAssigned: boolean;
  assignedInspectorName?: string | undefined;
} {
  const relatedMission = unitsStore.missions.find(
    (m) =>
      (u.backendId && m.shopId && m.shopId === u.backendId) ||
      (u.missionId && (m.backendId === u.missionId || String(m.id) === u.missionId)),
  );

  const missionTitle = relatedMission?.title || '';
  const hasFollowupMission =
    missionTitle.includes('اخطار ۷۲') ||
    missionTitle.includes('پلمپ') ||
    ['warning_72h', 'seal_ordered', 'readySeal', 'amaken_secondary', 'warning_2'].includes(
      relatedMission?.status || '',
    );

  const isAssigned =
    ['warning_72h', 'seal_ordered', 'readySeal', 'amaken_secondary', 'warning_2'].includes(u.status) ||
    hasFollowupMission;

  const assignedInspectorName =
    (relatedMission?.inspector && relatedMission.inspector !== 'بازرس میدانی' ? relatedMission.inspector : null) ||
    u.inspector;

  return {
    isAssigned,
    assignedInspectorName: assignedInspectorName || undefined,
  };
}

const unassignedUnits = computed<Unit[]>(() =>
  eligibleUnits.value.filter((u) => !getFollowupAssignmentInfo(u).isAssigned),
);

const assignedUnits = computed<Unit[]>(() =>
  eligibleUnits.value.filter((u) => getFollowupAssignmentInfo(u).isAssigned),
);

const selectedHasAssigned = computed(() => {
  return props.selectedUnitIds.some((id) => {
    const u = unitsStore.units.find((item) => item.id === id);
    return u && getFollowupAssignmentInfo(u).isAssigned;
  });
});

const filteredUnits = computed<Unit[]>(() => {
  let list =
    assignmentSectionTab.value === 'assigned' ? assignedUnits.value : unassignedUnits.value;
  if (statusFilter.value === 'warning') {
    list = list.filter((u) => !isSeal(u));
  } else if (statusFilter.value === 'seal') {
    list = list.filter((u) => isSeal(u));
  }
  if (regionFilter.value !== 'all') {
    list = list.filter((u) => u.region.includes(regionFilter.value));
  }
  if (unionFilter.value !== 'all') {
    list = list.filter((u) => u.union === unionFilter.value);
  }
  if (riskFilter.value === 'critical_high') {
    list = list.filter((u) => u.riskLevel === 'critical' || u.riskLevel === 'high');
  } else if (riskFilter.value !== 'all') {
    list = list.filter((u) => (u.riskLevel || 'low') === riskFilter.value);
  }
  const q = searchQuery.value.trim().toLowerCase();
  if (q) {
    list = list.filter((u) => {
      const ins = getInspector(u).name.toLowerCase();
      return (
        u.name.toLowerCase().includes(q) ||
        u.operator.toLowerCase().includes(q) ||
        u.nationalId.includes(q) ||
        (u.mobile && u.mobile.includes(q)) ||
        u.union.toLowerCase().includes(q) ||
        u.address.toLowerCase().includes(q) ||
        (u.violation && u.violation.toLowerCase().includes(q)) ||
        ins.includes(q)
      );
    });
  }
  return sortByRiskDesc(list);
});

watch([assignmentSectionTab, searchQuery, statusFilter, regionFilter, unionFilter, riskFilter], () => {
  currentPage.value = 1;
});

const totalPages = computed(() => Math.ceil(filteredUnits.value.length / pageSize.value) || 1);

const paginatedUnits = computed(() => {
  const start = (currentPage.value - 1) * pageSize.value;
  return filteredUnits.value.slice(start, start + pageSize.value);
});

const isPageAllSelected = computed(() => {
  if (paginatedUnits.value.length === 0) return false;
  return paginatedUnits.value.every((u) => props.selectedUnitIds.includes(u.id));
});

function toggleSelectPage(): void {
  const ids = paginatedUnits.value.map((u) => u.id);
  if (isPageAllSelected.value) {
    emit('update:selectedUnitIds', props.selectedUnitIds.filter((id) => !ids.includes(id)));
  } else {
    emit('update:selectedUnitIds', Array.from(new Set([...props.selectedUnitIds, ...ids])));
  }
}

function toggleUnit(id: number): void {
  const next = [...props.selectedUnitIds];
  const idx = next.indexOf(id);
  if (idx > -1) next.splice(idx, 1);
  else next.push(id);
  emit('update:selectedUnitIds', next);
}

const showRiskDetailDialog = ref(false);
const riskDetailUnit = ref<Unit | null>(null);

function openSelectedRiskDetail(): void {
  if (props.selectedUnitIds.length !== 1) return;
  const u = unitsStore.units.find((item) => item.id === props.selectedUnitIds[0]);
  if (!u) return;
  riskDetailUnit.value = u;
  showRiskDetailDialog.value = true;
}

function handleAssign(): void {
  const first = unitsStore.units.find((u) => props.selectedUnitIds.includes(u.id));
  const action = first && isSeal(first.status) ? 'seal_execution' : 'warning_72h';
  emit('openAssignModal', action);
}
</script>

<template>
  <div class="table-card" data-testid="followup-assignment-table">
    <div class="section-tabs-bar" role="tablist">
      <button
        type="button"
        role="tab"
        :aria-selected="assignmentSectionTab === 'unassigned'"
        :class="['section-tab-btn', { 'is-active': assignmentSectionTab === 'unassigned' }]"
        data-testid="followup-tab-unassigned"
        @click="assignmentSectionTab = 'unassigned'"
      >
        <span>آماده تخصیص ({{ fa(unassignedUnits.length) }})</span>
      </button>
      <button
        type="button"
        role="tab"
        :aria-selected="assignmentSectionTab === 'assigned'"
        :class="['section-tab-btn', { 'is-active': assignmentSectionTab === 'assigned' }]"
        data-testid="followup-tab-assigned"
        @click="assignmentSectionTab = 'assigned'"
      >
        <span>تخصیص‌داده‌شده — قابل ویرایش ({{ fa(assignedUnits.length) }})</span>
      </button>
    </div>

    <FollowupTableFilters
      v-model:search-query="searchQuery"
      v-model:status-filter="statusFilter"
      v-model:region-filter="regionFilter"
      v-model:union-filter="unionFilter"
      v-model:risk-filter="riskFilter"
      :eligible-count="assignmentSectionTab === 'assigned' ? assignedUnits.length : unassignedUnits.length"
    />

    <!-- Mobile Cards List -->
    <div class="followup-mobile-cards" data-testid="followup-mobile-cards">
      <div
        v-for="u in paginatedUnits"
        :key="u.id"
        class="followup-mobile-card"
        :class="{ 'is-selected': selectedUnitIds.includes(u.id) }"
        @click="toggleUnit(u.id)"
      >
        <div class="card-header-bar">
          <div class="cb-wrap" @click.stop="toggleUnit(u.id)">
            <CheckSquare v-if="selectedUnitIds.includes(u.id)" class="w-5 h-5 text-blue-500" />
            <Square v-else class="w-5 h-5 text-slate-400" />
          </div>
          <div class="card-title-group">
            <span class="card-unit-name">{{ u.name }}</span>
            <span class="unit-union-chip">{{ u.union }}</span>
          </div>
          <RiskPill
            :level="u.riskLevel || 'low'"
            :score="u.riskScore"
            :label="u.riskLevelTitlePersian"
          />
          <div class="status-cell-wrap">
            <span :class="['status-badge', isSeal(u.status) ? 'is-seal' : 'is-warning']">
              {{ isSeal(u.status) ? 'اقدام به پلمپ' : 'اخطار ۷۲ ساعته' }}
            </span>
            <span v-if="getFollowupAssignmentInfo(u).isAssigned" class="assigned-pill">
              <CheckCircle2 class="icon-xxs" />
              <span>تخصیص داده شده: {{ getFollowupAssignmentInfo(u).assignedInspectorName || 'تعیین‌شده' }}</span>
            </span>
            <span v-else class="unassigned-pill">
              در انتظار تخصیص
            </span>
          </div>
          <button
            v-if="assignmentSectionTab === 'assigned'"
            type="button"
            class="edit-assign-btn"
            data-testid="mobile-edit-followup-btn"
            @click.stop="emit('editAssignment', u)"
          >
            <Edit3 class="icon-xxs" />
            <span>ویرایش تخصیص</span>
          </button>
        </div>

        <div v-if="u.risk.nonCooperation" class="mobile-banners-stack">
          <NonCoopBanner />
        </div>

        <div class="card-info-grid">
          <div class="card-info-row">
            <User class="icon-xxs text-muted" />
            <span>متصدی: <strong>{{ u.operator }}</strong> (کدملی: {{ fa(u.nationalId) }})</span>
          </div>
          <div v-if="u.mobile" class="card-info-row">
            <Phone class="icon-xxs text-muted" />
            <span>تماس: <a :href="`tel:${u.mobile}`" class="phone-link-text" dir="ltr" @click.stop>{{ fa(u.mobile) }}</a></span>
          </div>
          <div class="card-info-row">
            <MapPin class="icon-xxs text-muted" />
            <span>{{ u.region }} · {{ u.address }}</span>
          </div>
          <div class="card-info-row">
            <span class="violation-pill is-art27" :title="u.violation">
              {{ u.violation || 'ماده ۲۷ قانون نظام صنفی' }}
            </span>
          </div>
          <div class="card-info-row">
            <Clock class="icon-xxs text-muted" />
            <span>مهلت تخصیص:</span>
            <span :class="['deadline-pill', getRemainingDeadlineInfo(u).tone]">
              {{ getRemainingDeadlineInfo(u).label }}
            </span>
          </div>
        </div>
      </div>

      <div v-if="paginatedUnits.length === 0" class="no-data-cell">
        هیچ واحد واجد شرایطی با فیلترهای مشخص‌شده یافت نشد.
      </div>
    </div>

    <!-- Desktop Table -->
    <div class="table-scroll-wrap followup-desktop-table" tabindex="0" role="region" aria-label="جدول تخصیص مأموریت‌های پیگیری">
      <table class="followup-data-table" dir="rtl">
        <thead>
          <tr>
            <th class="th-cb">
              <button type="button" class="cb-btn" @click="toggleSelectPage" title="انتخاب همه">
                <CheckSquare v-if="isPageAllSelected" class="w-4 h-4 text-blue-500" />
                <Square v-else class="w-4 h-4 text-slate-400" />
              </button>
            </th>
            <th class="th-unit">نام واحد صنفی و اتحادیه</th>
            <th>سطح ریسک</th>
            <th>متصدی و کدملی</th>
            <th>شماره همراه</th>
            <th>نشانی و منطقه</th>
            <th>علت بازرسی</th>
            <th>مهلت باقی‌مانده تخصیص</th>
            <th>بازرس اقدام قبلی</th>
            <th>وضعیت پرونده</th>
          </tr>
        </thead>
        <tbody>
          <tr
            v-for="u in paginatedUnits"
            :key="u.id"
            class="table-row"
            :class="{ 'is-selected': selectedUnitIds.includes(u.id) }"
            @click="toggleUnit(u.id)"
          >
            <td class="td-cb" @click.stop="toggleUnit(u.id)">
              <button type="button" class="cb-btn">
                <CheckSquare v-if="selectedUnitIds.includes(u.id)" class="w-4 h-4 text-blue-500" />
                <Square v-else class="w-4 h-4 text-slate-400" />
              </button>
            </td>

            <td class="td-unit">
              <div class="unit-cell-wrap">
                <span class="unit-name-text">{{ u.name }}</span>
                <span class="unit-union-chip">{{ u.union }}</span>
              </div>
            </td>

            <td>
              <RiskPill
                :level="u.riskLevel || 'low'"
                :score="u.riskScore"
                :label="u.riskLevelTitlePersian"
              />
            </td>

            <td>
              <div class="op-cell-wrap">
                <span class="op-name-text">{{ u.operator }}</span>
                <span class="op-id-text">کدملی: {{ fa(u.nationalId) }}</span>
              </div>
            </td>

            <td>
              <a v-if="u.mobile" :href="`tel:${u.mobile}`" class="phone-link-text" dir="ltr" @click.stop>
                {{ fa(u.mobile) }}
              </a>
              <span v-else class="birth-date-text">—</span>
            </td>

            <td>
              <div class="address-cell-wrap" :title="u.address">
                <span class="region-text">{{ u.region }}</span>
                <span class="addr-text">{{ u.address }}</span>
              </div>
            </td>

            <td>
              <span class="violation-pill is-art27" :title="u.violation">
                {{ u.violation || 'ماده ۲۷ قانون نظام صنفی' }}
              </span>
            </td>

            <td>
              <div class="op-cell-wrap">
                <span :class="['deadline-pill', getRemainingDeadlineInfo(u).tone]">
                  {{ getRemainingDeadlineInfo(u).label }}
                </span>
                <span class="op-id-text">{{ getRemainingDeadlineInfo(u).subLabel }}</span>
              </div>
            </td>

            <td>
              <div class="op-cell-wrap">
                <span class="op-name-text">{{ getInspector(u).name }}</span>
                <span class="op-id-text">({{ getInspector(u).label }})</span>
              </div>
            </td>

            <td>
              <div class="status-cell-wrap">
                <span :class="['status-badge', isSeal(u.status) ? 'is-seal' : 'is-warning']">
                  {{ isSeal(u.status) ? 'اقدام به پلمپ' : 'اخطار ۷۲ ساعته' }}
                </span>
                <span v-if="getFollowupAssignmentInfo(u).isAssigned" class="assigned-pill" :title="`تخصیص داده شده به بازرس: ${getFollowupAssignmentInfo(u).assignedInspectorName || 'تعیین‌شده'}`">
                  <CheckCircle2 class="icon-xxs" />
                  <span>تخصیص داده شده ({{ getFollowupAssignmentInfo(u).assignedInspectorName || 'تعیین‌شده' }})</span>
                </span>
                <span v-else class="unassigned-pill">
                  در انتظار تخصیص
                </span>
                <button
                  v-if="assignmentSectionTab === 'assigned'"
                  type="button"
                  class="edit-assign-btn"
                  data-testid="edit-followup-btn"
                  @click.stop="emit('editAssignment', u)"
                >
                  <Edit3 class="icon-xxs" />
                  <span>ویرایش</span>
                </button>
              </div>
            </td>
          </tr>

          <tr v-if="paginatedUnits.length === 0">
            <td colspan="10" class="no-data-cell">هیچ واحد واجد شرایطی با فیلترهای مشخص‌شده یافت نشد.</td>
          </tr>
        </tbody>
      </table>
    </div>

    <div class="pagination-bar">
      <div class="page-summary">
        نمایش ردیف‌های {{ fa((currentPage - 1) * pageSize + (filteredUnits.length ? 1 : 0)) }} تا
        {{ fa(Math.min(currentPage * pageSize, filteredUnits.length)) }} از مجموع {{ fa(filteredUnits.length) }} رکورد
      </div>

      <div class="pagination-controls">
        <button
          type="button"
          class="page-nav-btn"
          :disabled="currentPage <= 1"
          @click="currentPage--"
          title="صفحه قبلی"
        >
          <ChevronRight class="w-4 h-4" />
          <span>قبلی</span>
        </button>

        <span class="page-current">صفحه {{ fa(currentPage) }} از {{ fa(totalPages) }}</span>

        <button
          type="button"
          class="page-nav-btn"
          :disabled="currentPage >= totalPages"
          @click="currentPage++"
          title="صفحه بعدی"
        >
          <span>بعدی</span>
          <ChevronLeft class="w-4 h-4" />
        </button>
      </div>
    </div>

    <div v-if="selectedUnitIds.length > 0" class="batch-bar">
      <div class="batch-info">
        <span class="count-pill">{{ fa(selectedUnitIds.length) }}</span>
        <span>واحد صنفی {{ selectedHasAssigned ? 'جهت ویرایش / اعزام بازرس جدید' : 'جهت تخصیص مأموریت' }} انتخاب شده است</span>
      </div>

      <div class="row items-center q-gutter-sm">
        <button
          v-if="selectedUnitIds.length === 1"
          type="button"
          class="assign-btn"
          style="background-color: #f59e0b;"
          @click="openSelectedRiskDetail"
          data-testid="followup-risk-detail-btn"
        >
          <ShieldAlert class="w-4 h-4" />
          <span>جزئیات ریسک</span>
        </button>

        <button type="button" class="assign-btn" @click="handleAssign" data-testid="open-assign-batch-btn">
          <Send class="w-4 h-4" />
          <span>{{ selectedHasAssigned ? 'اعزام / تغییر بازرس' : 'تخصیص مأموریت به بازرس اتاق اصناف' }}</span>
        </button>
      </div>
    </div>

    <ShopRiskDetailDialog
      v-model="showRiskDetailDialog"
      :unit="riskDetailUnit"
    />
  </div>
</template>

<style scoped lang="scss">
.table-card {
  display: flex; flex-direction: column; background-color: var(--card);
  border: 1px solid var(--border); border-radius: 1rem; overflow: hidden;
  box-shadow: 0 2px 8px rgba(0, 0, 0, 0.04); width: 100%;
}

.followup-mobile-cards {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  padding: 0.875rem;

  @media (min-width: 900px) {
    display: none;
  }
}

.followup-mobile-card {
  display: flex;
  flex-direction: column;
  gap: 0.625rem;
  padding: 0.875rem;
  background-color: var(--card);
  border: 1px solid var(--border);
  border-radius: var(--radius-lg);
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover {
    border-color: var(--primary);
  }

  &.is-selected {
    background-color: oklch(from var(--primary) l c h / 6%);
    border-color: var(--primary);
    box-shadow: 0 0 0 1px var(--primary);
  }
}

.card-header-bar {
  display: flex;
  align-items: center;
  gap: 0.625rem;
}

.cb-wrap {
  display: flex;
  align-items: center;
  justify-content: center;
}

.card-title-group {
  flex: 1;
  display: flex;
  flex-direction: column;
  gap: 0.15rem;
}

.card-unit-name {
  font-weight: 700;
  font-size: 0.875rem;
  color: var(--foreground);
}

.card-info-grid {
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
  padding-inline-start: 1.75rem;
  font-size: 0.75rem;
}

.card-info-row {
  display: flex;
  align-items: center;
  gap: 0.35rem;
  color: var(--foreground);
}

.icon-xxs {
  width: 0.75rem;
  height: 0.75rem;
}

.followup-desktop-table {
  display: none;

  @media (min-width: 900px) {
    display: block;
  }
}

.table-scroll-wrap { overflow-x: auto; width: 100%; }
.followup-data-table {
  width: 100%; border-collapse: collapse; min-width: 960px;
  th {
    padding: 0.85rem 0.75rem; font-weight: 700; color: var(--muted-foreground);
    font-size: 0.775rem; white-space: nowrap; text-align: center;
    background-color: var(--muted); border-block-end: 1px solid var(--border);
    &.th-unit { text-align: right; }
    &.th-cb { width: 2.75rem; text-align: center; }
  }
  tbody tr.table-row {
    border-top: 1px solid var(--border); transition: background-color 0.15s; cursor: pointer;
    &:hover { background-color: oklch(from var(--primary) l c h / 4%); }
    &.is-selected {
      background-color: oklch(from var(--primary) l c h / 8%);
      .unit-name-text { color: var(--primary); }
    }
    td {
      padding: 0.75rem 0.65rem; vertical-align: middle; white-space: nowrap;
      text-align: center; color: var(--foreground); font-size: 0.8125rem;
      &.td-unit { text-align: right; }
      &.td-cb { width: 2.75rem; }
    }
  }
}
.cb-btn { background: transparent; border: none; cursor: pointer; display: inline-flex; align-items: center; justify-content: center; }
.unit-cell-wrap {
  display: flex; flex-direction: column; align-items: flex-start; text-align: right; gap: 0.15rem;
  .unit-name-text { font-weight: 700; color: var(--foreground); font-size: 0.875rem; }
  .unit-union-chip { font-size: 0.6875rem; color: var(--primary); font-weight: 600; }
}
.op-cell-wrap {
  display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 0.12rem;
  .op-name-text { font-weight: 700; color: var(--foreground); font-size: 0.8125rem; }
  .op-id-text { font-size: 0.6875rem; color: var(--muted-foreground); }
}
.birth-date-text { font-size: 0.75rem; color: var(--foreground); }
.phone-link-text {
  font-size: 0.8rem; font-weight: 600; color: var(--foreground); text-decoration: none;
  direction: ltr; display: inline-block; &:hover { color: var(--primary); text-decoration: underline; }
}
.address-cell-wrap {
  display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 0.12rem;
  .region-text { font-weight: 600; color: var(--foreground); font-size: 0.75rem; }
  .addr-text { font-size: 0.6875rem; color: var(--muted-foreground); max-width: 12rem; overflow: hidden; text-overflow: ellipsis; }
}
.violation-pill {
  display: inline-block; padding: 0.2rem 0.5rem; border-radius: 0.35rem; font-size: 0.6875rem;
  font-weight: 700; max-width: 11rem; overflow: hidden; text-overflow: ellipsis;
  &.is-art27 { background-color: oklch(from #ea580c l c h / 12%); color: #c2410c; border: 1px solid oklch(from #ea580c l c h / 25%); }
}
.status-cell-wrap {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 0.25rem;
}

.assigned-pill {
  display: inline-flex;
  align-items: center;
  gap: 0.2rem;
  padding: 0.15rem 0.45rem;
  border-radius: 9999px;
  font-size: 0.6875rem;
  font-weight: 700;
  background-color: rgba(16, 185, 129, 0.12);
  color: #047857;
  border: 1px solid rgba(16, 185, 129, 0.25);
  white-space: nowrap;
}

.unassigned-pill {
  display: inline-flex;
  align-items: center;
  padding: 0.15rem 0.45rem;
  border-radius: 9999px;
  font-size: 0.6875rem;
  font-weight: 600;
  background-color: var(--muted);
  color: var(--muted-foreground);
  border: 1px dashed var(--border);
  white-space: nowrap;
}

.status-badge {
  display: inline-block; font-size: 0.6875rem; font-weight: 700; padding: 0.1875rem 0.5rem; border-radius: 0.35rem;
  &.is-warning { background-color: oklch(from #f59e0b l c h / 15%); color: #f59e0b; border: 1px solid oklch(from #f59e0b l c h / 30%); }
  &.is-seal { background-color: oklch(from #ef4444 l c h / 15%); color: #ef4444; border: 1px solid oklch(from #ef4444 l c h / 30%); }
}
.no-data-cell { text-align: center; padding: 2.5rem; color: var(--muted-foreground); font-size: 0.8125rem; }
.pagination-bar {
  display: flex; align-items: center; justify-content: space-between; padding: 0.75rem 1rem;
  background-color: var(--muted); border-block-start: 1px solid var(--border); flex-wrap: wrap; gap: 0.5rem;
}
.page-summary { font-size: 0.75rem; color: var(--muted-foreground); }
.pagination-controls { display: flex; align-items: center; gap: 0.5rem; }
.page-nav-btn {
  display: inline-flex; align-items: center; gap: 0.25rem; padding: 0.25rem 0.625rem; font-size: 0.75rem;
  background-color: var(--card); border: 1px solid var(--border); border-radius: 0.4rem; color: var(--foreground);
  cursor: pointer; transition: all 0.15s;
  &:hover:not(:disabled) { border-color: var(--primary); color: var(--primary); }
  &:disabled { opacity: 0.4; cursor: not-allowed; }
}
.page-current { font-size: 0.75rem; font-weight: 700; color: var(--foreground); }
.batch-bar {
  display: flex; align-items: center; justify-content: space-between; padding: 0.75rem 1.25rem;
  background-color: var(--card); border-block-start: 1px solid var(--border); gap: 1rem;
}
.batch-info { display: flex; align-items: center; gap: 0.5rem; font-size: 0.8125rem; color: var(--foreground); }
.count-pill {
  display: inline-flex; align-items: center; justify-content: center; min-width: 1.35rem; height: 1.35rem;
  padding: 0 0.35rem; background-color: var(--primary); color: #ffffff; font-weight: 700; border-radius: 9999px; font-size: 0.75rem;
}
.assign-btn {
  display: inline-flex; align-items: center; gap: 0.4rem; height: 2.35rem; padding-inline: 1.15rem;
  background-color: var(--primary); color: #ffffff; font-size: 0.75rem; font-weight: 700;
  border: none; border-radius: 0.5rem; cursor: pointer; transition: opacity 0.15s;
  &:hover { opacity: 0.9; }
}
.mobile-banners-stack {
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
  margin-block-end: 0.5rem;
}
.deadline-pill {
  display: inline-flex;
  align-items: center;
  padding: 0.18rem 0.52rem;
  border-radius: 999px;
  font-size: 0.71rem;
  font-weight: 700;
  white-space: nowrap;
  &.is-early { background-color: rgba(16, 185, 129, 0.15); color: #047857; }
  &.is-due { background-color: rgba(245, 158, 11, 0.18); color: #b45309; }
  &.is-overdue { background-color: rgba(239, 68, 68, 0.16); color: #b91c1c; }
}

.section-tabs-bar {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
  padding: 0.875rem 1rem 0;
  border-block-end: 1px solid var(--border);
  background-color: var(--card);
}

.section-tab-btn {
  display: inline-flex;
  align-items: center;
  gap: 0.4rem;
  padding: 0.5rem 1rem;
  font-size: 0.8125rem;
  font-weight: 600;
  color: var(--muted-foreground);
  background: transparent;
  border: none;
  border-block-end: 2px solid transparent;
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover {
    color: var(--foreground);
  }

  &.is-active {
    color: var(--primary);
    border-block-end-color: var(--primary);
  }
}

.edit-assign-btn {
  display: inline-flex;
  align-items: center;
  gap: 0.25rem;
  margin-block-start: 0.25rem;
  padding: 0.25rem 0.6rem;
  font-size: 0.72rem;
  font-weight: 600;
  color: var(--primary);
  background-color: oklch(from var(--primary) l c h / 10%);
  border: 1px solid oklch(from var(--primary) l c h / 30%);
  border-radius: 0.375rem;
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover {
    background-color: var(--primary);
    color: #ffffff;
  }
}
</style>
