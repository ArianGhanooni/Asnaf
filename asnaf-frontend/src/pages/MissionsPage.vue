<script setup lang="ts">
import { ref, computed, watch, onMounted, onBeforeUnmount, nextTick } from 'vue';
import { useRouter } from 'vue-router';
import { useSessionStore } from 'src/stores/session';
import { useUnitsStore } from 'src/stores/units';
import { fa } from 'src/utils/fa';
import { statusLabels, type Mission, type Unit } from 'src/types/asnaf';
import type { InspectorMonitoringDTO } from 'src/api/inspectorsApi';
import { isValidCoordinate } from 'src/utils/ahvazNeighborhoods';
import PageHeader from 'src/components/gov/PageHeader.vue';
import PanelCard from 'src/components/gov/PanelCard.vue';
import StatCard from 'src/components/gov/StatCard.vue';
import RiskPill from 'src/components/gov/RiskPill.vue';
import NeshanMonitoringMap from 'src/components/map/NeshanMonitoringMap.vue';
import MissionDetailDialog from 'src/components/missions/MissionDetailDialog.vue';
import MissionCardItem from 'src/components/missions/MissionCardItem.vue';
import MissionReportSheetDialog from 'src/components/missions/MissionReportSheetDialog.vue';
import ShopEditDialog from 'src/components/missions/ShopEditDialog.vue';
import ShopRiskDetailDialog from 'src/components/missions/ShopRiskDetailDialog.vue';
import AutoCompleteSelect from 'src/components/common/AutoCompleteSelect.vue';
import MarkMissionErrorDialog from 'src/components/missions/MarkMissionErrorDialog.vue';
import RegisterFieldInspectionDialog from 'src/components/inspections/RegisterFieldInspectionDialog.vue';
import NavigationChooserDialog from 'src/components/common/NavigationChooserDialog.vue';
import { getMissionLatLng } from 'src/utils/ahvazNeighborhoods';
import {
  CheckCircle2,
  Clock,
  Search,
  Target,
  FileX2,
  Edit3,
  Navigation,
  MapPin,
  RotateCcw,
  UserCheck,
  ClipboardCheck,
  Calendar,
  ShieldAlert,
  RefreshCw,
  Radio,
  History,
  CheckSquare,
  Square,
  Send,
  Building2,
} from 'lucide-vue-next';

import { useQuasar } from 'quasar';

const $q = useQuasar();
const sessionStore = useSessionStore();
const unitsStore = useUnitsStore();
const router = useRouter();

// Role checks
const userRole = computed(() => sessionStore.session?.role || 'general');
const userOrg = computed(() => sessionStore.session?.org || '');
const userName = computed(() => sessionStore.session?.name || '');
const canViewLiveInspectors = computed(() => ['admin', 'bossRoom'].includes(userRole.value));

const INSPECTORS_POLL_MS = 10_000;
const selectedInspectorId = ref<string | null>(null);
const lastInspectorsSyncAt = ref<string>('');
const refreshingInspectors = ref(false);
let inspectorsPollTimer: ReturnType<typeof setInterval> | null = null;
let isLiveRefreshInFlight = false;

const onlineInspectors = computed<InspectorMonitoringDTO[]>(() => {
  return unitsStore.inspectors.filter(
    (ins) =>
      ins.isOnline === true &&
      typeof ins.lastLatitude === 'number' &&
      typeof ins.lastLongitude === 'number' &&
      isValidCoordinate(ins.lastLatitude, ins.lastLongitude),
  );
});

async function refreshInspectorsLive(silent = true): Promise<void> {
  if (!canViewLiveInspectors.value) return;
  if (silent && isLiveRefreshInFlight) return;
  isLiveRefreshInFlight = true;
  if (!silent) {
    refreshingInspectors.value = true;
  }
  try {
    await Promise.allSettled([
      unitsStore.fetchInspectors(),
      unitsStore.fetchUnits(),
      unitsStore.fetchMissions(),
      loadPagedMissions(false),
    ]);
    lastInspectorsSyncAt.value = new Intl.DateTimeFormat('fa-IR', {
      hour: '2-digit',
      minute: '2-digit',
      second: '2-digit',
      hour12: false,
    }).format(new Date());
  } finally {
    isLiveRefreshInFlight = false;
    if (!silent) {
      refreshingInspectors.value = false;
    }
  }
}

function startInspectorsPolling(): void {
  if (inspectorsPollTimer !== null) return;
  void refreshInspectorsLive(true);
  inspectorsPollTimer = setInterval(() => {
    if (typeof document !== 'undefined' && document.visibilityState === 'hidden') return;
    void refreshInspectorsLive(true);
  }, INSPECTORS_POLL_MS);
}

function stopInspectorsPolling(): void {
  if (inspectorsPollTimer !== null) {
    clearInterval(inspectorsPollTimer);
    inspectorsPollTimer = null;
  }
}

function handleVisibilityChange(): void {
  if (typeof document !== 'undefined' && document.visibilityState === 'visible' && canViewLiveInspectors.value) {
    void refreshInspectorsLive(true);
  }
}

async function handleSelectOnlineInspectorChip(ins: InspectorMonitoringDTO): Promise<void> {
  if (selectedInspectorId.value === ins.inspectorId) {
    selectedInspectorId.value = null;
    await nextTick();
  }
  selectedInspectorId.value = ins.inspectorId;
  const mapElement = document.querySelector('.gis-map');
  if (mapElement) {
    mapElement.scrollIntoView({ behavior: 'smooth', block: 'center' });
  }
}

function handleMapInspectorSelect(ins: InspectorMonitoringDTO): void {
  selectedInspectorId.value = ins.inspectorId;
}

// Filters
const q = ref('');
const unionFilter = ref('all');
const inspectorFilter = ref('all');
const region = ref('all');
const status = ref<string>('all');

function getTodayPersianDate(): string {
  try {
    const formatter = new Intl.DateTimeFormat('fa-IR-u-nu-latn-ca-persian', {
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
    });
    const parts = formatter.formatToParts(new Date());
    const year = parts.find((p) => p.type === 'year')?.value;
    const month = parts.find((p) => p.type === 'month')?.value?.padStart(2, '0');
    const day = parts.find((p) => p.type === 'day')?.value?.padStart(2, '0');
    return `${year}/${month}/${day}`;
  } catch {
    return '1405/08/23';
  }
}

// Persian date range filter: default to null so all missions and newly registered shops are visible immediately
const dateRange = ref<{ from?: string; to?: string } | string | null>(null);
const showDatePicker = ref(false);

// Computed Persian date labels for display
const dateRangeLabel = computed(() => {
  if (!dateRange.value) return '';
  if (typeof dateRange.value === 'string') return dateRange.value;
  const r = dateRange.value as { from?: string; to?: string };
  if (r.from && r.to) return `${r.from} تا ${r.to}`;
  if (r.from) return r.from;
  return '';
});

// Extract fromDatePersian / toDatePersian for API calls
const fromDatePersian = computed<string | null>(() => {
  if (!dateRange.value) return null;
  if (typeof dateRange.value === 'string') return dateRange.value;
  const r = dateRange.value as { from?: string; to?: string };
  return r.from ?? null;
});

const toDatePersian = computed<string | null>(() => {
  if (!dateRange.value) return null;
  if (typeof dateRange.value === 'string') return dateRange.value;
  const r = dateRange.value as { from?: string; to?: string };
  return r.to ?? r.from ?? null;
});

function clearDateRange(): void {
  dateRange.value = null;
}

// Server-side Pagination & Search state
const missionViewTab = ref<'all_missions' | 'regional' | 'warning_72h' | 'seal_execution'>('all_missions');
const currentPage = ref(1);
const pageSize = ref(20);
const totalCount = computed(() => unitsStore.pagedMissionsMeta.totalCount);
const totalPages = computed(() => unitsStore.pagedMissionsMeta.totalPages);
const searchEngineUsed = computed(() => unitsStore.pagedMissionsMeta.searchEngineUsed);
let searchDebounceTimer: ReturnType<typeof setTimeout> | null = null;

// Server-side Pagination state for Registered Shop Units
const shopsPage = ref(1);
const shopsPageSize = ref(20);
const shopsTotalCount = computed(() => unitsStore.pagedShopsMeta.totalCount);
const shopsTotalPages = computed(() => unitsStore.pagedShopsMeta.totalPages);

async function loadPagedShops(resetPage = false): Promise<void> {
  if (resetPage && shopsPage.value !== 1) {
    shopsPage.value = 1;
    return;
  }
  await unitsStore.fetchPagedShops({
    page: shopsPage.value,
    pageSize: shopsPageSize.value,
    unionName: unionFilter.value !== 'all' ? unionFilter.value : undefined,
    regionName: region.value !== 'all' ? region.value : undefined,
    inspectorName: inspectorFilter.value !== 'all' ? inspectorFilter.value : undefined,
    search: q.value.trim() || undefined,
  });
}

async function loadPagedMissions(resetPage = false): Promise<void> {
  if (resetPage && currentPage.value !== 1) {
    currentPage.value = 1;
    return;
  }
  await unitsStore.fetchPagedMissions({
    page: currentPage.value,
    pageSize: pageSize.value,
    fromDatePersian: fromDatePersian.value ?? undefined,
    toDatePersian: toDatePersian.value ?? undefined,
    status: status.value !== 'all' ? status.value : undefined,
    unionName: unionFilter.value !== 'all' ? unionFilter.value : undefined,
    inspectorName: inspectorFilter.value !== 'all' ? inspectorFilter.value : undefined,
    regionName: region.value !== 'all' ? region.value : undefined,
    search: q.value.trim() || undefined,
    onlyMine: ['inspector', 'roomInspector'].includes(userRole.value) ? true : undefined,
    missionKind: missionViewTab.value,
  });
}

watch(missionViewTab, () => {
  void loadPagedMissions(true);
});

watch(
  [fromDatePersian, toDatePersian, unionFilter, inspectorFilter, region, status],
  () => {
    void loadPagedMissions(true);
    void loadPagedShops(true);
  },
  { immediate: true },
);

