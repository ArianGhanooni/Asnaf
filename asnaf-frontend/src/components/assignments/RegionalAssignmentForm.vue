<script setup lang="ts">
import { ref, computed, onMounted, watch } from 'vue';
import { useUnionsStore } from 'src/stores/unions';
import { useChamberUsersStore } from 'src/stores/chamberUsers';
import { useUnitsStore } from 'src/stores/units';
import { api } from 'src/boot/axios';
import { ahvazNeighborhoods } from 'src/utils/ahvazNeighborhoods';
import { statusLabels, type CaseStatus, type Mission, type RegionalAssignmentInput } from 'src/types/asnaf';
import type { UnifiedUserDTO } from 'src/types/users';
import type { ConstantDTO } from 'src/types/constants';
import { formatGregorianToJalali } from 'src/utils/jalali';
import { normalizeDigits } from 'src/utils/sharedValidators';
import { fa } from 'src/utils/fa';
import MissionDetailDialog from 'src/components/missions/MissionDetailDialog.vue';
import AutoCompleteSelect from 'src/components/common/AutoCompleteSelect.vue';
import {
  Calendar,
  Send,
  CheckCircle2,
  CheckSquare,
  Square,
  Search,
  X,
  Users,
  UserCheck,
  RefreshCw,
  Info,
  Eye,
  History,
} from 'lucide-vue-next';

const props = withDefaults(
  defineProps<{
    submitting?: boolean;
    resetTrigger?: number;
  }>(),
  {
    submitting: false,
    resetTrigger: 0,
  },
);

const emit = defineEmits<{ (e: 'submit', p: RegionalAssignmentInput): void }>();

const unionsStore = useUnionsStore();
const chamberUsersStore = useChamberUsersStore();
const unitsStore = useUnitsStore();

interface DynamicRegion {
  id: string;
  title: string;
  constantValue: string;
  neighborhoods: Array<{ id: string; title: string }>;
}

const REGIONS_ROOT_CONSTANT_ID = '36f720a6-c541-4bff-ba37-65ae7f5e7a08';

const dynamicRegions = ref<DynamicRegion[]>([]);
const loadingRegions = ref(false);

const selectedUnionId = ref<string>('all');
const selectedInspectors = ref<UnifiedUserDTO[]>([]);
const inspectorSearch = ref<string>('');

const selectedRegions = ref<string[]>(['منطقه ۲']);
const selectedNeighborhoods = ref<string[]>(['کیانپارس', 'کیان‌آباد']);
const todayJalali = formatGregorianToJalali(new Date()) || '1405/08/05';
const missionDate = ref(todayJalali);
const missionEndDate = ref(todayJalali);
const missionNotes = ref('');
const isSubmitting = ref(false);

onMounted(async () => {
  if (unionsStore.unions.length === 0 && !unionsStore.loadingUnions) {
    void unionsStore.fetchUnions();
  }
  if (chamberUsersStore.unifiedUsers.length === 0 && !chamberUsersStore.loadingUsers) {
    void chamberUsersStore.fetchUnifiedUsers();
  }
  if (unitsStore.missions.length === 0 && !unitsStore.loadingMissions) {
    void unitsStore.fetchMissions();
  }
  await loadRegionsAndNeighborhoods();
});

watch(
  () => props.resetTrigger,
  () => {
    selectedInspectors.value = [];
    missionNotes.value = '';
  },
);

// Whenever union selection changes, clear previously selected inspector(s)
watch(selectedUnionId, () => {
  selectedInspectors.value = [];
  inspectorSearch.value = '';
});

async function loadRegionsAndNeighborhoods(): Promise<void> {
  loadingRegions.value = true;
  try {
    const resp = await api.get<ConstantDTO[]>(`/Constant/ChildsByRootId/${REGIONS_ROOT_CONSTANT_ID}`);
    const regionsList = resp.data || [];

    const loaded = await Promise.all(
      regionsList.map(async (r) => {
        try {
          const nResp = await api.get<ConstantDTO[]>(`/Constant/ChildsByRootId/${r.id}`);
          return {
            id: r.id,
            title: r.title || r.constantValue || '',
            constantValue: r.constantValue || '',
            neighborhoods: (nResp.data || []).map((n) => ({
              id: n.id,
              title: n.title || '',
            })),
          };
        } catch {
          return {
            id: r.id,
            title: r.title || r.constantValue || '',
            constantValue: r.constantValue || '',
            neighborhoods: [],
          };
        }
      })
    );

    if (loaded.length > 0) {
      dynamicRegions.value = loaded.sort((a, b) => a.title.localeCompare(b.title, 'fa'));
      // Sync initial neighborhoods if needed
      updateNeighborhoods();
    }
  } catch (e) {
    console.warn('Failed to load regions from /Constant, fallback to static ahvazNeighborhoods:', e);
  } finally {
    loadingRegions.value = false;
  }
}

// Available regions (from tblConstant or static fallback)
const allRegions = computed<string[]>(() => {
  if (dynamicRegions.value.length > 0) {
    return dynamicRegions.value.map((r) => r.title);
  }
  return ['منطقه ۱', 'منطقه ۲', 'منطقه ۳', 'منطقه ۴', 'منطقه ۵', 'منطقه ۶', 'منطقه ۷', 'منطقه ۸'];
});

// Available neighborhoods for currently selected regions
const availableNeighborhoodItems = computed<Array<{ id: string; title: string; region: string }>>(() => {
  if (dynamicRegions.value.length > 0) {
    const list: Array<{ id: string; title: string; region: string }> = [];
    dynamicRegions.value.forEach((r) => {
      if (selectedRegions.value.includes(r.title)) {
        r.neighborhoods.forEach((n) => {
          list.push({ id: n.id, title: n.title, region: r.title });
        });
      }
    });
    return list;
  }

  // Fallback to static ahvazNeighborhoods
  return ahvazNeighborhoods
    .filter((n) => selectedRegions.value.includes(n.region))
    .map((n) => ({ id: n.constantId, title: n.name, region: n.region }));
});

const availableNeighborhoodNames = computed<string[]>(() =>
  availableNeighborhoodItems.value.map((n) => n.title)
);