watch(q, () => {
  if (searchDebounceTimer !== null) {
    clearTimeout(searchDebounceTimer);
  }
  searchDebounceTimer = setTimeout(() => {
    void loadPagedMissions(true);
    void loadPagedShops(true);
  }, 350);
});

watch([shopsPage, shopsPageSize], ([newPage, newSize], [oldPage, oldSize]) => {
  if (newSize !== oldSize && newPage !== 1) {
    shopsPage.value = 1;
    return;
  }
  if (newPage !== oldPage || newSize !== oldSize) {
    void loadPagedShops(false);
  }
});

watch([currentPage, pageSize], ([newPage, newSize], [oldPage, oldSize]) => {
  if (newSize !== oldSize && newPage !== 1) {
    currentPage.value = 1;
    return;
  }
  if (newPage !== oldPage || newSize !== oldSize) {
    void loadPagedMissions(false);
  }
});

watch(
  canViewLiveInspectors,
  (allowed) => {
    if (allowed) {
      startInspectorsPolling();
    } else {
      stopInspectorsPolling();
    }
  },
  { immediate: true },
);

onMounted(() => {
  if (typeof document !== 'undefined') {
    document.addEventListener('visibilitychange', handleVisibilityChange);
  }
  if (!canViewLiveInspectors.value) {
    if (unitsStore.inspectors.length === 0) {
      void unitsStore.fetchInspectors();
    }
    void unitsStore.fetchUnits();
    void unitsStore.fetchMissions();
  }
});

onBeforeUnmount(() => {
  stopInspectorsPolling();
  if (searchDebounceTimer !== null) {
    clearTimeout(searchDebounceTimer);
    searchDebounceTimer = null;
  }
  if (typeof document !== 'undefined') {
    document.removeEventListener('visibilitychange', handleVisibilityChange);
  }
});

// Selection and Modals (Simultaneous multi-selection for missions and shop units)
const selectedMissionId = ref<number | null>(null);
const selectedMissionIds = ref<number[]>([]);
const selectedShopUnitIds = ref<number[]>([]);
const selectedMission = ref<Mission | null>(null);

function toggleMissionCheckbox(id: number): void {
  const idx = selectedMissionIds.value.indexOf(id);
  if (idx > -1) {
    selectedMissionIds.value.splice(idx, 1);
  } else {
    selectedMissionIds.value.push(id);
  }
  selectedMissionId.value = id;
}

const isAllMissionsChecked = computed(() => {
  if (filteredMissions.value.length === 0) return false;
  return filteredMissions.value.every((m) => selectedMissionIds.value.includes(m.id));
});

function toggleAllMissionsCheckbox(): void {
  if (isAllMissionsChecked.value) {
    selectedMissionIds.value = [];
  } else {
    selectedMissionIds.value = filteredMissions.value.map((m) => m.id);
  }
}

function toggleShopUnitCheckbox(id: number): void {
  const idx = selectedShopUnitIds.value.indexOf(id);
  if (idx > -1) {
    selectedShopUnitIds.value.splice(idx, 1);
  } else {
    selectedShopUnitIds.value.push(id);
  }
}

const filteredShopUnits = computed<Unit[]>(() => unitsStore.pagedShopUnits);

const isAllShopsChecked = computed(() => {
  if (filteredShopUnits.value.length === 0) return false;
  return filteredShopUnits.value.every((u) => selectedShopUnitIds.value.includes(u.id));
});

function toggleAllShopsCheckbox(): void {
  if (isAllShopsChecked.value) {
    selectedShopUnitIds.value = [];
  } else {
    selectedShopUnitIds.value = filteredShopUnits.value.map((u) => u.id);
  }
}

function getUnitInspector(u: Unit): string {
  const direct = u.inspector?.trim();
  if (direct && direct !== 'بازرس تعیین‌نشده' && direct !== 'بازرس میدانی') {
    return direct;
  }
  const match = unitsStore.missions.find(
    (m) =>
      (u.backendId && m.shopId && m.shopId === u.backendId) ||
      (u.missionId && (m.backendId === u.missionId || String(m.id) === u.missionId)),
  );
  const missionInspector = match?.inspector?.trim();
  if (missionInspector && missionInspector !== 'بازرس تعیین‌نشده') {
    return missionInspector;
  }
  return direct || '—';
}

function getShop72hSlaStatus(u: Unit): { label: string; isExpired: boolean } {
  if (['licensed', 'vacated', 'sealed', 'unsealed', 'dismissed', 'completed'].includes(u.status)) {
    return { label: statusLabels[u.status] || u.status, isExpired: false };
  }
  const created = u.createAt ? new Date(u.createAt) : null;
  if (!created || Number.isNaN(created.getTime())) {
    return { label: 'در مهلت ۷۲ ساعته (۳ روز کاری)', isExpired: false };
  }
  let workingDays = 0;
  const cursor = new Date(created.getFullYear(), created.getMonth(), created.getDate());
  const today = new Date();
  const todayDay = new Date(today.getFullYear(), today.getMonth(), today.getDate());
  while (cursor < todayDay) {
    cursor.setDate(cursor.getDate() + 1);
    if (cursor.getDay() !== 5) workingDays++;
  }
  const allowed = ['amaken_secondary', 'warning_2', 'seal_requested', 'seal_ordered', 'readySeal'].includes(u.status) ? 10 : 3;
  const remaining = allowed - workingDays;
  if (remaining > 0) {
    return { label: `${fa(remaining)} روز کاری باقی‌مانده (از ${fa(allowed)} روز)`, isExpired: false };
  }
  return { label: `پایان مهلت ${fa(allowed)} روز کاری — آماده اعزام بازرس`, isExpired: true };
}
const showDetailDialog = ref(false);
const showReportSheetDialog = ref(false);
const showRegisterFieldInspectionModal = ref(false);
const showMarkErrorDialog = ref(false);
const missionToMarkError = ref<Mission | null>(null);
const showNavigationModal = ref(false);
const activeMissionForNav = ref<Mission | null>(null);
const activeNavCoords = ref<[number, number]>([31.32, 48.68]);

function handleOpenNavigation(m: Mission): void {
  const [lat, lng] = getMissionLatLng(m);
  activeMissionForNav.value = m;
  activeNavCoords.value = [lat, lng];
  showNavigationModal.value = true;
}

const activeSectionTab = ref<'map' | 'missions' | 'shops'>('map');

function focusMissionOnMap(m: Mission): void {
  selectedMissionId.value = m.id;
  activeSectionTab.value = 'map';
  void nextTick(() => {
    const mapElement = document.querySelector('.gis-map');
    if (mapElement) {
      mapElement.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }
  });
}

const canMarkError = computed(() => {
  const r = (userRole.value || '').toLowerCase();
  return ['admin', 'bossroom', 'room', 'general', 'union'].includes(r);
});

const canDelete = computed(() => {
  const r = (userRole.value || '').toLowerCase();
  return r === 'admin';
});

// Admin-only Shop Edit + Risk Detail
const showEditShopDialog = ref(false);
const editingShop = ref<Unit | null>(null);
const showRiskDetailDialog = ref(false);
const riskDetailShop = ref<Unit | null>(null);

function openRiskDetail(u: Unit): void {
  riskDetailShop.value = u;
  showRiskDetailDialog.value = true;
}

function openSelectedShopRiskDetail(): void {
  if (selectedShopUnitIds.value.length !== 1) return;
  const target = filteredShopUnits.value.find((u) => u.id === selectedShopUnitIds.value[0]);
  if (target) openRiskDetail(target);
}

function openEditShopModal(u: Unit): void {
  if (!canDelete.value) return;
  editingShop.value = u;
  showEditShopDialog.value = true;
}

function editSelectedShop(): void {
  if (!canDelete.value || selectedShopUnitIds.value.length !== 1) return;
  const target = filteredShopUnits.value.find((u) => u.id === selectedShopUnitIds.value[0]);
  if (target) openEditShopModal(target);
}

function getOperatorBirthDate(m: Mission): string {
  if (m.operatorBirthDate) return fa(m.operatorBirthDate);
  if (m.shopId) {
    const u = unitsStore.units.find(
      (unit) => unit.backendId === m.shopId || String(unit.id) === String(m.shopId),
    );
    if (u?.birthDate) return fa(u.birthDate);
  }
  return '—';
}

// Base missions filtered by RBAC
const rbacMissions = computed<Mission[]>(() => {
  const all = unitsStore.missions;
  if (['admin', 'bossRoom', 'room', 'general'].includes(userRole.value)) {
    return all;
  }
  if (userRole.value === 'union') {
    const cleanOrg = userOrg.value.replace(/اهواز|استان خوزستان/g, '').trim();
    const list = all.filter((m) =>
      m.union.includes(cleanOrg) || cleanOrg.includes(m.union)
    );
    return list.length > 0 ? list : all;
  }
  if (userRole.value === 'inspector' || userRole.value === 'roomInspector') {
    return all;
  }
  return all;
});

// Dropdown options (from server-side metadata)
const uniqueRegions = computed(() => {
  const fromMeta = unitsStore.pagedMissionsMeta.availableRegions;
  return fromMeta.length > 0 ? fromMeta : [...new Set(rbacMissions.value.map((m) => m.region))];
});

const availableUnions = computed(() => {
  const fromMeta = unitsStore.pagedMissionsMeta.availableUnions;
  if (fromMeta.length > 0) return fromMeta;
  const set = new Set<string>();
  rbacMissions.value.forEach((m) => {
    if (m.union) set.add(m.union);
  });
  return Array.from(set);
});

const availableInspectors = computed(() => {
  const fromMeta = unitsStore.pagedMissionsMeta.availableInspectors;
  if (fromMeta.length > 0) return fromMeta;
  const set = new Set<string>();
  rbacMissions.value.forEach((m) => {
    if (m.inspector) set.add(m.inspector);
  });
  return Array.from(set);
});

// Server-paginated and server-filtered missions
function isShopInspection(m: Mission): boolean {
  return Boolean(
    m.shopId ||
    (m.targetUnit && m.targetUnit !== 'واحد صنفی' && !m.targetUnit.includes('گشت'))
  );
}