const groupedNeighborhoodsByRegion = computed<Array<{ region: string; items: Array<{ id: string; title: string }> }>>(() => {
  const map = new Map<string, Array<{ id: string; title: string }>>();
  for (const r of selectedRegions.value) {
    map.set(r, []);
  }
  for (const item of availableNeighborhoodItems.value) {
    const arr = map.get(item.region) ?? [];
    arr.push({ id: item.id, title: item.title });
    map.set(item.region, arr);
  }
  return Array.from(map.entries())
    .filter(([, items]) => items.length > 0)
    .map(([region, items]) => ({ region, items }));
});

function isRegionNeighborhoodsAllSelected(regionItems: Array<{ id: string; title: string }>): boolean {
  return regionItems.length > 0 && regionItems.every((i) => selectedNeighborhoods.value.includes(i.title));
}

function toggleRegionNeighborhoods(regionItems: Array<{ id: string; title: string }>): void {
  const titles = regionItems.map((i) => i.title);
  if (isRegionNeighborhoodsAllSelected(regionItems)) {
    const remaining = selectedNeighborhoods.value.filter((n) => !titles.includes(n));
    selectedNeighborhoods.value = remaining.length > 0 ? remaining : selectedNeighborhoods.value.slice(0, 1);
  } else {
    const set = new Set([...selectedNeighborhoods.value, ...titles]);
    selectedNeighborhoods.value = Array.from(set);
  }
}

const isAllNeighborhoodsSelected = computed(() => {
  if (!availableNeighborhoodNames.value.length) return false;
  return availableNeighborhoodNames.value.every((n) => selectedNeighborhoods.value.includes(n));
});

function toggleSelectAllNeighborhoods(): void {
  selectedNeighborhoods.value = isAllNeighborhoodsSelected.value
    ? []
    : [...availableNeighborhoodNames.value];
}

function toggleRegion(r: string): void {
  const idx = selectedRegions.value.indexOf(r);
  if (idx > -1) {
    if (selectedRegions.value.length > 1) selectedRegions.value.splice(idx, 1);
  } else {
    selectedRegions.value.push(r);
  }
  updateNeighborhoods();
}

function updateNeighborhoods(): void {
  selectedNeighborhoods.value = selectedNeighborhoods.value.filter((n) =>
    availableNeighborhoodNames.value.includes(n)
  );
  if (selectedNeighborhoods.value.length === 0 && availableNeighborhoodNames.value[0]) {
    selectedNeighborhoods.value.push(availableNeighborhoodNames.value[0]);
  }
}

function toggleNeighborhood(n: string): void {
  const idx = selectedNeighborhoods.value.indexOf(n);
  if (idx > -1) {
    if (selectedNeighborhoods.value.length > 1) selectedNeighborhoods.value.splice(idx, 1);
  } else {
    selectedNeighborhoods.value.push(n);
  }
}

// Eligible inspectors: ONLY users with role 'inspector' or 'roomInspector'
// Filtered by union if a specific union is selected
const eligibleInspectors = computed<UnifiedUserDTO[]>(() => {
  const users = chamberUsersStore.unifiedUsers || [];

  // Filter users with role 'inspector' or 'roomInspector'
  const inspectorsOnly = users.filter((u) => {
    const role = (u.role || '').toLowerCase();
    const isEligibleRole = role === 'inspector' || role === 'roominspector';
    return isEligibleRole && u.isActive !== false;
  });

  if (selectedUnionId.value === 'all') {
    return inspectorsOnly;
  }

  // Specific union selected: only inspectors belonging to that union
  const targetUnion = unionsStore.unions.find((u) => String(u.id) === String(selectedUnionId.value));
  const unionName = targetUnion?.name ? targetUnion.name.trim().toLowerCase() : '';

  return inspectorsOnly.filter((u) => {
    if (u.unionId && String(u.unionId).toLowerCase() === String(selectedUnionId.value).toLowerCase()) {
      return true;
    }
    if (unionName && u.org && u.org.trim().toLowerCase().includes(unionName)) {
      return true;
    }
    return false;
  });
});

// Search filtered inspectors
const filteredEligibleInspectors = computed<UnifiedUserDTO[]>(() => {
  const q = inspectorSearch.value.trim().toLowerCase();
  if (!q) return eligibleInspectors.value;
  return eligibleInspectors.value.filter(
    (u) =>
      u.fullName.toLowerCase().includes(q) ||
      (u.mobile && u.mobile.includes(q)) ||
      (u.org && u.org.toLowerCase().includes(q))
  );
});

const isAllInspectorsSelected = computed(() => {
  if (eligibleInspectors.value.length === 0) return false;
  return eligibleInspectors.value.every((ins) =>
    selectedInspectors.value.some((si) => si.id === ins.id)
  );
});

function toggleInspector(ins: UnifiedUserDTO): void {
  const idx = selectedInspectors.value.findIndex((si) => si.id === ins.id);
  if (idx > -1) {
    selectedInspectors.value.splice(idx, 1);
  } else {
    selectedInspectors.value.push(ins);
  }
}

function removeSelectedInspector(insId: string): void {
  selectedInspectors.value = selectedInspectors.value.filter((si) => si.id !== insId);
}

function toggleSelectAllInspectors(): void {
  if (isAllInspectorsSelected.value) {
    selectedInspectors.value = [];
  } else {
    selectedInspectors.value = [...eligibleInspectors.value];
  }
}

function normalizeComparableDate(dateStr?: string | null): string {
  const clean = normalizeDigits(dateStr || '').trim().replace(/-/g, '/');
  const m = clean.match(/^(\d{4})\/(\d{1,2})\/(\d{1,2})/);
  if (!m || !m[1] || !m[2] || !m[3]) return '';
  return `${m[1]}/${m[2].padStart(2, '0')}/${m[3].padStart(2, '0')}`;
}