const allMatchingMissions = computed<Mission[]>(() => {
  const source = unitsStore.missions.length > 0 ? unitsStore.missions : rbacMissions.value;
  let list = source;

  if (userRole.value === 'inspector' || userRole.value === 'roomInspector') {
    const cur = userName.value.trim();
    if (cur) {
      list = list.filter(
        (m) => m.inspector === cur || cur.includes(m.inspector) || m.inspector.includes(cur),
      );
    }
  }

  const query = q.value.trim().toLowerCase();
  return list.filter((m) => {
    if (unionFilter.value !== 'all' && m.union !== unionFilter.value) return false;
    if (inspectorFilter.value !== 'all' && m.inspector !== inspectorFilter.value) return false;
    if (region.value !== 'all' && m.region !== region.value) return false;
    if (status.value !== 'all') {
      const stage = m.stage || m.latestStatus || '';
      if (stage !== status.value && m.status !== status.value) return false;
    }
    if (query) {
      const hay = `${m.id} ${m.backendId || ''} ${m.inspector} ${m.targetUnit || ''} ${m.place} ${m.region} ${m.union}`.toLowerCase();
      if (!hay.includes(query)) return false;
    }
    return true;
  });
});

const filteredMissions = computed(() => unitsStore.pagedMissions);

// KPI statistics (from server across all matching records)
const kpiStats = computed(() => unitsStore.pagedMissionsMeta.stats);

function getMissionKindMeta(m: Mission): { label: string; cls: string } {
  const st = (m.stage || m.latestStatus || m.status || '').toLowerCase();
  const title = m.title || m.targetUnit || '';
  if (['seal_ordered', 'seal_requested', 'readyseal'].includes(st) || title.includes('پلمپ')) {
    return { label: 'اقدام به پلمپ', cls: 'is-seal' };
  }
  if (['warning_72h', 'warning_1', 'warning'].includes(st) || title.includes('اخطار ۷۲') || title.includes('اخطار 72')) {
    return { label: 'تخصیص ۷۲ ساعته', cls: 'is-warning' };
  }
  return { label: 'سرکشی منطقه‌ای', cls: 'is-regional' };
}

function getMissionStageText(m: Mission): string {
  if (m.stage === 'warning_1') return 'اخطار اول (۷۲ ساعته)';
  if (m.stage === 'warning_2') return 'اخطار دوم';
  if (m.stage === 'seal_ordered') return 'دستور پلمپ';
  if (m.stage === 'sealed') return 'پلمپ شده';
  if (m.stage === 'dismissed') return 'رفع تخلف / مختومه';
  if (m.stage === 'unsealed') return 'فک پلمپ شده';
  if (m.status === 'done') return 'تکمیل‌شده';
  if (m.status === 'pending_approval') return 'در انتظار تأیید';
  return 'سرکشی میدانی';
}

function getMissionStagePillClass(m: Mission): string {
  if (m.stage === 'sealed' || m.stage === 'seal_ordered') return 'is-seal';
  if (m.stage === 'warning_1' || m.stage === 'warning_2') return 'is-warning';
  if (m.stage === 'dismissed' || m.stage === 'unsealed' || m.status === 'done') return 'is-done';
  if (m.status === 'pending_approval') return 'is-pending';
  return 'is-active';
}

function openDetailModal(m: Mission): void {
  selectedMission.value = m;
  showDetailDialog.value = true;
}

function openReportSheet(m: Mission): void {
  selectedMission.value = m;
  showReportSheetDialog.value = true;
}

function openMarkErrorModal(m: Mission): void {
  missionToMarkError.value = m;
  showMarkErrorDialog.value = true;
}

const selectedDesktopMission = computed<Mission | null>(() => {
  if (selectedMissionId.value === null) return null;
  return filteredMissions.value.find((m) => m.id === selectedMissionId.value) ?? null;
});

function handleRowClick(m: Mission): void {
  selectedMissionId.value = m.id;
}

function resetFilters(): void {
  q.value = '';
  unionFilter.value = 'all';
  inspectorFilter.value = 'all';
  region.value = 'all';
  status.value = 'all';
  dateRange.value = null;
}

function handleToggleStatus(id: number): void {
  const user = sessionStore.session?.name ?? 'مدیر بازرسی';
  unitsStore.toggleMissionStatus(id, user);
}

// Map data: strictly scoped by RBAC
const mapMissions = computed(() => rbacMissions.value);
const mapUnits = computed(() => {
  const all = unitsStore.units;
  if (['admin', 'bossRoom', 'room', 'general'].includes(userRole.value)) {
    return all;
  }
  if (userRole.value === 'union') {
    const unionId = sessionStore.session?.unionId;
    const cleanOrg = userOrg.value.replace(/اهواز|استان خوزستان/g, '').trim();
    return all.filter((u) => {
      if (unionId && u.unionId && String(u.unionId).toLowerCase() === String(unionId).toLowerCase()) {
        return true;
      }
      if (cleanOrg && u.union) {
        return u.union.includes(cleanOrg) || cleanOrg.includes(u.union);
      }
      return false;
    });
  }
  if (userRole.value === 'inspector' || userRole.value === 'roomInspector') {
    const missionList = rbacMissions.value;
    if (missionList.length === 0) return [];
    const shopIds = new Set(
      missionList.map((m) => m.shopId).filter((id): id is string => Boolean(id)).map((id) => String(id).toLowerCase()),
    );
    return all.filter((u) => {
      if (u.backendId && shopIds.has(String(u.backendId).toLowerCase())) return true;
      return false;
    });
  }
  return [];
});
</script>

<template>
  <div class="missions-page" data-testid="missions-page">
    <PageHeader
      title="مانیتورینگ ماموران و ماموریت‌ها"
    >
      <button
        type="button"
        class="action-btn-primary"
        @click="router.push('/missions/inspections/new')"
        data-testid="header-register-field-inspection-btn"
        title="ثبت سرکشی میدانی جدید (مرحله ۱)"
      >
        <ClipboardCheck class="icon-sm" />
        <span>ثبت سرکشی میدانی (مرحله ۱)</span>
      </button>
    </PageHeader>

    <!-- KPI Summary Cards -->
    <div class="kpi-grid">
      <StatCard
        label="کل ماموریت‌ها"
        :value="kpiStats.total"
        :icon="Target"
      />
      <StatCard
        label="اخطار ۷۲ ساعته"
        :value="kpiStats.warnings"
        :icon="Clock"
        tone="warning"
      />
      <StatCard
        label="اقدام / دستور پلمپ"
        :value="kpiStats.seal"
        :icon="ShieldAlert"
        tone="destructive"
      />
      <StatCard
        label="تکمیل و مختومه"
        :value="kpiStats.resolved"
        :icon="CheckCircle2"
        tone="success"
      />
    </div>

    <!-- Primary Section Tabs (reduces vertical scrolling) -->
    <div class="gis-section-tabs" role="tablist" aria-label="بخش‌های پایش GIS" data-testid="gis-section-tabs">
      <button
        type="button"
        role="tab"
        :aria-selected="activeSectionTab === 'map'"
        :class="['gis-section-tab-btn', { 'is-active': activeSectionTab === 'map' }]"
        data-testid="gis-tab-map"
        @click="activeSectionTab = 'map'"
      >
        <MapPin class="icon-sm" aria-hidden="true" />
        <span>نقشه پایش زنده (GIS)</span>
      </button>
      <button
        type="button"
        role="tab"
        :aria-selected="activeSectionTab === 'missions'"
        :class="['gis-section-tab-btn', { 'is-active': activeSectionTab === 'missions' }]"
        data-testid="gis-tab-missions"
        @click="activeSectionTab = 'missions'"
      >
        <Target class="icon-sm" aria-hidden="true" />
        <span>مأموریت‌ها و سرکشی‌ها ({{ fa(kpiStats.total) }})</span>
      </button>
      <button
        type="button"
        role="tab"
        :aria-selected="activeSectionTab === 'shops'"
        :class="['gis-section-tab-btn', { 'is-active': activeSectionTab === 'shops' }]"
        data-testid="gis-tab-shops"
        @click="activeSectionTab = 'shops'"
      >
        <Building2 class="icon-sm" aria-hidden="true" />
        <span>واحدهای صنفی ثبت‌شده ({{ fa(shopsTotalCount) }})</span>
      </button>
    </div>

    <!-- NeshanMonitoringMap: TOP of content, before filters and table -->
    <PanelCard v-if="activeSectionTab === 'map'" title="نقشه مانیتورینگ بازرسان، واحدهای صنفی و محله‌های اهواز">
      <div
        v-if="canViewLiveInspectors"
        class="online-inspectors-bar"
        data-testid="online-inspectors-bar"
      >
        <div class="online-bar-meta">
          <span class="live-status-pill">
            <span class="live-pulse-dot" />
            <Radio class="icon-xs" />
            <span>بازرسان آنلاین: {{ fa(onlineInspectors.length) }} نفر</span>
          </span>
          <span v-if="lastInspectorsSyncAt" class="sync-time-label">
            آخرین همگام‌سازی: {{ lastInspectorsSyncAt }}
          </span>
        </div>

        <div class="online-chips-scroll">
          <button
            v-for="ins in onlineInspectors"
            :key="ins.inspectorId"
            type="button"
            :class="[
              'online-inspector-chip',
              { 'is-selected': selectedInspectorId === ins.inspectorId },
            ]"
            :data-testid="`online-inspector-chip-${ins.inspectorId}`"
            @click="handleSelectOnlineInspectorChip(ins)"
          >
            <span class="chip-live-dot" />
            <span>{{ ins.fullName }}</span>
          </button>
          <span v-if="onlineInspectors.length === 0" class="no-online-inspectors-text">
            در حال حاضر بازرسی موقعیت GPS فعال ارسال نکرده است؛ واحدهای صنفی ثبت‌شده روی نقشه قابل مشاهده هستند.
          </span>
        </div>

        <button
          type="button"
          class="btn-refresh-live"
          :disabled="refreshingInspectors"
          data-testid="btn-refresh-inspectors"
          @click="refreshInspectorsLive(false)"
        >
          <RefreshCw :class="['icon-xs', { 'spin-icon': refreshingInspectors }]" />
          <span>بروزرسانی</span>
        </button>
      </div>

      <NeshanMonitoringMap
        :missions="mapMissions"
        :units="mapUnits"
        :inspectors="canViewLiveInspectors ? onlineInspectors : []"
        :selected-mission-id="selectedMissionId"
        :selected-inspector-id="selectedInspectorId"
        :from-date-persian="fromDatePersian"
        :to-date-persian="toDatePersian"
        height="520px"
        class="gis-map"
        @select-mission="openDetailModal"
        @select-inspector="handleMapInspectorSelect"
      />
    </PanelCard>

    <!-- Filter Bar with Persian Date Range -->
    <PanelCard v-if="activeSectionTab === 'missions' || activeSectionTab === 'shops'">
      <div class="filter-grid">
        <div class="search-input-wrap">
          <Search class="search-icon" />
          <input
            v-model="q"
            type="text"
            placeholder="جست‌وجو با کد ماموریت، نام بازرس، واحد صنفی یا محله..."
            class="filter-input"
            data-testid="missions-search-input"
          />
        </div>

        <AutoCompleteSelect
          v-if="['admin', 'bossRoom', 'room', 'general'].includes(userRole)"
          :model-value="unionFilter"
          :options="[{ label: 'همه اتحادیه‌ها', value: 'all' }, ...availableUnions.map((u) => ({ label: u, value: u }))]"
          test-id="missions-union-select"
          placeholder="همه اتحادیه‌ها"
          @update:model-value="(val) => { unionFilter = String(val || 'all'); }"
        />

        <AutoCompleteSelect
          v-if="userRole !== 'inspector'"
          :model-value="inspectorFilter"
          :options="[{ label: 'همه بازرسان', value: 'all' }, ...availableInspectors.map((ins) => ({ label: ins, value: ins }))]"
          test-id="missions-inspector-select"
          placeholder="همه بازرسان"
          @update:model-value="(val) => { inspectorFilter = String(val || 'all'); }"
        />

        <AutoCompleteSelect
          :model-value="region"
          :options="[{ label: 'همه مناطق اهواز', value: 'all' }, ...uniqueRegions.map((r) => ({ label: fa(r), value: r }))]"
          test-id="missions-region-select"
          placeholder="همه مناطق اهواز"
          @update:model-value="(val) => { region = String(val || 'all'); }"
        />

        <AutoCompleteSelect
          :model-value="status"
          :options="[
            { label: 'همه مراحل فرآیند', value: 'all' },
            { label: 'اخطار اول (۷۲ ساعته)', value: 'warning_1' },
            { label: 'اخطار دوم', value: 'warning_2' },
            { label: 'دستور پلمپ', value: 'seal_ordered' },
            { label: 'پلمپ اجرا شده', value: 'sealed' },
            { label: 'رفع تخلف / مختومه', value: 'dismissed' },
            { label: 'فک پلمپ قانونی', value: 'unsealed' },
          ]"
          test-id="missions-status-select"
          placeholder="همه مراحل فرآیند"
          @update:model-value="(val) => { status = String(val || 'all'); }"
        />

        <!-- Persian date range picker via q-popup-proxy -->
        <div class="date-filter-wrap">
          <button
            type="button"
            class="date-filter-btn"
            :class="{ 'has-date': dateRangeLabel }"
            data-testid="date-range-trigger-btn"
            title="فیلتر بازه تاریخ شمسی"
          >
            <Calendar class="icon-xs" />
            <span>{{ dateRangeLabel || 'بازه تاریخ' }}</span>
            <q-popup-proxy cover transition-show="scale" transition-hide="scale">
              <div class="date-picker-popup">
                <q-date
                  v-model="dateRange"
                  calendar="persian"
                  range
                  mask="YYYY/MM/DD"
                  today-btn
                />
                <div class="date-popup-actions row items-center justify-end q-pa-xs q-gutter-xs">
                  <q-btn v-close-popup flat dense label="پاک کردن" color="negative" @click.stop="clearDateRange" />
                  <q-btn v-close-popup flat dense label="تأیید" color="primary" />
                </div>
              </div>
            </q-popup-proxy>
          </button>
          <button
            v-if="dateRangeLabel"
            type="button"
            class="date-clear-btn"
            @click="clearDateRange"
            title="پاک کردن فیلتر تاریخ"
          >✕</button>
        </div>

        <button
          v-if="q || unionFilter !== 'all' || inspectorFilter !== 'all' || region !== 'all' || status !== 'all' || dateRangeLabel"
          type="button"
          class="btn-reset-filters"
          @click="resetFilters"
          data-testid="reset-missions-filters-btn"
          title="بازنشانی فیلترها"
        >
          <RotateCcw class="icon-xs" />
          <span>بازنشانی</span>
        </button>
      </div>
    </PanelCard>

    <!-- Missions Table/List -->
    <PanelCard v-if="activeSectionTab === 'missions'" :title="`فهرست مأموریت‌های سامانه (${fa(kpiStats.total)} مورد)`">
      <!-- Tabs to distinguish Shop Inspections from Regional Patrols -->
      <div class="mission-view-tabs" data-testid="mission-view-tabs">
        <button
          type="button"
          class="view-tab-btn"
          :class="{ 'is-active': missionViewTab === 'all_missions' }"
          @click="missionViewTab = 'all_missions'"
          data-testid="tab-all-missions"
        >
          <Target class="icon-xs" />
          <span>همه مأموریت‌ها ({{ fa(kpiStats.total) }})</span>
        </button>
        <button
          type="button"
          class="view-tab-btn"
          :class="{ 'is-active': missionViewTab === 'regional' }"
          @click="missionViewTab = 'regional'"
          data-testid="tab-regional-missions"
        >
          <MapPin class="icon-xs" />
          <span>سرکشی منطقه‌ای ({{ fa(kpiStats.regionalCount ?? 0) }})</span>
        </button>
        <button
          type="button"
          class="view-tab-btn"
          :class="{ 'is-active': missionViewTab === 'warning_72h' }"
          @click="missionViewTab = 'warning_72h'"
          data-testid="tab-warning72-missions"
        >
          <Clock class="icon-xs" />
          <span>تخصیص ۷۲ ساعته ({{ fa(kpiStats.warning72hCount ?? 0) }})</span>
        </button>
        <button
          type="button"
          class="view-tab-btn"
          :class="{ 'is-active': missionViewTab === 'seal_execution' }"
          @click="missionViewTab = 'seal_execution'"
          data-testid="tab-seal-missions"
        >
          <ShieldAlert class="icon-xs" />
          <span>اقدام به پلمپ ({{ fa(kpiStats.sealExecutionCount ?? 0) }})</span>
        </button>
      </div>
      <!-- Mobile View (Cards) -->
      <div class="mobile-missions-list" data-testid="mobile-missions-cards">
        <MissionCardItem
          v-for="m in filteredMissions"
          :key="m.id"
          :mission="m"
          :can-mark-error="canMarkError"
          :can-delete="false"
          @toggle-status="handleToggleStatus"
          @open-detail="openDetailModal(m)"
          @open-sheet="openReportSheet(m)"
          @view-on-map="focusMissionOnMap(m)"
          @navigate="handleOpenNavigation(m)"
          @mark-error="openMarkErrorModal(m)"
        />

        <div v-if="filteredMissions.length === 0" class="empty-list-notice">
          هیچ ماموریتی یافت نشد.
        </div>
      </div>

      <!-- Desktop Actions Toolbar -->
      <div class="desktop-actions-toolbar" data-testid="desktop-actions-toolbar">
        <div class="toolbar-selection-info">
          <span v-if="selectedMissionIds.length > 0 || selectedShopUnitIds.length > 0" class="toolbar-selected-badge">
            انتخاب همزمان: {{ fa(selectedMissionIds.length) }} مأموریت و {{ fa(selectedShopUnitIds.length) }} واحد صنفی
          </span>
          <template v-else-if="selectedDesktopMission">
            <span class="toolbar-selected-badge">
              ردیف انتخاب‌شده: #{{ fa(selectedDesktopMission.id) }} — {{ selectedDesktopMission.targetUnit || selectedDesktopMission.place }}
            </span>
          </template>
          <span v-else class="toolbar-hint">
            امکان انتخاب همزمان مأموریت‌ها و واحدهای صنفی با تیک ستون اول فراهم است (کلیک روی ردیف برای فعال‌سازی عملیات).
          </span>
        </div>

        <div class="toolbar-buttons-group">
          <button
            type="button"
            class="toolbar-action-btn timeline"
            :disabled="!selectedDesktopMission"
            data-testid="toolbar-timeline-btn"
            @click="selectedDesktopMission && openDetailModal(selectedDesktopMission)"
          >
            <History class="icon-xs" />
            <span>تایم‌لاین و جزئیات</span>
          </button>

          <button
            type="button"
            class="toolbar-action-btn map-focus"
            :disabled="!selectedDesktopMission"
            data-testid="toolbar-map-btn"
            @click="selectedDesktopMission && focusMissionOnMap(selectedDesktopMission)"
          >
            <Navigation class="icon-xs" />
            <span>نمایش روی نقشه GIS</span>
          </button>

          <button
            type="button"
            class="toolbar-action-btn nav"
            :disabled="!selectedDesktopMission"
            data-testid="toolbar-nav-btn"
            @click="selectedDesktopMission && handleOpenNavigation(selectedDesktopMission)"
          >
            <MapPin class="icon-xs" />
            <span>مسیریابی</span>
          </button>

          <button
            v-if="canMarkError"
            type="button"
            class="toolbar-action-btn mark-error"
            :disabled="!selectedDesktopMission"
            data-testid="toolbar-mark-error-btn"
            @click="selectedDesktopMission && openMarkErrorModal(selectedDesktopMission)"
          >
            <FileX2 class="icon-xs" />
            <span>ابطال / خطای انسانی</span>
          </button>
        </div>
      </div>

      <!-- Desktop Table -->
      <div class="desktop-missions-table table-scroll-container">
        <table class="data-table">
          <thead>
            <tr>
              <th class="col-cb">
                <button type="button" class="cb-icon-btn" @click="toggleAllMissionsCheckbox" title="انتخاب همه مأموریت‌ها">
                  <CheckSquare v-if="isAllMissionsChecked" class="w-4 h-4 text-primary" />
                  <Square v-else class="w-4 h-4 text-muted" />
                </button>
              </th>
              <th class="col-id">شناسه</th>
              <th class="col-stage">نوع مأموریت</th>
              <th class="col-unit">عنوان مأموریت</th>
              <th class="col-address">محدوده / واحد هدف</th>
              <th class="col-stage">وضعیت مأموریت</th>
              <th class="col-inspector">بازرس مسئول</th>
              <th class="col-date">تاریخ و بازه</th>
              <th class="col-time">ساعت</th>
            </tr>
          </thead>
          <tbody>
            <template v-for="m in filteredMissions" :key="m.id">
              <tr
                :class="['clickable-row', { 'row-is-selected': selectedMissionId === m.id || selectedMissionIds.includes(m.id) }]"
                @click="handleRowClick(m)"
                @dblclick="openDetailModal(m)"
                :data-testid="`mission-row-${m.id}`"
              >
                <td class="col-cb" @click.stop="toggleMissionCheckbox(m.id)">
                  <button type="button" class="cb-icon-btn">
                    <CheckSquare v-if="selectedMissionIds.includes(m.id)" class="w-4 h-4 text-primary" />
                    <Square v-else class="w-4 h-4 text-muted" />
                  </button>
                </td>
                <!-- شناسه -->
                <td class="col-id">
                  <span class="mission-id-badge">{{ fa(m.id) }}</span>
                </td>

                <!-- نوع مأموریت -->
                <td class="col-stage">
                  <span :class="['table-status-pill', getMissionKindMeta(m).cls]">
                    {{ getMissionKindMeta(m).label }}
                  </span>
                </td>

                <!-- عنوان مأموریت -->
                <td class="col-unit">
                  <div class="unit-cell">
                    <span class="unit-name">{{ m.title || m.targetUnit || 'مأموریت بازرسی' }}</span>
                    <span v-if="m.union" class="union-sub">{{ m.union }}</span>
                  </div>
                </td>

                <!-- محدوده / واحد هدف -->
                <td class="col-address">
                  <div class="address-cell" :title="m.place">
                    <span class="address-text">{{ m.targetUnit || m.place || '—' }}</span>
                    <span class="region-sub">{{ fa(m.region) }}</span>
                  </div>
                </td>

                <!-- وضعیت مأموریت -->
                <td class="col-stage">
                  <span
                    :class="[
                      'table-status-pill',
                      getMissionStagePillClass(m),
                    ]"
                  >
                    {{ getMissionStageText(m) }}
                  </span>
                </td>

                <!-- بازرس مسئول -->
                <td class="col-inspector">
                  <div class="inspector-cell">
                    <UserCheck class="icon-xxs text-primary flex-shrink-0" />
                    <span class="inspector-name">{{ m.inspector || '—' }}</span>
                  </div>
                </td>

                <!-- تاریخ و بازه -->
                <td class="col-date">
                  <span class="date-cell-text">
                    {{ m.date && m.endDate && m.endDate !== m.date ? `${fa(m.date)} تا ${fa(m.endDate)}` : (m.date ? fa(m.date) : '—') }}
                  </span>
                </td>

                <!-- ساعت -->
                <td class="col-time">
                  <span class="time-cell-text" dir="ltr">{{ m.time ? fa(m.time) : '—' }}</span>
                </td>
              </tr>
            </template>

            <tr v-if="filteredMissions.length === 0">
              <td colspan="9" class="empty-list-notice">
                هیچ ماموریتی یافت نشد.
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <!-- Server-side Pagination Bar -->
      <div class="missions-pagination-bar" data-testid="missions-pagination-bar">
        <div class="pagination-meta">
          <span class="pagination-summary">
            صفحه {{ fa(currentPage) }} از {{ fa(totalPages) }} — مجموع {{ fa(totalCount) }} رکورد
          </span>
          <span v-if="q.trim() && searchEngineUsed" class="elastic-badge">
            جستجوی Elasticsearch
          </span>
        </div>

        <div class="pagination-controls">
          <label class="page-size-label">
            <span>تعداد در صفحه:</span>
            <select v-model.number="pageSize" class="page-size-select" data-testid="missions-page-size-select">
              <option :value="10">{{ fa(10) }}</option>
              <option :value="20">{{ fa(20) }}</option>
              <option :value="50">{{ fa(50) }}</option>
              <option :value="100">{{ fa(100) }}</option>
            </select>
          </label>

          <q-pagination
            v-model="currentPage"
            :max="totalPages"
            :max-pages="6"
            direction-links
            boundary-links
            color="primary"
            active-design="unelevated"
            active-color="primary"
            active-text-color="white"
            size="sm"
            data-testid="missions-pagination"
          />
        </div>
      </div>
    </PanelCard>

    <!-- جدول واحدهای صنفی ثبت‌شده (tblShop) با امکان انتخاب همزمان و رصد مهلت ۷۲ ساعته / تخصیص -->
    <PanelCard v-if="activeSectionTab === 'shops'" :title="`فهرست واحدهای صنفی ثبت‌شده (${fa(shopsTotalCount)} واحد صنفی)`">
      <div class="shops-monitoring-bar" data-testid="shops-management-toolbar">
        <span class="shops-sel-summary">
          {{ fa(selectedShopUnitIds.length) }} واحد صنفی و {{ fa(selectedMissionIds.length) }} مأموریت به‌صورت همزمان انتخاب شده است
        </span>
        <div class="row items-center q-gutter-xs shops-toolbar-actions" style="flex-wrap: wrap;">
          <button
            type="button"
            class="btn-reset-filters"
            title="بروزرسانی فهرست واحدهای صنفی"
            @click="loadPagedShops(false)"
          >
            <RefreshCw class="icon-xs" />
            <span>بروزرسانی</span>
          </button>
          <button
            type="button"
            class="btn-reset-filters"
            :disabled="selectedShopUnitIds.length !== 1"
            data-testid="toolbar-risk-detail-btn"
            title="برای مشاهده نحوه محاسبه و علت سطح ریسک، یک واحد صنفی انتخاب کنید"
            @click="openSelectedShopRiskDetail"
          >
            <ShieldAlert class="icon-xs" />
            <span>جزئیات و علت سطح ریسک</span>
          </button>
          <button
            v-if="canDelete"
            type="button"
            class="btn-reset-filters"
            :disabled="selectedShopUnitIds.length !== 1"
            data-testid="toolbar-edit-shop-btn"
            title="برای ویرایش، یک واحد صنفی انتخاب کنید"
            @click="editSelectedShop"
          >
            <Edit3 class="icon-xs" />
            <span>ویرایش واحد</span>
          </button>
          <button
            v-if="selectedShopUnitIds.length > 0"
            type="button"
            class="btn-reset-filters"
            @click="selectedShopUnitIds = []"
          >
            <span>لغو انتخاب</span>
          </button>
          <button
            v-if="['admin', 'bossRoom'].includes(userRole)"
            type="button"
            class="action-btn-primary"
            data-testid="btn-goto-followup-assignment"
            @click="router.push('/missions/assignments/followup')"
          >
            <Send class="icon-xs" />
            <span>تخصیص و اعزام بازرس (اخطار ۷۲ ساعته / پلمپ)</span>
          </button>
        </div>
      </div>

      <!-- Mobile Cards View for Registered Shop Units -->
      <div class="mobile-cards-list shops-mobile-cards" data-testid="monitoring-shops-mobile-list">
        <div
          v-for="u in filteredShopUnits"
          :key="`mob-shop-${u.backendId || u.id}`"
          :class="['shop-mobile-card', { 'is-selected': selectedShopUnitIds.includes(u.id) }]"
          :data-testid="`monitoring-shop-mobile-card-${u.id}`"
          @click="toggleShopUnitCheckbox(u.id)"
        >
          <div class="shop-mobile-card-top">
            <div class="shop-mobile-title-row">
              <button type="button" class="cb-icon-btn" @click.stop="toggleShopUnitCheckbox(u.id)">
                <CheckSquare v-if="selectedShopUnitIds.includes(u.id)" class="w-4 h-4 text-primary" />
                <Square v-else class="w-4 h-4 text-muted" />
              </button>
              <div class="shop-mobile-name-group">
                <span class="shop-mobile-name">{{ u.name }}</span>
                <span class="shop-mobile-union">{{ u.union }}</span>
              </div>
            </div>
            <button
              type="button"
              class="risk-pill-trigger"
              title="مشاهده نحوه محاسبه و علت سطح ریسک"
              @click.stop="openRiskDetail(u)"
            >
              <RiskPill
                :level="u.riskLevel || 'low'"
                :score="u.riskScore"
                :label="u.riskLevelTitlePersian"
              />
            </button>
          </div>

          <div class="shop-mobile-meta-grid">
            <div class="shop-mobile-meta-item">
              <span class="meta-lbl">نام بازرس:</span>
              <span class="meta-val">{{ getUnitInspector(u) }}</span>
            </div>
            <div class="shop-mobile-meta-item">
              <span class="meta-lbl">متصدی:</span>
              <span class="meta-val">{{ u.operator || '—' }}</span>
              <span v-if="u.nationalId" class="meta-sub">({{ fa(u.nationalId) }})</span>
            </div>
            <div class="shop-mobile-meta-item">
              <span class="meta-lbl">شماره تماس:</span>
              <span class="meta-val" dir="ltr">{{ u.mobile ? fa(u.mobile) : '—' }}</span>
            </div>
            <div class="shop-mobile-meta-item full-row">
              <span class="meta-lbl">نشانی:</span>
              <span class="meta-val">{{ u.address }} — {{ fa(u.region) }}</span>
            </div>
            <div class="shop-mobile-meta-item full-row">
              <span class="meta-lbl">علت بازرسی:</span>
              <span class="meta-val">{{ u.violation || 'ماده ۲۷ قانون نظام صنفی' }}</span>
            </div>
          </div>

          <div class="shop-mobile-card-footer">
            <div class="shop-mobile-status-box">
              <span class="table-status-pill" :class="getShop72hSlaStatus(u).isExpired ? 'is-seal' : 'is-warning'">
                {{ statusLabels[u.status] || u.status }}
              </span>
              <span class="shop-mobile-sla-text" :class="{ 'text-danger-bold': getShop72hSlaStatus(u).isExpired }">
                {{ getShop72hSlaStatus(u).label }}
              </span>
            </div>
            <span class="shop-mobile-date">ثبت: {{ fa(u.date || '—') }}</span>
            <div class="shop-mobile-card-actions" @click.stop>
              <button
                type="button"
                class="tbl-action-btn"
                title="جزئیات و علت سطح ریسک"
                @click="openRiskDetail(u)"
              >
                <ShieldAlert class="icon-xs" />
              </button>
              <template v-if="canDelete">
                <button
                  type="button"
                  class="tbl-action-btn"
                  title="ویرایش واحد صنفی"
                  @click="openEditShopModal(u)"
                >
                  <Edit3 class="icon-xs" />
                </button>
              </template>
            </div>
          </div>
        </div>

        <div v-if="filteredShopUnits.length === 0" class="empty-list-notice">
          هیچ واحد صنفی ثبت‌شده‌ای مطابق با فیلترها یافت نشد.
        </div>
      </div>

      <div class="desktop-missions-table table-scroll-container">
        <table class="data-table" data-testid="monitoring-shops-table">
          <thead>
            <tr>
              <th class="col-cb">
                <button type="button" class="cb-icon-btn" @click="toggleAllShopsCheckbox" title="انتخاب همه واحدهای صنفی">
                  <CheckSquare v-if="isAllShopsChecked" class="w-4 h-4 text-primary" />
                  <Square v-else class="w-4 h-4 text-muted" />
                </button>
              </th>
              <th>نام واحد صنفی و اتحادیه</th>
              <th>نام بازرس</th>
              <th>سطح ریسک</th>
              <th>متصدی و کد ملی</th>
              <th>شماره تماس</th>
              <th>نشانی و منطقه</th>
              <th>علت بازرسی</th>
              <th>وضعیت و مهلت ۷۲ ساعته / تخصیص</th>
              <th>تاریخ ثبت سرکشی</th>
            </tr>
          </thead>
          <tbody>
            <tr
              v-for="u in filteredShopUnits"
              :key="u.backendId || u.id"
              :class="['clickable-row', { 'row-is-selected': selectedShopUnitIds.includes(u.id) }]"
              :data-testid="`monitoring-shop-row-${u.id}`"
              @click="toggleShopUnitCheckbox(u.id)"
            >
              <td class="col-cb" @click.stop="toggleShopUnitCheckbox(u.id)">
                <button type="button" class="cb-icon-btn">
                  <CheckSquare v-if="selectedShopUnitIds.includes(u.id)" class="w-4 h-4 text-primary" />
                  <Square v-else class="w-4 h-4 text-muted" />
                </button>
              </td>
              <td class="col-unit">
                <div class="unit-cell">
                  <span class="unit-name">{{ u.name }}</span>
                  <span class="union-sub">{{ u.union }}</span>
                </div>
              </td>
              <td class="col-inspector">
                <span class="inspector-name-text">{{ getUnitInspector(u) }}</span>
              </td>
              <td>
                <button
                  type="button"
                  class="risk-pill-trigger"
                  title="مشاهده نحوه محاسبه و علت سطح ریسک"
                  @click.stop="openRiskDetail(u)"
                >
                  <RiskPill
                    :level="u.riskLevel || 'low'"
                    :score="u.riskScore"
                    :label="u.riskLevelTitlePersian"
                  />
                </button>
              </td>
              <td class="col-operator">
                <div class="operator-cell">
                  <span class="operator-name">{{ u.operator }}</span>
                  <span v-if="u.nationalId" class="national-code-sub">{{ fa(u.nationalId) }}</span>
                </div>
              </td>
              <td class="col-phone">
                <span class="phone-text" dir="ltr">{{ u.mobile ? fa(u.mobile) : '—' }}</span>
              </td>
              <td class="col-address">
                <div class="address-cell" :title="u.address">
                  <span class="address-text">{{ u.address }}</span>
                  <span class="region-sub">{{ fa(u.region) }}</span>
                </div>
              </td>
              <td>{{ u.violation || 'ماده ۲۷ قانون نظام صنفی' }}</td>
              <td>
                <div class="unit-cell">
                  <span class="table-status-pill" :class="getShop72hSlaStatus(u).isExpired ? 'is-seal' : 'is-warning'">
                    {{ statusLabels[u.status] || u.status }}
                  </span>
                  <span class="union-sub" :class="{ 'text-danger-bold': getShop72hSlaStatus(u).isExpired }">
                    {{ getShop72hSlaStatus(u).label }}
                  </span>
                </div>
              </td>
              <td class="col-date">
                <span class="date-cell-text">{{ fa(u.date || '—') }}</span>
              </td>
            </tr>
            <tr v-if="filteredShopUnits.length === 0">
              <td colspan="10" class="empty-list-notice">
                هیچ واحد صنفی ثبت‌شده‌ای مطابق با فیلترها یافت نشد.
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <!-- Server-side Pagination Bar for Shops -->
      <div class="missions-pagination-bar" data-testid="shops-pagination-bar">
        <div class="pagination-meta">
          <span class="pagination-summary">
            صفحه {{ fa(shopsPage) }} از {{ fa(shopsTotalPages) }} — مجموع {{ fa(shopsTotalCount) }} واحد صنفی
          </span>
        </div>

        <div class="pagination-controls">
          <label class="page-size-label">
            <span>تعداد در صفحه:</span>
            <select v-model.number="shopsPageSize" class="page-size-select" data-testid="shops-page-size-select">
              <option :value="10">{{ fa(10) }}</option>
              <option :value="20">{{ fa(20) }}</option>
              <option :value="50">{{ fa(50) }}</option>
              <option :value="100">{{ fa(100) }}</option>
            </select>
          </label>

          <q-pagination
            v-model="shopsPage"
            :max="shopsTotalPages"
            :max-pages="6"
            direction-links
            boundary-links
            color="primary"
            active-design="unelevated"
            active-color="primary"
            active-text-color="white"
            size="sm"
            data-testid="shops-pagination"
          />
        </div>
      </div>
    </PanelCard>

    <!-- Modals -->
    <MissionDetailDialog
      v-model="showDetailDialog"
      :mission="selectedMission"
    />

    <ShopEditDialog
      v-model="showEditShopDialog"
      :unit="editingShop"
      @saved="loadPagedMissions(false); loadPagedShops(false);"
    />

    <ShopRiskDetailDialog
      v-model="showRiskDetailDialog"
      :unit="riskDetailShop"
    />

    <MissionReportSheetDialog
      v-model="showReportSheetDialog"
      :mission="selectedMission"
    />

    <RegisterFieldInspectionDialog
      v-model="showRegisterFieldInspectionModal"
    />

    <MarkMissionErrorDialog
      v-model="showMarkErrorDialog"
      :mission="missionToMarkError"
    />

    <NavigationChooserDialog
      v-model="showNavigationModal"
      :unit-name="activeMissionForNav?.targetUnit || activeMissionForNav?.place || 'واحد صنفی'"
      :address="activeMissionForNav?.businessUnitAddress || activeMissionForNav?.place || activeMissionForNav?.region"
      :latitude="activeNavCoords[0]"
      :longitude="activeNavCoords[1]"
    />
  </div>