function getInspectorActiveMissions(ins: UnifiedUserDTO): Mission[] {
  const idLower = String(ins.id || '').toLowerCase();
  const nameClean = (ins.fullName || '').trim();
  return unitsStore.missions.filter((m) => {
    if (m.status === 'done') return false;
    const latest = (m.latestStatus || '').trim().toLowerCase();
    if (['completed', 'done', 'cancelled', 'voided', 'sealed', 'dismissed', 'unsealed'].includes(latest)) {
      return false;
    }
    const isRegional = latest === 'regional_assigned' || (m.allowedNeighborhoodIds && m.allowedNeighborhoodIds.length > 0);
    if (!isRegional) return false;
    return (
      (m.inspectorBaseProfileId && m.inspectorBaseProfileId.toLowerCase() === idLower) ||
      (nameClean && m.inspector === nameClean)
    );
  });
}

function getOverlappingMissions(ins: UnifiedUserDTO): Mission[] {
  const selStart = normalizeComparableDate(missionDate.value);
  const selEnd = normalizeComparableDate(missionEndDate.value || missionDate.value) || selStart;
  if (!selStart || !selEnd) return [];
  return getInspectorActiveMissions(ins).filter((m) => {
    const mStart = normalizeComparableDate(m.startDate || m.date);
    const mEnd = normalizeComparableDate(m.endDate || m.startDate || m.date) || mStart;
    if (!mStart || !mEnd) return false;
    return mStart <= selEnd && mEnd >= selStart;
  });
}

const overlappingInspectorsSummary = computed(() => {
  return selectedInspectors.value
    .map((ins) => ({
      inspector: ins,
      missions: getOverlappingMissions(ins),
    }))
    .filter((entry) => entry.missions.length > 0);
});

const effectiveSubmitting = computed(() => isSubmitting.value || props.submitting);

const showInspectorMissionsDialog = ref(false);
const activeModalInspector = ref<UnifiedUserDTO | null>(null);
const showTraceDialog = ref(false);
const selectedMissionForTrace = ref<Mission | null>(null);

const activeModalMissions = computed<Mission[]>(() => {
  if (!activeModalInspector.value) return [];
  return getInspectorActiveMissions(activeModalInspector.value);
});

function openInspectorMissionsModal(ins: UnifiedUserDTO): void {
  activeModalInspector.value = ins;
  showInspectorMissionsDialog.value = true;
}

function openMissionTrace(m: Mission): void {
  selectedMissionForTrace.value = m;
  showTraceDialog.value = true;
}

function getMissionStatusLabel(status?: string): string {
  if (!status) return 'تخصیص سرکشی منطقه‌ای';
  return statusLabels[status as CaseStatus] || status;
}

function handleSubmit(): void {
  if (selectedInspectors.value.length === 0) return;
  if (selectedNeighborhoods.value.length === 0) return;

  const selectedNeighObjs = availableNeighborhoodItems.value.filter((item) =>
    selectedNeighborhoods.value.includes(item.title)
  );
  const selectedNeighIds = selectedNeighObjs.map((item) => item.id);
  const primaryNeighId = selectedNeighIds[0] || '';

  const selectedUnionObj = unionsStore.unions.find((u) => String(u.id) === String(selectedUnionId.value));
  const unionName = selectedUnionId.value === 'all' ? 'کلیه اتحادیه‌ها' : (selectedUnionObj?.name || 'اتحادیه صنفی');

  emit('submit', {
    inspectorBaseProfileIds: selectedInspectors.value.map((si) => si.id),
    inspectorNames: selectedInspectors.value.map((si) => si.fullName),
    inspectorId: selectedInspectors.value[0]?.id || '',
    inspectorName: selectedInspectors.value.map((si) => si.fullName).join('، '),
    inspectorRole: selectedInspectors.value[0]?.role === 'roomInspector' ? 'room' : 'union',
    unionId: selectedUnionId.value !== 'all' ? selectedUnionId.value : undefined,
    unionName,
    regions: [...selectedRegions.value],
    neighborhoods: [...selectedNeighborhoods.value],
    neighborhoodConstantId: primaryNeighId,
    neighborhoodConstantIds: selectedNeighIds,
    inspectionScope: 'سرکشی میدانی و بازرسی منطقه‌ای',
    priority: 'normal',
    date: missionDate.value,
    startDate: missionDate.value,
    endDate: missionEndDate.value || missionDate.value,
    notes: missionNotes.value,
  });
}
</script>