</template>

<style scoped lang="scss">
.missions-page {
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
  max-width: 80rem;
  margin-inline: auto;
  width: 100%;
}

.action-btn-primary {
  display: inline-flex;
  align-items: center;
  gap: 0.45rem;
  padding-block: 0.55rem;
  padding-inline: 1.1rem;
  border-radius: var(--radius-md);
  border: none;
  background-color: var(--primary);
  color: var(--primary-foreground);
  font-size: 0.8125rem;
  font-weight: 600;
  cursor: pointer;
  transition: opacity 0.15s ease;

  &:hover {
    opacity: 0.9;
  }
}

.kpi-grid {
  display: grid;
  grid-template-columns: repeat(1, minmax(0, 1fr));
  gap: 1rem;

  @media (min-width: 640px) {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  @media (min-width: 1024px) {
    grid-template-columns: repeat(4, minmax(0, 1fr));
  }
}

.filter-grid {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.875rem;
}

.search-input-wrap {
  position: relative;
  flex: 1;
  min-width: 260px;
}

.search-icon {
  position: absolute;
  inset-inline-start: 0.75rem;
  top: 50%;
  transform: translateY(-50%);
  width: 1.125rem;
  height: 1.125rem;
  color: var(--muted-foreground);
}

.filter-input {
  width: 100%;
  padding-block: 0.625rem;
  padding-inline-start: 2.375rem;
  padding-inline-end: 0.75rem;
  border-radius: var(--radius-md);
  border: 1px solid var(--border);
  background-color: var(--card);
  color: var(--foreground);
  font-size: 0.875rem;
  transition: border-color 0.15s ease;

  &:focus {
    outline: none;
    border-color: var(--primary);
  }
}

.filter-select {
  padding-block: 0.625rem;
  padding-inline: 0.875rem;
  border-radius: var(--radius-md);
  border: 1px solid var(--border);
  background-color: var(--card);
  color: var(--foreground);
  font-size: 0.875rem;
  min-width: 160px;

  &:focus {
    outline: none;
    border-color: var(--primary);
  }
}

.date-filter-wrap {
  display: inline-flex;
  align-items: center;
  gap: 0.25rem;
}

.date-filter-btn {
  display: inline-flex;
  align-items: center;
  gap: 0.375rem;
  padding-block: 0.625rem;
  padding-inline: 0.875rem;
  border-radius: var(--radius-md);
  border: 1px solid var(--border);
  background-color: var(--card);
  color: var(--muted-foreground);
  font-size: 0.875rem;
  cursor: pointer;
  transition: all 0.15s ease;

  &.has-date {
    color: var(--primary);
    border-color: var(--primary);
    background-color: oklch(from var(--primary) l c h / 8%);
  }

  &:hover {
    border-color: var(--primary);
  }
}

.date-clear-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 1.5rem;
  height: 1.5rem;
  border-radius: 9999px;
  border: none;
  background: transparent;
  color: var(--muted-foreground);
  cursor: pointer;
  font-size: 0.75rem;

  &:hover {
    color: var(--foreground);
    background-color: oklch(from var(--foreground) l c h / 8%);
  }
}

.date-picker-popup {
  background-color: var(--card);
  border-radius: var(--radius-md);
  overflow: hidden;
}

.date-popup-actions {
  border-top: 1px solid var(--border);
  padding: 0.5rem;
  display: flex;
  justify-content: flex-end;
  gap: 0.5rem;
}

.btn-reset-filters {
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  padding-block: 0.55rem;
  padding-inline: 0.875rem;
  border-radius: var(--radius-md);
  border: 1px solid var(--border);
  background-color: var(--secondary);
  color: var(--muted-foreground);
  font-size: 0.8125rem;
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover {
    color: var(--foreground);
    background-color: oklch(from var(--foreground) l c h / 8%);
  }
}

// Table & Mobile responsiveness
.mobile-missions-list {
  display: flex !important;
  flex-direction: column;
  gap: 0.875rem;

  @media (min-width: 900px) {
    display: none !important;
  }
}

.mission-view-tabs {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  margin-bottom: 1rem;
  border-bottom: 1px solid var(--border);
  padding-bottom: 0.75rem;
}

.view-tab-btn {
  display: inline-flex;
  align-items: center;
  gap: 0.5rem;
  padding: 0.5rem 1rem;
  border-radius: 0.5rem;
  font-size: 0.85rem;
  font-weight: 600;
  border: 1px solid var(--border);
  background: var(--card);
  color: var(--muted-foreground);
  cursor: pointer;
  transition: all 0.2s ease;

  &:hover {
    color: var(--foreground);
    border-color: var(--primary);
  }

  &.is-active {
    background: var(--primary);
    color: #ffffff;
    border-color: var(--primary);
    box-shadow: 0 2px 8px rgba(37, 99, 235, 0.25);
  }
}