<template>
  <form class="regional-form" @submit.prevent="handleSubmit" data-testid="regional-assignment-form">
    <!-- انتخاب اتحادیه صنفی هدف (تغییر اتحادیه، بازرسان انتخاب شده را پاک می‌کند) -->
    <div class="form-section">
      <div class="section-title-row">
        <label class="field-label">اتحادیه صنفی هدف</label>
        <span class="sub-hint">با تغییر اتحادیه، لیست بازرسان متناسب با آن به‌روز و خالی می‌شود</span>
      </div>
      <AutoCompleteSelect
        :model-value="selectedUnionId"
        :options="[
          { label: 'کلیه اتحادیه‌ها (سرکشی جامع استانی و عمومی)', value: 'all' },
          ...unionsStore.unions.map((u) => ({ label: u.name, value: u.id })),
        ]"
        test-id="assignment-union-select"
        placeholder="جستجو و انتخاب اتحادیه..."
        @update:model-value="(val) => { selectedUnionId = String(val || 'all'); }"
      />
    </div>

    <!-- انتخاب بازرسان مسئول (چند بازرس همزمان، فقط نقش‌های inspector و roomInspector) -->
    <div class="form-section">
      <div class="section-title-row">
        <div class="title-with-count">
          <label class="field-label">بازرسان مسئول مأموریت (اتاق اصناف یا اتحادیه)</label>
          <span class="count-tag">{{ fa(selectedInspectors.length) }} بازرس انتخاب‌شده</span>
        </div>
        <button
          v-if="eligibleInspectors.length > 0"
          type="button"
          class="select-all-btn"
          @click="toggleSelectAllInspectors"
          data-testid="toggle-all-inspectors-btn"
        >
          <CheckSquare v-if="isAllInspectorsSelected" class="w-3.5 h-3.5 text-blue-500" />
          <Square v-else class="w-3.5 h-3.5 text-slate-400" />
          <span>{{ isAllInspectorsSelected ? 'لغو انتخاب همه' : 'انتخاب همه بازرسان' }}</span>
        </button>
      </div>

      <!-- چیپ‌های بازرسان انتخاب‌شده -->
      <div v-if="selectedInspectors.length > 0" class="selected-inspectors-chips" data-testid="selected-inspectors-group">
        <span
          v-for="ins in selectedInspectors"
          :key="ins.id"
          class="inspector-selected-chip"
        >
          <UserCheck class="w-3.5 h-3.5 text-blue-600" />
          <span class="font-medium">{{ ins.fullName }}</span>
          <span class="badge-role">{{ ins.role === 'roomInspector' ? 'اتاق اصناف' : 'اتحادیه' }}</span>
          <button
            type="button"
            class="chip-remove-btn"
            @click.stop="removeSelectedInspector(ins.id)"
            title="حذف بازرس"
          >
            <X class="w-3 h-3" />
          </button>
        </span>
      </div>

      <!-- جعبه فیلتر و لیست بازرسان مجاز -->
      <div class="inspectors-selector-container">
        <div class="inspector-search-row">
          <Search class="w-4 h-4 search-icon" />
          <input
            v-model="inspectorSearch"
            type="text"
            class="inspector-search-input"
            placeholder=""
            data-testid="inspector-search-input"
          />
        </div>

        <div v-if="chamberUsersStore.loadingUsers" class="loading-state">
          در حال واکشی اطلاعات کاربران و بازرسان سامانه...
        </div>

        <div v-else-if="filteredEligibleInspectors.length === 0" class="empty-state">
          هیچ بازرسی یافت نشد
        </div>

        <div v-else class="inspectors-grid" data-testid="inspectors-grid-group">
          <div
            v-for="ins in filteredEligibleInspectors"
            :key="ins.id"
            role="button"
            tabindex="0"
            class="inspector-card-btn"
            :class="{ 'is-selected': selectedInspectors.some((si) => si.id === ins.id) }"
            @click="toggleInspector(ins)"
            @keydown.enter.prevent="toggleInspector(ins)"
          >
            <CheckCircle2
              v-if="selectedInspectors.some((si) => si.id === ins.id)"
              class="w-4 h-4 check-mark flex-shrink-0"
            />
            <Users v-else class="w-4 h-4 text-slate-400 flex-shrink-0" />
            <div class="inspector-card-info">
              <div class="name-row">
                <span class="name">{{ ins.fullName }}</span>
                <button
                  v-if="getInspectorActiveMissions(ins).length > 0"
                  type="button"
                  class="mission-eye-btn"
                  :data-testid="`btn-view-inspector-missions-${ins.id}`"
                  :title="`مشاهده ${fa(getInspectorActiveMissions(ins).length)} مأموریت فعال`"
                  @click.stop="openInspectorMissionsModal(ins)"
                >
                  <Eye class="w-3.5 h-3.5" />
                  <span class="eye-count-badge">{{ fa(getInspectorActiveMissions(ins).length) }}</span>
                </button>
              </div>
              <span class="meta-row">
                <span class="org-label">{{ ins.org || (ins.role === 'roomInspector' ? 'اتاق اصناف' : 'اتحادیه') }}</span>
                <span v-if="ins.mobile" class="mobile-label">{{ ins.mobile }}</span>
              </span>
            </div>
          </div>
        </div>
      </div>
    </div>

    <!-- مناطق تحت پوشش (خوانده‌شده از Constant) -->
    <div class="form-section">
      <div class="section-title-row">
        <div class="title-with-count">
          <label class="field-label">مناطق تحت پوشش مأموریت (اهواز)</label>
          <span v-if="loadingRegions" class="count-tag">در حال واکشی...</span>
        </div>
        <button
          type="button"
          class="select-all-btn"
          @click="loadRegionsAndNeighborhoods"
          title="بروزرسانی از تعاریف پایه"
        >
          <RefreshCw class="w-3 h-3" :class="{ 'animate-spin': loadingRegions }" />
          <span>بروزرسانی از پایه</span>
        </button>
      </div>
      <div class="chips-container" data-testid="regions-chips-group">
        <button
          v-for="r in allRegions"
          :key="r"
          type="button"
          class="region-chip"
          :class="{ 'is-selected': selectedRegions.includes(r) }"
          @click="toggleRegion(r)"
        >
          <CheckCircle2 v-if="selectedRegions.includes(r)" class="w-3.5 h-3.5 check-mark" />
          <span>{{ r }}</span>
        </button>
      </div>
    </div>

    <!-- محلات هدف بازرسی (خوانده‌شده از Constant زیرمجموعه منطقه) -->
    <div class="form-section">
      <div class="section-title-row">
        <div class="title-with-count">
          <label class="field-label">محلات هدف بازرسی</label>
          <span class="count-tag">{{ fa(availableNeighborhoodNames.length) }} محله</span>
        </div>
        <button
          type="button"
          class="select-all-btn"
          @click="toggleSelectAllNeighborhoods"
          data-testid="toggle-all-neighborhoods-btn"
        >
          <CheckSquare v-if="isAllNeighborhoodsSelected" class="w-3.5 h-3.5 text-blue-500" />
          <Square v-else class="w-3.5 h-3.5 text-slate-400" />
          <span>{{ isAllNeighborhoodsSelected ? 'لغو انتخاب همه' : 'انتخاب همه محلات' }}</span>
        </button>
      </div>
      <div class="neighborhoods-grouped-box" data-testid="neighborhoods-chips-group">
        <div
          v-for="grp in groupedNeighborhoodsByRegion"
          :key="grp.region"
          class="region-neigh-group"
        >
          <div class="region-neigh-header">
            <span class="region-neigh-title">{{ grp.region }} ({{ fa(grp.items.length) }} محله)</span>
            <button
              type="button"
              class="region-neigh-toggle"
              @click="toggleRegionNeighborhoods(grp.items)"
            >
              {{ isRegionNeighborhoodsAllSelected(grp.items) ? 'لغو این منطقه' : 'انتخاب کل این منطقه' }}
            </button>
          </div>
          <div class="neighborhoods-scroll-box">
            <button
              v-for="n in grp.items"
              :key="n.id || n.title"
              type="button"
              class="neighborhood-chip"
              :class="{ 'is-selected': selectedNeighborhoods.includes(n.title) }"
              @click="toggleNeighborhood(n.title)"
            >
              <CheckCircle2 v-if="selectedNeighborhoods.includes(n.title)" class="w-3 h-3 check-mark" />
              <span>{{ n.title }}</span>
            </button>
          </div>
        </div>
      </div>
    </div>

    <!-- تاریخ اجرا و تاریخ پایان ماموریت -->
    <div class="form-grid-2">
      <div class="field-group">
        <label class="field-label">تاریخ اجرای ماموریت</label>
        <div class="date-picker-wrap">
          <input
            v-model="missionDate"
            type="text"
            class="standard-input date-input"
            placeholder=""
            data-testid="assignment-date-input"
          />
          <button type="button" class="calendar-trigger-btn" title="تقویم شمسی کوازار">
            <Calendar class="w-4 h-4 icon-calendar" />
            <q-popup-proxy cover transition-show="scale" transition-hide="scale">
              <q-date v-model="missionDate" calendar="persian" mask="YYYY/MM/DD" today-btn>
                <div class="row items-center justify-end q-pa-xs">
                  <q-btn v-close-popup label="بستن" color="primary" dense flat />
                </div>
              </q-date>
            </q-popup-proxy>
          </button>
        </div>
      </div>

      <div class="field-group">
        <label class="field-label">تاریخ پایان ماموریت</label>
        <div class="date-picker-wrap">
          <input
            v-model="missionEndDate"
            type="text"
            class="standard-input date-input"
            placeholder=""
            data-testid="assignment-end-date-input"
          />
          <button type="button" class="calendar-trigger-btn" title="تقویم شمسی کوازار">
            <Calendar class="w-4 h-4 icon-calendar" />
            <q-popup-proxy cover transition-show="scale" transition-hide="scale">
              <q-date v-model="missionEndDate" calendar="persian" mask="YYYY/MM/DD" today-btn>
                <div class="row items-center justify-end q-pa-xs">
                  <q-btn v-close-popup label="بستن" color="primary" dense flat />
                </div>
              </q-date>
            </q-popup-proxy>
          </button>
        </div>
      </div>
    </div>

    <!-- فیلد توضیحات و دستور اقدام (بلوک اولویت طبق درخواست کاربر به طور کامل حذف شد) -->
    <div class="form-section">
      <label class="field-label">توضیحات و دستور اقدام مأموریت</label>
      <input
        v-model="missionNotes"
        type="text"
        class="standard-input"
        placeholder=""
        data-testid="assignment-notes-input"
      />
    </div>

    <!-- باکس اطلاع‌رسانی ادغام خودکار برای بازرسان دارای مأموریت فعال در بازه انتخابی -->
    <div
      v-if="overlappingInspectorsSummary.length > 0"
      class="merge-notice-banner"
      data-testid="regional-merge-notice"
    >
      <Info class="w-4 h-4 merge-notice-icon flex-shrink-0" />
      <div class="merge-notice-content">
        <div class="merge-notice-title">
          ادغام خودکار محله‌ها با مأموریت فعال قبلی ({{ fa(overlappingInspectorsSummary.length) }} بازرس)
        </div>
        <div class="merge-notice-desc">
          بازرسان زیر در بازه انتخاب‌شده دارای مأموریت فعال هستند؛ با ثبت، محله‌های جدید به‌صورت خودکار به مأموریت فعال قبلی آن‌ها اضافه (ادغام) می‌شود:
        </div>
        <ul class="merge-notice-list">
          <li v-for="entry in overlappingInspectorsSummary" :key="entry.inspector.id">
            <strong>{{ entry.inspector.fullName }}</strong>:
            <span v-if="entry.missions[0]">
              بازه {{ fa(entry.missions[0].startDate || entry.missions[0].date || '—') }} تا {{ fa(entry.missions[0].endDate || entry.missions[0].date || '—') }}
              ({{ fa(entry.missions[0].allowedNeighborhoodNames?.length || 1) }} محله قبلی)
            </span>
          </li>
        </ul>
      </div>
    </div>

    <!-- دکمه ثبت و ابلاغ حکم ماموریت -->
    <div class="form-actions">
      <button
        type="submit"
        class="submit-button"
        :disabled="selectedInspectors.length === 0 || selectedNeighborhoods.length === 0 || effectiveSubmitting"
        data-testid="submit-regional-assignment-btn"
      >
        <Send class="w-4 h-4 icon" />
        <span>{{ effectiveSubmitting ? 'در حال ثبت و ابلاغ...' : `صدور و ابلاغ حکم مأموریت منطقه‌ای (${fa(selectedInspectors.length)} بازرس)` }}</span>
      </button>
    </div>

    <!-- دیالوگ مشاهده لیست مأموریت‌های فعال هر بازرس (نسخه دسکتاپ و موبایل جداگانه) -->
    <q-dialog v-model="showInspectorMissionsDialog">
      <div class="inspector-missions-modal" dir="rtl" data-testid="inspector-active-missions-modal">
        <div class="modal-header">
          <div class="modal-title-group">
            <h3 class="modal-title">
              لیست مأموریت‌های فعال: {{ activeModalInspector?.fullName }}
            </h3>
            <span class="modal-subtitle">
              {{ activeModalInspector?.org || (activeModalInspector?.role === 'roomInspector' ? 'بازرس اتاق اصناف' : 'بازرس اتحادیه') }}
              — {{ fa(activeModalMissions.length) }} مأموریت فعال
            </span>
          </div>
          <button
            type="button"
            class="modal-close-btn"
            @click="showInspectorMissionsDialog = false"
          >
            <X class="w-4 h-4" />
          </button>
        </div>

        <div class="modal-body">
          <div v-if="activeModalMissions.length === 0" class="empty-state">
            هیچ مأموریت فعالی برای این بازرس یافت نشد.
          </div>

          <template v-else>
            <!-- ۱. نسخه دسکتاپ (جدول) -->
            <div class="desktop-only-view">
              <table class="modal-missions-table">
                <thead>
                  <tr>
                    <th>عنوان مأموریت</th>
                    <th>بازه زمانی</th>
                    <th>منطقه و محلات مجاز</th>
                    <th>وضعیت</th>
                    <th>چرخه کاری</th>
                  </tr>
                </thead>
                <tbody>
                  <tr v-for="m in activeModalMissions" :key="m.backendId || m.id">
                    <td class="font-bold col-title">{{ m.title || m.type || 'سرکشی منطقه‌ای' }}</td>
                    <td class="col-nowrap">
                      {{ fa(m.startDate || m.date || '—') }}
                      <template v-if="m.endDate && m.endDate !== (m.startDate || m.date)">
                        تا {{ fa(m.endDate) }}
                      </template>
                    </td>
                    <td class="col-neighs">
                      <div class="neigh-badges-wrap">
                        <template v-if="m.allowedNeighborhoodNames && m.allowedNeighborhoodNames.length > 0">
                          <span
                            v-for="nName in m.allowedNeighborhoodNames"
                            :key="nName"
                            class="neigh-mini-badge"
                          >
                            {{ nName }}
                          </span>
                        </template>
                        <span v-else class="neigh-mini-badge">{{ m.region }} - {{ m.place }}</span>
                      </div>
                    </td>
                    <td>
                      <span class="status-badge">{{ getMissionStatusLabel(m.latestStatus || m.status) }}</span>
                    </td>
                    <td>
                      <button
                        type="button"
                        class="trace-btn"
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

            <!-- ۲. نسخه موبایل (کارت‌های مجزا) -->
            <div class="mobile-only-view">
              <div
                v-for="m in activeModalMissions"
                :key="m.backendId || m.id"
                class="mobile-mission-card"
              >
                <div class="m-card-header">
                  <div class="m-card-title">{{ m.title || m.type || 'سرکشی منطقه‌ای' }}</div>
                  <span class="status-badge">{{ getMissionStatusLabel(m.latestStatus || m.status) }}</span>
                </div>
                <div class="m-card-row">
                  <span class="m-label">بازه زمانی:</span>
                  <span class="m-val">
                    {{ fa(m.startDate || m.date || '—') }}
                    <template v-if="m.endDate && m.endDate !== (m.startDate || m.date)">
                      تا {{ fa(m.endDate) }}
                    </template>
                  </span>
                </div>
                <div class="m-card-row is-col">
                  <span class="m-label">محلات مجاز ({{ fa(m.allowedNeighborhoodNames?.length || 1) }} محله):</span>
                  <div class="neigh-badges-wrap">
                    <template v-if="m.allowedNeighborhoodNames && m.allowedNeighborhoodNames.length > 0">
                      <span
                        v-for="nName in m.allowedNeighborhoodNames"
                        :key="nName"
                        class="neigh-mini-badge"
                      >
                        {{ nName }}
                      </span>
                    </template>
                    <span v-else class="neigh-mini-badge">{{ m.region }} - {{ m.place }}</span>
                  </div>
                </div>
                <div class="m-card-footer">
                  <button
                    type="button"
                    class="trace-btn is-full"
                    @click="openMissionTrace(m)"
                  >
                    <History class="w-3.5 h-3.5" />
                    <span>مشاهده چرخه کاری ({{ fa(Math.max(m.traceCount ?? 0, m.traces?.length ?? 0)) }} اقدام)</span>
                  </button>
                </div>
              </div>
            </div>
          </template>
        </div>
      </div>
    </q-dialog>

    <!-- دیالوگ خط زمانی چرخه کاری ماموریت -->
    <MissionDetailDialog
      v-model="showTraceDialog"
      :mission="selectedMissionForTrace"
    />
  </form>