.desktop-missions-table {
  display: none !important;

  @media (min-width: 900px) {
    display: block !important;
  }
}

.desktop-actions-toolbar {
  display: none;

  @media (min-width: 900px) {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    justify-content: flex-start;
    gap: 0.75rem;
    padding: 0.7rem 0.9rem;
    margin-bottom: 0.85rem;
    border-radius: var(--radius-md);
    border: 1px solid var(--border);
    background: var(--muted);
  }
}

.toolbar-selection-info {
  display: flex;
  align-items: center;
  min-width: 0;
}

.toolbar-selected-badge {
  font-size: 0.8rem;
  font-weight: 700;
  color: var(--primary);
}

.toolbar-hint {
  font-size: 0.78rem;
  color: var(--muted-foreground);
}

.toolbar-buttons-group {
  order: -1;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.45rem;
}

.toolbar-action-btn {
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  padding: 0.4rem 0.75rem;
  border-radius: var(--radius-md);
  border: 1px solid var(--border);
  background: var(--card);
  color: var(--foreground);
  font-size: 0.76rem;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.15s ease;

  &:disabled {
    opacity: 0.45;
    cursor: not-allowed;
    transform: none !important;
  }

  &.timeline:not(:disabled):hover {
    border-color: var(--primary);
    color: var(--primary);
  }

  &.map-focus:not(:disabled):hover {
    border-color: #059669;
    color: #059669;
    background: rgba(5, 150, 105, 0.08);
  }

  &.nav:not(:disabled):hover {
    border-color: #0284c7;
    color: #0284c7;
    background: rgba(2, 132, 199, 0.08);
  }

  &.mark-error:not(:disabled) {
    color: #d97706;
    border-color: rgba(245, 158, 11, 0.35);

    &:hover {
      background: rgba(245, 158, 11, 0.12);
    }
  }

  &.delete-row:not(:disabled) {
    color: #dc2626;
    border-color: rgba(239, 68, 68, 0.35);

    &:hover {
      background: rgba(239, 68, 68, 0.12);
    }
  }
}

.table-scroll-container {
  width: 100%;
  overflow-x: auto;
  border-radius: var(--radius-md);
}

.data-table {
  width: 100%;
  min-width: 1420px;
  border-collapse: separate;
  border-spacing: 0;
  font-size: 0.8125rem;

  th,
  td {
    white-space: nowrap;
    vertical-align: middle;
    padding-block: 0.75rem;
    padding-inline: 0.75rem;
    text-align: center;
    border-bottom: 1px solid var(--border);
  }

  th.col-id,
  td.col-id,
  th.col-unit,
  td.col-unit {
    text-align: start;
  }

  thead th {
    background-color: oklch(from var(--foreground) l c h / 4%);
    color: var(--muted-foreground);
    font-weight: 700;
    font-size: 0.75rem;
  }

  tbody tr.clickable-row {
    cursor: pointer;
    transition: background-color 0.12s ease;

    &:hover {
      background-color: oklch(from var(--primary) l c h / 5%);
    }

    &.row-is-selected {
      background-color: oklch(from var(--primary) l c h / 10%);
      outline: 2px solid var(--primary);
      outline-offset: -2px;
    }
  }
}

.mission-id-badge {
  font-family: inherit;
  font-variant-numeric: tabular-nums;
  font-weight: 700;
  color: var(--primary);
  background-color: oklch(from var(--primary) l c h / 10%);
  border: 1px solid oklch(from var(--primary) l c h / 20%);
  padding-block: 0.15rem;
  padding-inline: 0.45rem;
  border-radius: var(--radius-sm);
}

.unit-cell {
  display: flex;
  flex-direction: column;
  gap: 0.15rem;
  max-width: 200px;
}

.unit-name {
  font-weight: 700;
  color: var(--foreground);
}

.union-sub {
  font-size: 0.75rem;
  color: var(--muted-foreground);
}

.operator-cell {
  display: flex;
  flex-direction: column;
  gap: 0.1rem;
  align-items: center;
}

.operator-name {
  font-weight: 600;
  color: var(--foreground);
}

.national-code-sub {
  font-size: 0.75rem;
  color: var(--muted-foreground);
  font-family: inherit;
  font-variant-numeric: tabular-nums;
}

.birthdate-text {
  font-family: inherit;
  font-variant-numeric: tabular-nums;
  font-size: 0.8125rem;
  font-weight: 600;
  color: var(--foreground);
}

.phone-text {
  font-family: inherit;
  font-variant-numeric: tabular-nums;
  color: var(--foreground);
}

.address-cell {
  display: flex;
  flex-direction: column;
  gap: 0.1rem;
  max-width: 200px;
  align-items: center;
  text-align: center;
  margin-inline: auto;
}

.address-text {
  font-weight: 600;
  color: var(--foreground);
  white-space: normal;
  line-height: 1.4;
}

.region-sub {
  font-size: 0.75rem;
  color: var(--muted-foreground);
}

.inspector-cell {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 0.35rem;
}

.inspector-name {
  font-weight: 700;
  color: var(--foreground);
}

.date-cell-text {
  font-size: 0.8125rem;
  font-weight: 500;
  color: var(--foreground);
}

.time-cell-text {
  font-family: inherit;
  font-variant-numeric: tabular-nums;
  font-size: 0.8125rem;
  color: var(--muted-foreground);
}

tr.table-notes-row {
  border-bottom: 1px solid var(--border);
  background-color: oklch(from var(--muted) l c h / 14%);
  transition: background-color 0.15s ease;
  cursor: pointer;

  td.td-notes-sub {
    padding: 0.4rem 1rem 0.65rem;
    text-align: start;
    vertical-align: middle;
    white-space: normal;
  }
}

.notes-sub-inner {
  display: flex;
  align-items: center;
  gap: 0.45rem;
  font-size: 0.75rem;
  line-height: 1.5;
}

.notes-sub-label {
  font-weight: 700;
  color: var(--primary);
  flex-shrink: 0;
}

.notes-sub-content {
  color: var(--foreground);
  white-space: normal;
  word-break: break-word;
}

tbody tr.clickable-row:hover + tr.table-notes-row,
tbody tr.table-notes-row:hover {
  background-color: oklch(from var(--primary) l c h / 6%);
}

.audit-cell {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}

.inspector-row {
  display: flex;
  align-items: center;
  gap: 0.25rem;
}

.inspector-name {
  font-weight: 700;
  color: var(--foreground);
}

.time-row {
  display: flex;
  flex-direction: column;
  font-size: 0.75rem;
}

.time-text {
  font-weight: 600;
  color: var(--foreground);
}

.date-text {
  color: var(--muted-foreground);
}

.priority-pill {
  font-size: 0.625rem;
  font-weight: 700;
  padding-block: 0.1rem;
  padding-inline: 0.4rem;
  border-radius: var(--radius-sm);
  display: inline-flex;
  width: fit-content;

  &.priority-urgent {
    background-color: rgba(239, 68, 68, 0.18);
    color: #dc2626;
  }
  &.priority-high {
    background-color: rgba(245, 158, 11, 0.18);
    color: #d97706;
  }
  &.priority-normal {
    background-color: rgba(59, 130, 246, 0.12);
    color: #2563eb;
  }
}

.table-status-pill {
  display: inline-flex;
  align-items: center;
  border-radius: 9999px;
  padding-block: 0.18rem;
  padding-inline: 0.625rem;
  font-size: 0.6875rem;
  font-weight: 700;

  &.is-seal {
    background-color: rgba(239, 68, 68, 0.18);
    color: #dc2626;
  }

  &.is-warning {
    background-color: oklch(from var(--warning) l c h / 25%);
    color: var(--warning-foreground);
  }

  &.is-done {
    background-color: oklch(from var(--success) l c h / 15%);
    color: var(--success);
  }

  &.is-pending {
    background-color: rgba(168, 85, 247, 0.18);
    color: #9333ea;
  }

  &.is-active {
    background-color: oklch(from var(--primary) l c h / 15%);
    color: var(--primary);
  }
}

.table-actions-cell {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 0.35rem;
}