</template>

<style scoped lang="scss">
.regional-form {
  display: flex;
  flex-direction: column;
  gap: 1.125rem;
  background-color: var(--card, #ffffff);
  color: var(--foreground, #0f172a);
  padding: 1.25rem;
  border-radius: 1rem;
  border: 1px solid var(--border, #e2e8f0);
  box-shadow: var(--shadow-card, 0 1px 3px rgba(0, 0, 0, 0.05));
  width: 100%;
}
.form-section { display: flex; flex-direction: column; }
.section-title-row { display: flex; align-items: center; justify-content: space-between; margin-block-end: 0.375rem; gap: 0.5rem; }
.title-with-count { display: flex; align-items: center; gap: 0.375rem; }
.count-tag { font-size: 0.6875rem; padding: 0.125rem 0.375rem; border-radius: 0.25rem; background-color: var(--secondary, #f1f5f9); color: var(--muted-foreground, #64748b); }
.select-all-btn { display: inline-flex; align-items: center; gap: 0.25rem; font-size: 0.75rem; color: var(--primary, #2563eb); background: transparent; border: none; cursor: pointer; padding: 0.25rem 0.375rem; border-radius: 0.25rem; &:hover { background-color: var(--secondary, #f1f5f9); } }
.field-label { font-size: 0.8125rem; font-weight: 600; color: var(--foreground, #334155); margin-block-end: 0.375rem; }
.sub-hint { font-size: 0.75rem; color: var(--muted-foreground, #94a3b8); }
.standard-select, .standard-input { width: 100%; height: 2.625rem; padding: 0.375rem 0.75rem; font-size: 0.875rem; color: var(--foreground, #0f172a); background-color: var(--card, #ffffff); border: 1px solid var(--border, #cbd5e1); border-radius: 0.5rem; outline: none; &:focus { border-color: var(--primary, #2563eb); } option { background-color: var(--card, #ffffff); color: var(--foreground, #0f172a); } }
.date-picker-wrap { position: relative; display: flex; align-items: center; }
.date-input { padding-inline-end: 2.75rem; }
.calendar-trigger-btn { position: absolute; inset-inline-end: 0.375rem; display: flex; align-items: center; justify-content: center; width: 2rem; height: 2rem; background-color: var(--secondary, #f1f5f9); border: 1px solid var(--border, #cbd5e1); border-radius: 0.375rem; color: var(--primary, #2563eb); cursor: pointer; &:hover { background-color: var(--primary, #2563eb); color: #ffffff; } }
.chips-container { display: flex; flex-wrap: wrap; gap: 0.375rem; }
.neighborhoods-scroll-box { display: flex; flex-wrap: wrap; gap: 0.375rem; max-height: 9.5rem; overflow-y: auto; padding: 0.5rem; background-color: var(--secondary, #f8fafc); border: 1px solid var(--border, #e2e8f0); border-radius: 0.5rem; }
.region-chip, .neighborhood-chip { display: inline-flex; align-items: center; gap: 0.25rem; padding: 0.3125rem 0.625rem; font-size: 0.75rem; border-radius: 0.375rem; border: 1px solid var(--border, #e2e8f0); background-color: var(--card, #ffffff); color: var(--muted-foreground, #475569); cursor: pointer; &:hover { background-color: var(--secondary, #f1f5f9); color: var(--foreground, #0f172a); } &.is-selected { background-color: rgba(37, 99, 235, 0.15); color: var(--primary, #2563eb); border-color: var(--primary, #2563eb); font-weight: 600; } }
.check-mark { color: var(--primary, #2563eb); }
.form-grid-2 { display: grid; grid-template-columns: 1fr 1fr; gap: 0.875rem; @media (max-width: 640px) { grid-template-columns: 1fr; } }

/* Inspector Multi-Select Styling */
.selected-inspectors-chips {
  display: flex;
  flex-wrap: wrap;
  gap: 0.375rem;
  margin-block-end: 0.5rem;
}
.inspector-selected-chip {
  display: inline-flex;
  align-items: center;
  gap: 0.375rem;
  padding: 0.25rem 0.625rem;
  background-color: rgba(37, 99, 235, 0.12);
  border: 1px solid rgba(37, 99, 235, 0.35);
  border-radius: 0.375rem;
  font-size: 0.75rem;
  color: var(--foreground, #0f172a);
}
.badge-role {
  font-size: 0.65rem;
  padding: 0.0625rem 0.3125rem;
  border-radius: 0.25rem;
  background-color: rgba(37, 99, 235, 0.18);
  color: var(--primary, #2563eb);
}
.chip-remove-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 1.125rem;
  height: 1.125rem;
  border: none;
  background: transparent;
  color: var(--muted-foreground, #64748b);
  cursor: pointer;
  border-radius: 50%;
  &:hover { background-color: rgba(239, 68, 68, 0.2); color: #ef4444; }
}

.inspectors-selector-container {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
  padding: 0.625rem;
  background-color: var(--secondary, #f8fafc);
  border: 1px solid var(--border, #e2e8f0);
  border-radius: 0.5rem;
}
.inspector-search-row {
  position: relative;
  display: flex;
  align-items: center;
}
.search-icon {
  position: absolute;
  inset-inline-start: 0.625rem;
  color: var(--muted-foreground, #94a3b8);
}
.inspector-search-input {
  width: 100%;
  height: 2.25rem;
  padding-inline-start: 2rem;
  padding-inline-end: 0.75rem;
  font-size: 0.8125rem;
  border: 1px solid var(--border, #cbd5e1);
  border-radius: 0.375rem;
  background-color: var(--card, #ffffff);
  color: var(--foreground, #0f172a);
  outline: none;
  &:focus { border-color: var(--primary, #2563eb); }
}
.inspectors-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(14rem, 1fr));
  gap: 0.375rem;
  max-height: 10rem;
  overflow-y: auto;
}
.inspector-card-btn {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  padding: 0.375rem 0.5rem;
  border-radius: 0.375rem;
  border: 1px solid var(--border, #e2e8f0);
  background-color: var(--card, #ffffff);
  cursor: pointer;
  text-align: start;
  transition: all 0.15s ease;
  &:hover { background-color: var(--secondary, #f1f5f9); }
  &.is-selected {
    background-color: rgba(37, 99, 235, 0.1);
    border-color: var(--primary, #2563eb);
  }
}
.inspector-card-info {
  display: flex;
  flex-direction: column;
  min-width: 0;
  flex: 1;
  .name-row { display: flex; align-items: center; justify-content: space-between; gap: 0.375rem; }
  .name { font-size: 0.75rem; font-weight: 600; color: var(--foreground, #1e293b); overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
  .mission-eye-btn {
    position: relative;
    display: inline-flex;
    align-items: center;
    justify-content: center;
    width: 1.45rem;
    height: 1.45rem;
    padding: 0;
    border-radius: 0.375rem;
    border: 1px solid rgba(217, 119, 6, 0.35);
    background-color: rgba(245, 158, 11, 0.14);
    color: #b45309;
    flex-shrink: 0;
    cursor: pointer;
    transition: all 0.15s ease;
    &:hover {
      background-color: rgba(245, 158, 11, 0.26);
      transform: translateY(-1px);
    }
  }
  .eye-count-badge {
    position: absolute;
    top: -0.32rem;
    inset-inline-start: -0.32rem;
    min-width: 0.92rem;
    height: 0.92rem;
    padding: 0 0.2rem;
    border-radius: 999px;
    background-color: #d97706;
    color: #ffffff;
    font-size: 0.56rem;
    font-weight: 700;
    line-height: 1;
    display: inline-flex;
    align-items: center;
    justify-content: center;
    box-shadow: 0 1px 2px rgba(0, 0, 0, 0.18);
  }
  .meta-row { display: flex; align-items: center; gap: 0.375rem; font-size: 0.6875rem; color: var(--muted-foreground, #64748b); }
  .org-label { max-width: 7rem; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
}
.neighborhoods-grouped-box {
  display: flex;
  flex-direction: column;
  gap: 0.625rem;
}
.region-neigh-group {
  display: flex;
  flex-direction: column;
  gap: 0.375rem;
}
.region-neigh-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.5rem;
}
.region-neigh-title {
  font-size: 0.75rem;
  font-weight: 700;
  color: var(--foreground, #1e293b);
}
.region-neigh-toggle {
  border: none;
  background: transparent;
  color: var(--primary, #2563eb);
  font-size: 0.7rem;
  font-weight: 600;
  cursor: pointer;
  &:hover { text-decoration: underline; }
}
.merge-notice-banner {
  display: flex;
  align-items: flex-start;
  gap: 0.625rem;
  padding: 0.75rem 0.875rem;
  border-radius: 0.5rem;
  border: 1px solid rgba(59, 130, 246, 0.35);
  background-color: rgba(59, 130, 246, 0.08);
  color: var(--foreground, #1e293b);
  font-size: 0.78rem;
}
.merge-notice-icon {
  color: var(--primary, #2563eb);
  margin-top: 0.125rem;
}
.merge-notice-title {
  font-weight: 700;
  margin-bottom: 0.2rem;
}
.merge-notice-desc {
  color: var(--muted-foreground, #475569);
  line-height: 1.5;
}
.merge-notice-list {
  margin: 0.35rem 0 0;
  padding-inline-start: 1.1rem;
  display: flex;
  flex-direction: column;
  gap: 0.15rem;
}
.loading-state, .empty-state {
  font-size: 0.75rem;
  color: var(--muted-foreground, #64748b);
  padding: 0.75rem;
  text-align: center;
}

.form-actions { display: flex; justify-content: flex-end; }
.submit-button { display: inline-flex; align-items: center; gap: 0.375rem; height: 2.625rem; padding-inline: 1.25rem; background-color: var(--primary, #2563eb); color: #ffffff; font-size: 0.8125rem; font-weight: 600; border: none; border-radius: 0.5rem; cursor: pointer; &:hover:not(:disabled) { opacity: 0.9; } &:disabled { opacity: 0.5; cursor: not-allowed; } }

.inspector-missions-modal {
  width: min(94vw, 56rem);
  max-width: 56rem;
  max-height: 85vh;
  display: flex;
  flex-direction: column;
  background-color: var(--card, #ffffff);
  color: var(--foreground, #0f172a);
  border-radius: 0.85rem;
  border: 1px solid var(--border, #e2e8f0);
  overflow: hidden;
}
.modal-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  padding: 0.9rem 1.1rem;
  border-bottom: 1px solid var(--border, #e2e8f0);
  background-color: var(--secondary, #f8fafc);
}
.modal-title {
  margin: 0;
  font-size: 0.95rem;
  font-weight: 700;
}
.modal-subtitle {
  font-size: 0.75rem;
  color: var(--muted-foreground, #64748b);
}
.modal-close-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 2rem;
  height: 2rem;
  border-radius: 0.5rem;
  border: 1px solid var(--border, #cbd5e1);
  background: var(--card, #ffffff);
  color: var(--foreground, #0f172a);
  cursor: pointer;
}
.modal-body {
  padding: 1rem;
  overflow-y: auto;
}
.modal-missions-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 0.8rem;
  th, td {
    padding: 0.65rem 0.7rem;
    text-align: start;
    border-bottom: 1px solid var(--border, #e2e8f0);
    vertical-align: middle;
  }
  th {
    background-color: var(--secondary, #f8fafc);
    font-weight: 700;
    color: var(--muted-foreground, #64748b);
    white-space: nowrap;
  }
  .col-title { max-width: 13rem; white-space: normal; overflow-wrap: anywhere; }
  .col-neighs { max-width: 18rem; }
  .col-nowrap { white-space: nowrap; }
}
.neigh-badges-wrap {
  display: flex;
  flex-wrap: wrap;
  gap: 0.28rem;
}
.neigh-mini-badge {
  display: inline-block;
  padding: 0.12rem 0.45rem;
  border-radius: 0.35rem;
  font-size: 0.7rem;
  background-color: var(--secondary, #f1f5f9);
  border: 1px solid var(--border, #cbd5e1);
  color: var(--foreground, #1e293b);
}
.status-badge {
  display: inline-block;
  padding: 0.18rem 0.55rem;
  border-radius: 999px;
  font-size: 0.7rem;
  font-weight: 700;
  background-color: rgba(37, 99, 235, 0.12);
  color: var(--primary, #2563eb);
  white-space: nowrap;
}
.trace-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 0.3rem;
  padding: 0.28rem 0.6rem;
  border-radius: 0.42rem;
  border: 1px solid rgba(37, 99, 235, 0.3);
  background-color: rgba(37, 99, 235, 0.08);
  color: var(--primary, #2563eb);
  font-size: 0.73rem;
  font-weight: 700;
  white-space: nowrap;
  cursor: pointer;
  &.is-full { width: 100%; padding: 0.45rem; }
  &:hover { background-color: rgba(37, 99, 235, 0.16); }
}
.desktop-only-view {
  display: block;
}
.mobile-only-view {
  display: none;
}
@media (max-width: 768px) {
  .desktop-only-view {
    display: none;
  }
  .mobile-only-view {
    display: flex;
    flex-direction: column;
    gap: 0.75rem;
  }
  .mobile-mission-card {
    display: flex;
    flex-direction: column;
    gap: 0.5rem;
    padding: 0.8rem;
    border-radius: 0.75rem;
    border: 1px solid var(--border, #e2e8f0);
    background-color: var(--background, #ffffff);
  }
  .m-card-header {
    display: flex;
    align-items: flex-start;
    justify-content: space-between;
    gap: 0.5rem;
    border-bottom: 1px dashed var(--border, #e2e8f0);
    padding-bottom: 0.45rem;
  }
  .m-card-title {
    font-size: 0.82rem;
    font-weight: 700;
    line-height: 1.45;
  }
  .m-card-row {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 0.5rem;
    font-size: 0.76rem;
    &.is-col {
      flex-direction: column;
      align-items: flex-start;
    }
  }
  .m-label {
    font-weight: 700;
    color: var(--muted-foreground, #64748b);
  }
}

body.body--dark {
  .regional-form { background-color: var(--card); border-color: var(--border); }
  .standard-input, .standard-select, .inspector-search-input { background-color: var(--secondary); border-color: var(--border); color: var(--foreground); }
  .neighborhoods-scroll-box, .inspectors-selector-container { background-color: var(--secondary); border-color: var(--border); }
  .region-chip, .neighborhood-chip, .inspector-card-btn { background-color: var(--secondary); border-color: var(--border); color: var(--muted-foreground); &.is-selected { background-color: rgba(59, 130, 246, 0.25); border-color: #3b82f6; color: #93c5fd; } }
  .inspector-card-info .name { color: var(--foreground); }
}
</style>