.btn-op-action {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 2rem;
  height: 2rem;
  padding: 0;
  border-radius: var(--radius-md);
  font-size: 0.75rem;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.15s ease;
  border: 1px solid transparent;
  flex-shrink: 0;

  &.timeline {
    background-color: rgba(124, 58, 237, 0.1);
    color: #6d28d9;
    border-color: rgba(124, 58, 237, 0.25);

    &:hover {
      background-color: rgba(124, 58, 237, 0.18);
      border-color: #7c3aed;
      transform: translateY(-1px);
    }
  }

  &.map-focus {
    background-color: var(--primary);
    color: var(--primary-foreground);

    &:hover {
      filter: brightness(1.12);
      transform: translateY(-1px);
    }
  }

  &.nav {
    background-color: #f0f9ff;
    color: #0369a1;
    border-color: #bae6fd;

    &:hover {
      background-color: #e0f2fe;
      border-color: #38bdf8;
      transform: translateY(-1px);
    }
  }

  &.mark-error {
    background-color: rgba(245, 158, 11, 0.12);
    color: #d97706;
    border-color: rgba(245, 158, 11, 0.25);

    &:hover {
      background-color: rgba(245, 158, 11, 0.22);
      transform: translateY(-1px);
    }
  }

  &.delete-row {
    background-color: rgba(239, 68, 68, 0.12);
    color: #dc2626;
    border-color: rgba(239, 68, 68, 0.28);

    &:hover {
      background-color: rgba(239, 68, 68, 0.24);
      transform: translateY(-1px);
    }
  }
}

.empty-list-notice {
  text-align: center;
  padding-block: 2rem;
  color: var(--muted-foreground);
  font-size: 0.875rem;
}

.icon-sm {
  width: 1.125rem;
  height: 1.125rem;
}
.icon-xs {
  width: 0.875rem;
  height: 0.875rem;
}
.icon-xxs {
  width: 0.75rem;
  height: 0.75rem;
}

.gis-map {
  width: 100%;
  display: block;
}

.online-inspectors-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  padding-block: 0.65rem;
  padding-inline: 0.85rem;
  margin-block-end: 0.85rem;
  border-radius: var(--radius-md);
  background: var(--secondary, #f8fafc);
  border: 1px solid var(--border);
}

.online-bar-meta {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.65rem;
}

.live-status-pill {
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  padding-block: 0.25rem;
  padding-inline: 0.65rem;
  border-radius: 9999px;
  background: rgba(22, 163, 74, 0.12);
  color: #15803d;
  font-size: 0.78rem;
  font-weight: 700;
}

.live-pulse-dot,
.chip-live-dot {
  inline-size: 0.5rem;
  block-size: 0.5rem;
  border-radius: 9999px;
  background: #22c55e;
  box-shadow: 0 0 0 3px rgba(34, 197, 94, 0.22);
  flex-shrink: 0;
}

.sync-time-label {
  font-size: 0.72rem;
  color: var(--muted-foreground);
  font-variant-numeric: tabular-nums;
}

.online-chips-scroll {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.45rem;
  flex: 1 1 auto;
  min-inline-size: 0;
}

.online-inspector-chip {
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  padding-block: 0.28rem;
  padding-inline: 0.65rem;
  border-radius: 9999px;
  border: 1px solid var(--border);
  background: var(--card);
  color: var(--foreground);
  font-size: 0.76rem;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover,
  &.is-selected {
    border-color: #7c3aed;
    background: rgba(124, 58, 237, 0.08);
    color: #7c3aed;
  }
}

.no-online-inspectors-text {
  font-size: 0.76rem;
  color: var(--muted-foreground);
}

.btn-refresh-live {
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  padding-block: 0.35rem;
  padding-inline: 0.75rem;
  border-radius: var(--radius-md);
  border: 1px solid var(--border);
  background: var(--card);
  color: var(--foreground);
  font-size: 0.75rem;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover:not(:disabled) {
    border-color: var(--primary);
    color: var(--primary);
  }

  &:disabled {
    opacity: 0.6;
    cursor: not-allowed;
  }
}

.spin-icon {
  animation: live-spin 0.9s linear infinite;
}

@keyframes live-spin {
  from {
    transform: rotate(0deg);
  }
  to {
    transform: rotate(360deg);
  }
}

.missions-pagination-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 0.85rem;
  padding-top: 1rem;
  margin-top: 0.75rem;
  border-top: 1px solid var(--border);
}

.pagination-meta {
  display: flex;
  align-items: center;
  gap: 0.65rem;
  flex-wrap: wrap;
}

.pagination-summary {
  font-size: 0.8rem;
  color: var(--muted-foreground);
  font-weight: 500;
}

.elastic-badge {
  font-size: 0.7rem;
  font-weight: 600;
  padding: 0.15rem 0.55rem;
  border-radius: 9999px;
  background: rgba(14, 165, 233, 0.12);
  color: #0284c7;
  border: 1px solid rgba(14, 165, 233, 0.25);
}

.pagination-controls {
  display: flex;
  align-items: center;
  gap: 1rem;
  flex-wrap: wrap;
}

.page-size-label {
  display: inline-flex;
  align-items: center;
  gap: 0.4rem;
  font-size: 0.78rem;
  color: var(--muted-foreground);
}

.page-size-select {
  padding: 0.25rem 0.5rem;
  border-radius: var(--radius-sm);
  border: 1px solid var(--border);
  background: var(--card);
  color: var(--foreground);
  font-size: 0.78rem;
}

.cb-icon-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  background: transparent;
  border: none;
  padding: 0.15rem;
  cursor: pointer;
  color: var(--muted-foreground);
  transition: color 0.15s ease;
}

.cb-icon-btn:hover {
  color: var(--primary);
}

.shops-monitoring-bar {
  margin-top: 0.25rem;
  margin-bottom: 1rem;
  display: flex;
  align-items: center;
  justify-content: flex-start;
  flex-wrap: wrap;
  gap: 0.75rem;
}

.shops-toolbar-actions {
  order: -1;
}

.shops-sel-summary {
  background: var(--muted);
  color: var(--foreground);
  border: 1px solid var(--border);
  border-radius: 9999px;
  padding: 0.25rem 0.75rem;
  font-size: 0.75rem;
  font-weight: 600;
}

.shops-mobile-cards {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
}

@media (min-width: 1024px) {
  .shops-mobile-cards {
    display: none;
  }
}

.shop-mobile-card {
  background: var(--card);
  border: 1px solid var(--border);
  border-radius: var(--radius-lg);
  padding: 0.875rem;
  display: flex;
  flex-direction: column;
  gap: 0.65rem;
  cursor: pointer;
  transition: all 0.15s ease;
}

.shop-mobile-card.is-selected {
  border-color: var(--primary);
  background: rgba(14, 165, 233, 0.06);
}

.shop-mobile-card-top {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 0.5rem;
}

.shop-mobile-title-row {
  display: flex;
  align-items: flex-start;
  gap: 0.5rem;
}

.shop-mobile-name-group {
  display: flex;
  flex-direction: column;
  gap: 0.15rem;
}

.shop-mobile-name {
  font-size: 0.88rem;
  font-weight: 800;
  color: var(--foreground);
}

.shop-mobile-union {
  font-size: 0.72rem;
  color: var(--muted-foreground);
}

.shop-mobile-meta-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 0.4rem 0.75rem;
  background: var(--muted);
  padding: 0.6rem 0.75rem;
  border-radius: var(--radius-md);
  font-size: 0.75rem;
}

.shop-mobile-meta-item {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.25rem;
}

.shop-mobile-meta-item.full-row {
  grid-column: 1 / -1;
}

.meta-lbl {
  color: var(--muted-foreground);
  font-weight: 600;
}

.meta-val {
  color: var(--foreground);
  font-weight: 700;
}

.meta-sub {
  color: var(--muted-foreground);
  font-size: 0.7rem;
}

.shop-mobile-card-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 0.5rem;
  padding-top: 0.4rem;
  border-top: 1px dashed var(--border);
}

.shop-mobile-status-box {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: 0.2rem;
}

.shop-mobile-sla-text {
  font-size: 0.72rem;
  color: var(--muted-foreground);
}

.shop-mobile-date {
  font-size: 0.72rem;
  color: var(--muted-foreground);
  font-weight: 600;
}

.text-danger-bold {
  color: #dc2626 !important;
  font-weight: 800;
}

.mission-data-row.row-selected {
  background: rgba(14, 165, 233, 0.06);
}

.risk-pill-trigger {
  background: transparent;
  border: none;
  padding: 0;
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  border-radius: 9999px;
  transition: transform 0.12s ease, opacity 0.12s ease;

  &:hover {
    transform: translateY(-1px);
    opacity: 0.9;
  }
}

.shop-mobile-card-actions {
  display: inline-flex;
  align-items: center;
  gap: 0.4rem;
}

.gis-section-tabs {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.5rem;
  padding: 0.45rem;
  background: var(--card);
  border: 1px solid var(--border);
  border-radius: var(--radius-lg);
}

.gis-section-tab-btn {
  min-height: 44px;
  padding: 0.5rem 1rem;
  border-radius: var(--radius-md);
  border: 1px solid transparent;
  background: transparent;
  color: var(--muted-foreground);
  font-size: 0.86rem;
  font-weight: 700;
  display: inline-flex;
  align-items: center;
  gap: 0.45rem;
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover {
    color: var(--foreground);
    background: var(--muted);
  }

  &.is-active {
    background: var(--primary);
    color: var(--primary-foreground, #ffffff);
    box-shadow: 0 2px 8px rgba(14, 165, 233, 0.22);
  }
}

@media (max-width: 640px) {
  .gis-section-tab-btn {
    flex: 1 1 auto;
    justify-content: center;
    font-size: 0.8rem;
    padding: 0.45rem 0.7rem;
  }
}

@media (pointer: coarse), (max-width: 640px) {
  .shops-monitoring-bar {
    flex-direction: column;
    align-items: stretch;
  }

  .shops-monitoring-bar .btn-reset-filters,
  .shops-monitoring-bar .action-btn-primary {
    min-height: 44px;
    justify-content: center;
  }

  .shop-mobile-card-actions .tbl-action-btn,
  .cb-icon-btn,
  .risk-pill-trigger {
    min-width: 44px;
    min-height: 44px;
    justify-content: center;
  }
}
</style>
