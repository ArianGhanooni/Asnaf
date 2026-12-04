import { ref, computed, watch, onMounted, onBeforeUnmount } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useQuasar } from 'quasar';
import axios from 'axios';
import {
  ShieldAlert,
  Clock,
  Lock,
  Repeat,
  UserCheck,
  MapPin,
  Building2,
  Map as MapIcon,
  Filter as FilterIcon,
  TrendingUp,
  Receipt,
  FileWarning,
  ClipboardList,
  Users,
  Compass,
  Navigation as NavigationIcon,
  ShieldCheck,
  Radio,
} from 'lucide-vue-next';
import {
  dashboardApi,
  type AdminReportsOverviewDTO,
  type AuditTraceReportItemDTO,
  type CaseSlaAgingReportItemDTO,
  type FinancialResolutionReportItemDTO,
  type LifecycleFunnelStageDTO,
  type NeighborhoodCoverageReportItemDTO,
  type RepeatOffenderReportItemDTO,
  type RiskDistributionSummaryDTO,
  type UnionPerformanceReportItemDTO,
  type VoidedMissionReportItemDTO,
} from 'src/api/dashboardApi';
import { useUnitsStore } from 'src/stores/units';
import { useUnionsStore } from 'src/stores/unions';
import { useZonesStore, type CustomZone } from 'src/stores/zones';
import {
  ahvazNeighborhoods,
  isPointInPolygon,
  isValidCoordinate,
  normalizeNeighborhoodName,
} from 'src/utils/ahvazNeighborhoods';
import { statusLabels, type CaseStatus, type Mission, type Unit } from 'src/types/asnaf';
import type {
  InspectorGpsPresenceRow,
  InspectorPerformanceRow,
  MonthlyTrendDisplayRow,
  ReportCategoryKey,
  ReportCategoryMeta,
  ReportFilterState,
  ReportKpiItem,
  ReportTabKey,
  ReportTabMeta,
  ViolationGroupSummary,
} from 'src/types/reports';
import { normalizeDigits, extractApiErrorMessage } from 'src/utils/sharedValidators';
import { formatGregorianToJalali } from 'src/utils/jalali';
import { fa, faNum } from 'src/utils/fa';

const VALID_CATEGORIES: ReportCategoryKey[] = ['operations', 'performance', 'geotemporal', 'audit', 'live_inspectors'];

export const REPORT_CATEGORIES: ReportCategoryMeta[] = [
  {
    key: 'operations',
    title: 'عملیات بازرسی و تخلفات',
    subtitle: 'تفکیک تخلفات، اخطارهای ۷۲ ساعته، پلمپ و واحدهای پرتخلف',
    icon: ClipboardList,
    colorClass: 'tone-red',
    defaultTab: 'violations',
  },
  {
    key: 'performance',
    title: 'تحلیل عملکرد و منابع',
    subtitle: 'کارنامه بازرسان، پایش GPS و مقایسه عملکرد اتحادیه‌های صنفی',
    icon: Users,
    colorClass: 'tone-emerald',
    defaultTab: 'inspectors',
  },
  {
    key: 'geotemporal',
    title: 'پایش جغرافیایی و زمانی',
    subtitle: 'پوشش محلات اهواز، قیف و رسوب پرونده‌ها (SLA) و روند ماهانه',
    icon: Compass,
    colorClass: 'tone-blue',
    defaultTab: 'regional_coverage',
  },
  {
    key: 'audit',
    title: 'ممیزی مالی و بازرسی سیستم',
    subtitle: 'فیش‌های واریزی، نامه‌های فک پلمپ، ابطال ماموریت‌ها و لاگ اقدامات',
    icon: ShieldCheck,
    colorClass: 'tone-purple',
    defaultTab: 'financial_resolutions',
  },
  {
    key: 'live_inspectors',
    title: 'رویت وضعیت زنده موقعیت بازرسان',
    subtitle: 'نقشه زنده موقعیت مکانی بازرسان برخط بر روی نقشه نشان',
    icon: Radio,
    colorClass: 'tone-cyan',
    defaultTab: 'live_inspectors_map',
  },
];

export const REPORT_TABS: ReportTabMeta[] = [
  {
    key: 'violations',
    category: 'operations',
    title: 'گزارش تفکیکی تخلفات صنفی',
    shortTitle: 'تفکیک تخلفات',
    subtitle: 'تفکیک پرونده‌های ماده ۲۷، ماده ۲۸، عدم همکاری و علل بازرسی',
    icon: ShieldAlert,
  },
  {
    key: 'registered_missions',
    category: 'operations',
    title: 'گزارش و ردگیری مأموریت‌های ثبت‌شده',
    shortTitle: 'مأموریت‌های ثبت‌شده',
    subtitle: 'فهرست کامل مأموریت‌های تخصیص‌یافته، بازه زمانی، محلات مجاز و سوابق ردگیری (Trace)',
    icon: NavigationIcon,
  },
  {
    key: 'completed_inspections',
    category: 'operations',
    title: 'گزارش سرکشی‌های انجام‌شده',
    shortTitle: 'سرکشی‌های انجام‌شده',
    subtitle: 'فهرست کامل سرکشی‌های میدانی ثبت‌شده به تفکیک بازرس، واحد صنفی، تاریخ و وضعیت',
    icon: ClipboardList,
  },
  {
    key: 'warnings',
    category: 'operations',
    title: 'گزارش اخطاریه‌های ۷۲ ساعته و اماکن',
    shortTitle: 'اخطارها و اماکن',
    subtitle: 'وضعیت مهلت ۷۲ ساعته، اخطارهای ثانویه و ارجاعات اداره اماکن',
    icon: Clock,
  },
  {
    key: 'enforcement',
    category: 'operations',
    title: 'گزارش اقدامات انتظامی و پلمپ',
    shortTitle: 'پلمپ و فک پلمپ',
    subtitle: 'آمار واحدهای پلمپ‌شده، فک پلمپ و پرونده‌های منع پیگیری',
    icon: Lock,
  },
  {
    key: 'repeat_offenders',
    category: 'operations',
    title: 'گزارش واحدها و متصدیان پرتخلف',
    shortTitle: 'تکرار تخلف',
    subtitle: 'شناسایی متصدیان و واحدهای صنفی دارای سابقه تکرار تخلف و اخطار',
    icon: Repeat,
  },
  {
    key: 'inspectors',
    category: 'performance',
    title: 'کارنامه و ارزیابی عملکرد بازرسان',
    shortTitle: 'کارنامه بازرسان',
    subtitle: 'عملکرد کمی و میدانی هر بازرس به تفکیک پرونده، مأموریت و مناطق',
    icon: UserCheck,
  },
  {
    key: 'inspector_gps',
    category: 'performance',
    title: 'پایش حضور میدانی و موقعیت GPS بازرسان',
    shortTitle: 'حضور و GPS',
    subtitle: 'وضعیت آنلاین/آفلاین، آخرین موقعیت مکانی، امتیاز و بار کاری جاری',
    icon: MapPin,
  },
  {
    key: 'unions_performance',
    category: 'performance',
    title: 'مقایسه و کارنامه عملکرد اتحادیه‌های صنفی',
    shortTitle: 'عملکرد اتحادیه‌ها',
    subtitle: 'رتبه‌بندی اتحادیه‌ها بر اساس بازرسی، اخطار، پلمپ و نرخ مختومه‌سازی',
    icon: Building2,
  },
  {
    key: 'regional_coverage',
    category: 'geotemporal',
    title: 'گزارش جغرافیایی پوشش مناطق و محلات',
    shortTitle: 'پوشش محلات',
    subtitle: 'تراکم بازرسی و تخلفات محلات اهواز و شناسایی مناطق بدون پوشش',
    icon: MapIcon,
  },
  {
    key: 'sla_funnel',
    category: 'geotemporal',
    title: 'قیف تبدیل مراحل و رسوب پرونده‌ها (SLA)',
    shortTitle: 'قیف و رسوب SLA',
    subtitle: 'نرخ تبدیل مراحل و رصد پرونده‌های معطل‌مانده بیش از ۷۲ ساعت / ۱۰ روز',
    icon: FilterIcon,
  },
  {
    key: 'monthly_trends',
    category: 'geotemporal',
    title: 'روندهای زمانی و تحلیل ماهانه عملیات',
    shortTitle: 'روند ماهانه',
    subtitle: 'تحلیل سری زمانی مأموریت‌ها و پلمپ‌ها در ماه‌های سال شمسی',
    icon: TrendingUp,
  },
  {
    key: 'financial_resolutions',
    category: 'audit',
    title: 'ممیزی مالی، فیش‌های واریزی و نامه‌ها',
    shortTitle: 'ممیزی مالی و فیش‌ها',
    subtitle: 'رهگیری شناسه فیش واریزی، شماره نامه فک پلمپ/منع پیگیری و مهلت مقرر',
    icon: Receipt,
  },
  {
    key: 'system_audit_errors',
    category: 'audit',
    title: 'ممیزی خطاها، ابطال مأموریت‌ها و تاریخچه',
    shortTitle: 'ابطال‌ها و لاگ سیستم',
    subtitle: 'گزارش مأموریت‌های ابطال‌شده (خطای انسانی) و زنجیره اقدامات کاربران',
    icon: FileWarning,
  },
  {
    key: 'live_inspectors_map',
    category: 'live_inspectors',
    title: 'رویت وضعیت زنده موقعیت بازرسان بر روی نقشه نشان',
    shortTitle: 'نقشه زنده بازرسان',
    subtitle: 'پایش لحظه‌ای موقعیت GPS بازرسان آنلاین و وضعیت حضور میدانی روی نقشه نشان',
    icon: Radio,
  },
];

function createEmptyRiskSummary(): RiskDistributionSummaryDTO {
  return {
    totalEvaluatedShops: 0,
    criticalCount: 0,
    highCount: 0,
    mediumCount: 0,
    lowCount: 0,
    averageRiskScore: 0,
    byUnion: [],
    byNeighborhood: [],
  };
}

function createEmptyAdminReports(): AdminReportsOverviewDTO {
  return {
    financialResolutions: [],
    voidedMissions: [],
    neighborhoodCoverages: [],
    unionPerformances: [],
    slaAgingItems: [],
    repeatOffenders: [],
    funnelStages: [],
    recentAuditTraces: [],
    monthlyTrends: [],
    riskSummary: createEmptyRiskSummary(),
  };
}

function toComparableDate(val?: string | null): string {
  if (!val) return '';
  const norm = normalizeDigits(val).trim();
  const match = norm.match(/(\d{4})[/-](\d{1,2})[/-](\d{1,2})/);
  if (!match) return '';
  const [, y, m, d] = match;
  return `${y}/${m!.padStart(2, '0')}/${d!.padStart(2, '0')}`;
}

function formatIsoDateTimeToPersian(isoString?: string | null): string {
  if (!isoString) return 'ثبت نشده';
  const d = new Date(isoString);
  if (Number.isNaN(d.getTime())) return 'ثبت نشده';
  const datePart = formatGregorianToJalali(d);
  try {
    const timePart = new Intl.DateTimeFormat('fa-IR', {
      hour: '2-digit',
      minute: '2-digit',
      hour12: false,
    }).format(d);
    return `${fa(datePart)} ${timePart}`;
  } catch {
    return fa(datePart);
  }
}

function escapeCsvCell(value: string | number | undefined | null): string {
  const str = String(value ?? '').replace(/"/g, '""');
  return `"${str}"`;
}

export function useAdminReports() {
  const $q = useQuasar();
  const route = useRoute();
  const router = useRouter();
  const unitsStore = useUnitsStore();
  const unionsStore = useUnionsStore();
  const zonesStore = useZonesStore();

  const activeCategory = ref<ReportCategoryKey>('operations');
  const activeTab = ref<ReportTabKey>('violations');

  const filters = ref<ReportFilterState>({
    fromDate: '',
    toDate: '',
    selectedUnion: 'all',
    selectedInspector: 'all',
    selectedRegion: 'all',
    searchQuery: '',
    onlyUncoveredNeighborhoods: false,
    onlySlaBreached: false,
  });

  const loadingBackendReports = ref(false);
  const backendError = ref<string | null>(null);
  const backendReports = ref<AdminReportsOverviewDTO>(createEmptyAdminReports());
  const voidedPage = ref(1);
  const voidedPageSize = ref(15);
  const tracesPage = ref(1);
  const tracesPageSize = ref(20);
  const loadingPagedAudit = ref(false);
  const pagedVoidedItems = ref<VoidedMissionReportItemDTO[]>([]);
  const pagedAuditTraceItems = ref<AuditTraceReportItemDTO[]>([]);
  const pagedVoidedMeta = ref({ totalCount: 0, totalPages: 1, searchEngineUsed: false });
  const pagedAuditTracesMeta = ref({ totalCount: 0, totalPages: 1, searchEngineUsed: false });
  let auditAbortController: AbortController | null = null;
  let auditDebounceTimer: ReturnType<typeof setTimeout> | null = null;

  let reportsAbortController: AbortController | null = null;
  let fetchDebounceTimer: ReturnType<typeof setTimeout> | null = null;

  function resolveTabMeta(tabKey: ReportTabKey): ReportTabMeta {
    return REPORT_TABS.find((t) => t.key === tabKey) ?? REPORT_TABS[0]!;
  }

  function applyQueryToState(): void {
    const qTab = typeof route.query.tab === 'string' ? route.query.tab : '';
    const qCat = typeof route.query.category === 'string' ? route.query.category : '';

    const matchedTab = REPORT_TABS.find((t) => t.key === qTab);
    if (matchedTab) {
      activeTab.value = matchedTab.key;
      activeCategory.value = matchedTab.category;
    } else if (VALID_CATEGORIES.includes(qCat as ReportCategoryKey)) {
      const cat = qCat as ReportCategoryKey;
      activeCategory.value = cat;
      const catMeta = REPORT_CATEGORIES.find((c) => c.key === cat);
      if (catMeta) activeTab.value = catMeta.defaultTab;
    }

    filters.value.fromDate = typeof route.query.from === 'string' ? route.query.from : '';
    filters.value.toDate = typeof route.query.to === 'string' ? route.query.to : '';
    filters.value.selectedUnion = typeof route.query.union === 'string' && route.query.union ? route.query.union : 'all';
    filters.value.selectedInspector = typeof route.query.inspector === 'string' && route.query.inspector ? route.query.inspector : 'all';
    filters.value.selectedRegion = typeof route.query.region === 'string' && route.query.region ? route.query.region : 'all';
    filters.value.searchQuery = typeof route.query.q === 'string' ? route.query.q : '';
    filters.value.onlyUncoveredNeighborhoods = route.query.uncovered === '1';
    filters.value.onlySlaBreached = route.query.breached === '1';
  }

  function syncStateToUrl(): void {
    const nextQuery: Record<string, string> = {
      category: activeCategory.value,
      tab: activeTab.value,
    };
    if (filters.value.fromDate.trim()) nextQuery.from = filters.value.fromDate.trim();
    if (filters.value.toDate.trim()) nextQuery.to = filters.value.toDate.trim();
    if (filters.value.selectedUnion !== 'all') nextQuery.union = filters.value.selectedUnion;
    if (filters.value.selectedInspector !== 'all') nextQuery.inspector = filters.value.selectedInspector;
    if (filters.value.selectedRegion !== 'all') nextQuery.region = filters.value.selectedRegion;
    if (filters.value.searchQuery.trim()) nextQuery.q = filters.value.searchQuery.trim();
    if (filters.value.onlyUncoveredNeighborhoods) nextQuery.uncovered = '1';
    if (filters.value.onlySlaBreached) nextQuery.breached = '1';

    void router.replace({ query: nextQuery });
  }

  function selectCategory(category: ReportCategoryKey): void {
    activeCategory.value = category;
    const currentTabMeta = resolveTabMeta(activeTab.value);
    if (currentTabMeta.category !== category) {
      const catMeta = REPORT_CATEGORIES.find((c) => c.key === category);
      if (catMeta) {
        activeTab.value = catMeta.defaultTab;
      }
    }
    syncStateToUrl();
  }

  function selectTab(tabKey: ReportTabKey): void {
    const meta = resolveTabMeta(tabKey);
    activeTab.value = meta.key;
    activeCategory.value = meta.category;
    syncStateToUrl();
  }

  function resolveSelectedUnionId(): string | undefined {
    if (filters.value.selectedUnion === 'all') return undefined;
    const found = unionsStore.unions.find(
      (u) => u.name === filters.value.selectedUnion || u.officialName === filters.value.selectedUnion,
    );
    return found?.id;
  }

  async function fetchBackendReports(): Promise<void> {
    if (reportsAbortController) {
      reportsAbortController.abort();
    }
    reportsAbortController = new AbortController();
    loadingBackendReports.value = true;
    backendError.value = null;

    try {
      const unionId = resolveSelectedUnionId();
      const data = await dashboardApi.getAdminReports(
        {
          fromDatePersian: filters.value.fromDate || undefined,
          toDatePersian: filters.value.toDate || undefined,
          unionId,
        },
        reportsAbortController.signal,
      );
      backendReports.value = data;
    } catch (err: unknown) {
      if (axios.isCancel(err)) return;
      backendError.value = extractApiErrorMessage(err, 'خطا در دریافت داده‌های تحلیلی گزارش‌ها');
    } finally {
      loadingBackendReports.value = false;
    }
  }

  async function fetchPagedAuditReports(): Promise<void> {
    if (auditAbortController) {
      auditAbortController.abort();
    }
    auditAbortController = new AbortController();
    loadingPagedAudit.value = true;
    try {
      const unionId = resolveSelectedUnionId();
      const res = await dashboardApi.getPagedAuditReports(
        {
          voidedPage: voidedPage.value,
          voidedPageSize: voidedPageSize.value,
          tracesPage: tracesPage.value,
          tracesPageSize: tracesPageSize.value,
          search: filters.value.searchQuery.trim() || undefined,
          fromDatePersian: filters.value.fromDate || undefined,
          toDatePersian: filters.value.toDate || undefined,
          unionId,
          unionName: filters.value.selectedUnion !== 'all' ? filters.value.selectedUnion : undefined,
          inspectorName: filters.value.selectedInspector !== 'all' ? filters.value.selectedInspector : undefined,
        },
        auditAbortController.signal,
      );
      pagedVoidedItems.value = res.voidedMissions?.items ?? [];
      pagedVoidedMeta.value = {
        totalCount: res.voidedMissions?.totalCount ?? 0,
        totalPages: res.voidedMissions?.totalPages ?? 1,
        searchEngineUsed: Boolean(res.voidedMissions?.searchEngineUsed),
      };
      pagedAuditTraceItems.value = res.auditTraces?.items ?? [];
      pagedAuditTracesMeta.value = {
        totalCount: res.auditTraces?.totalCount ?? 0,
        totalPages: res.auditTraces?.totalPages ?? 1,
        searchEngineUsed: Boolean(res.auditTraces?.searchEngineUsed),
      };
    } catch (err: unknown) {
      if (axios.isCancel(err)) return;
      backendError.value = extractApiErrorMessage(err, 'خطا در دریافت گزارش صفحه‌بندی شده ابطال‌ها و لاگ اقدامات');
    } finally {
      loadingPagedAudit.value = false;
    }
  }

  async function refreshAllData(): Promise<void> {
    await Promise.all([
      unitsStore.fetchUnits(),
      unitsStore.fetchMissions(),
      unitsStore.fetchInspectors(),
      unionsStore.fetchUnions(),
      zonesStore.loadZones(),
      fetchBackendReports(),
      ...(activeTab.value === 'system_audit_errors' ? [fetchPagedAuditReports()] : []),
    ]);
  }

  onMounted(() => {
    applyQueryToState();
    void refreshAllData();
  });

  onBeforeUnmount(() => {
    if (reportsAbortController) {
      reportsAbortController.abort();
      reportsAbortController = null;
    }
    if (auditAbortController) {
      auditAbortController.abort();
      auditAbortController = null;
    }
    if (fetchDebounceTimer) {
      clearTimeout(fetchDebounceTimer);
      fetchDebounceTimer = null;
    }
    if (auditDebounceTimer) {
      clearTimeout(auditDebounceTimer);
      auditDebounceTimer = null;
    }
  });

  watch(
    () => [filters.value.fromDate, filters.value.toDate, filters.value.selectedUnion] as const,
    () => {
      syncStateToUrl();
      if (fetchDebounceTimer) clearTimeout(fetchDebounceTimer);
      fetchDebounceTimer = setTimeout(() => {
        void fetchBackendReports();
        if (activeTab.value === 'system_audit_errors') {
          voidedPage.value = 1;
          tracesPage.value = 1;
          void fetchPagedAuditReports();
        }
      }, 300);
    },
  );

  watch(
    () => [activeTab.value, filters.value.selectedInspector, filters.value.searchQuery] as const,
    ([tab], [oldTab]) => {
      if (tab !== 'system_audit_errors') return;
      if (tab !== oldTab) {
        void fetchPagedAuditReports();
        return;
      }
      if (auditDebounceTimer) clearTimeout(auditDebounceTimer);
      auditDebounceTimer = setTimeout(() => {
        voidedPage.value = 1;
        tracesPage.value = 1;
        void fetchPagedAuditReports();
      }, 350);
    },
  );

  watch([voidedPage, voidedPageSize, tracesPage, tracesPageSize], () => {
    if (activeTab.value === 'system_audit_errors') {
      void fetchPagedAuditReports();
    }
  });

  watch(
    () => [
      filters.value.selectedInspector,
      filters.value.selectedRegion,
      filters.value.searchQuery,
      filters.value.onlyUncoveredNeighborhoods,
      filters.value.onlySlaBreached,
    ] as const,
    () => {
      syncStateToUrl();
    },
  );

  function isWithinDateRange(dateStr?: string | null): boolean {
    const from = toComparableDate(filters.value.fromDate);
    const to = toComparableDate(filters.value.toDate);
    if (!from && !to) return true;
    const target = toComparableDate(dateStr);
    if (!target) return true;
    if (from && target < from) return false;
    if (to && target > to) return false;
    return true;
  }

  function matchesSearch(fields: (string | number | null | undefined)[]): boolean {
    const q = normalizeDigits(filters.value.searchQuery).trim().toLowerCase();
    if (!q) return true;
    return fields.some((field) => {
      if (field === null || field === undefined) return false;
      return normalizeDigits(String(field)).toLowerCase().includes(q);
    });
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
    return direct || 'بازرس میدانی';
  }

  function getStageLabel(status: CaseStatus | string): string {
    const extraLabels: Record<string, string> = {
      new_inspection: 'سرکشی ثبت‌شده',
      field_inspection: 'سرکشی میدانی',
      readySeal: 'آماده پلمپ',
      completed: 'انجام‌شده',
      done: 'انجام‌شده',
    };
    return statusLabels[status as CaseStatus] || extraLabels[status] || status || 'نامشخص';
  }

  const unionOptions = computed<string[]>(() => {
    const set = new Set<string>();
    for (const u of unitsStore.units) if (u.union) set.add(u.union);
    for (const m of unitsStore.missions) if (m.union) set.add(m.union);
    for (const un of unionsStore.unions) if (un.name) set.add(un.name);
    return Array.from(set).sort((a, b) => a.localeCompare(b, 'fa'));
  });

  const inspectorOptions = computed<string[]>(() => {
    const set = new Set<string>();
    for (const m of unitsStore.missions) if (m.inspector) set.add(m.inspector);
    for (const ins of unitsStore.inspectors) if (ins.fullName) set.add(ins.fullName);
    for (const u of unitsStore.units) {
      const ins = getUnitInspector(u);
      if (ins) set.add(ins);
    }
    return Array.from(set).sort((a, b) => a.localeCompare(b, 'fa'));
  });

  const regionOptions = computed<string[]>(() => {
    const set = new Set<string>();
    for (const u of unitsStore.units) if (u.region) set.add(u.region);
    for (const m of unitsStore.missions) if (m.region) set.add(m.region);
    for (const nc of allNeighborhoodCoverages.value) {
      if (nc.districtName) set.add(nc.districtName);
    }
    return Array.from(set).sort((a, b) => a.localeCompare(b, 'fa'));
  });

  const visibleTabsForCategory = computed<ReportTabMeta[]>(() =>
    REPORT_TABS.filter((t) => t.category === activeCategory.value),
  );

  const activeTabMeta = computed<ReportTabMeta>(() => resolveTabMeta(activeTab.value));

  // --- Filtered base entities ---
  const filteredUnits = computed<Unit[]>(() => {
    return unitsStore.units.filter((u) => {
      if (filters.value.selectedUnion !== 'all' && u.union !== filters.value.selectedUnion) return false;
      if (filters.value.selectedInspector !== 'all' && getUnitInspector(u) !== filters.value.selectedInspector) return false;
      if (filters.value.selectedRegion !== 'all' && !u.region.includes(filters.value.selectedRegion)) return false;
      if (!isWithinDateRange(u.warning1Date || u.date)) return false;
      if (!matchesSearch([u.name, u.operator, u.nationalId, u.mobile, u.union, u.violation, u.region, u.warningNo])) return false;
      return true;
    });
  });

  const filteredMissions = computed<Mission[]>(() => {
    return unitsStore.missions.filter((m) => {
      if (filters.value.selectedUnion !== 'all' && m.union !== filters.value.selectedUnion) return false;
      if (filters.value.selectedInspector !== 'all' && m.inspector !== filters.value.selectedInspector) return false;
      if (filters.value.selectedRegion !== 'all' && !m.region.includes(filters.value.selectedRegion)) return false;
      if (!isWithinDateRange(m.date || m.createAt)) return false;
      if (!matchesSearch([
        m.title,
        m.targetUnit,
        m.operatorName,
        m.inspector,
        m.union,
        m.place,
        m.region,
        m.allowedNeighborhoodNames?.join(' '),
      ])) return false;
      return true;
    });
  });

  // --- Tab: Completed Field Inspections ---
  const completedInspections = computed<Mission[]>(() =>
    filteredMissions.value.filter(
      (m) =>
        m.latestStatus !== 'cancelled' &&
        m.latestStatus !== 'voided' &&
        (Boolean(m.shopId || m.targetUnit) || m.status === 'done'),
    ),
  );

  // --- Tab 1: Violations ---
  const violationGroups = computed<ViolationGroupSummary[]>(() => {
    const map = new Map<string, number>();
    const total = Math.max(1, filteredUnits.value.length);
    for (const u of filteredUnits.value) {
      const reason = (u.violation || 'تخلف عمومی / سایر').trim();
      map.set(reason, (map.get(reason) ?? 0) + 1);
    }
    return Array.from(map.entries())
      .map(([label, count]) => ({
        label,
        count,
        percent: Math.max(6, Math.round((count / total) * 100)),
      }))
      .sort((a, b) => b.count - a.count);
  });

  // --- Tab 2: Warnings & Amaken ---
  const warningAndAmakenUnits = computed<Unit[]>(() =>
    filteredUnits.value.filter(
      (u) =>
        u.status === 'warning_72h' ||
        u.status === 'warning_1' ||
        u.status === 'warning' ||
        u.status === 'amaken_secondary' ||
        u.status === 'warning_2' ||
        u.status === 'seal_requested' ||
        u.status === 'seal_ordered',
    ),
  );

  // --- Tab 3: Enforcement ---
  const enforcementUnits = computed<Unit[]>(() =>
    filteredUnits.value.filter(
      (u) =>
        u.status === 'sealed' ||
        u.status === 'unsealed' ||
        u.status === 'dismissed' ||
        u.status === 'seal_ordered' ||
        u.status === 'readySeal',
    ),
  );

  // --- Tab 4: Repeat Offenders ---
  const repeatOffenders = computed<RepeatOffenderReportItemDTO[]>(() => {
    return backendReports.value.repeatOffenders.filter((item) => {
      if (filters.value.selectedUnion !== 'all' && item.unionName !== filters.value.selectedUnion) return false;
      if (filters.value.selectedRegion !== 'all' && !item.neighborhoodName.includes(filters.value.selectedRegion)) return false;
      return matchesSearch([
        item.shopName,
        item.operatorFullName,
        item.operatorNationalCode,
        item.operatorPhoneNumber,
        item.unionName,
        item.neighborhoodName,
      ]);
    });
  });

  // --- Tab 5: Inspector Performance ---
  const inspectorPerformance = computed<InspectorPerformanceRow[]>(() => {
    const map = new Map<
      string,
      {
        units: number;
        missions: number;
        warnings: number;
        sealed: number;
        dismissed: number;
        regions: Set<string>;
      }
    >();

    for (const u of filteredUnits.value) {
      const name = getUnitInspector(u);
      const entry = map.get(name) ?? {
        units: 0,
        missions: 0,
        warnings: 0,
        sealed: 0,
        dismissed: 0,
        regions: new Set<string>(),
      };
      entry.units += 1;
      if (u.status === 'warning_72h' || u.status === 'warning_1' || u.status === 'warning') entry.warnings += 1;
      if (u.status === 'sealed') entry.sealed += 1;
      if (u.status === 'dismissed') entry.dismissed += 1;
      if (u.region) entry.regions.add(u.region);
      map.set(name, entry);
    }

    for (const m of filteredMissions.value) {
      const name = m.inspector || 'نامشخص';
      const entry = map.get(name) ?? {
        units: 0,
        missions: 0,
        warnings: 0,
        sealed: 0,
        dismissed: 0,
        regions: new Set<string>(),
      };
      entry.missions += 1;
      if (m.region) entry.regions.add(m.region);
      map.set(name, entry);
    }

    return Array.from(map.entries())
      .map(([inspector, v]) => ({
        inspector,
        totalUnits: v.units,
        totalMissions: v.missions,
        warningsCount: v.warnings,
        sealedCount: v.sealed,
        dismissedCount: v.dismissed,
        regions: Array.from(v.regions).join('، ') || '—',
      }))
      .sort((a, b) => b.totalUnits + b.totalMissions - (a.totalUnits + a.totalMissions));
  });

  // --- Tab 6: Inspector GPS Presence ---
  const inspectorGpsRows = computed<InspectorGpsPresenceRow[]>(() => {
    return unitsStore.inspectors
      .filter((ins) => {
        if (filters.value.selectedUnion !== 'all' && !(ins.unionName || '').includes(filters.value.selectedUnion)) {
          return false;
        }
        if (filters.value.selectedInspector !== 'all' && ins.fullName !== filters.value.selectedInspector) {
          return false;
        }
        return matchesSearch([ins.fullName, ins.unionName, ins.phoneNumber, ins.nationalCode]);
      })
      .map((ins) => ({
        inspectorId: ins.inspectorId,
        fullName: ins.fullName,
        unionName: ins.unionName || 'اتاق اصناف اهواز',
        phoneNumber: ins.phoneNumber || '—',
        isActive: ins.isActive,
        isOnline: Boolean(ins.isOnline),
        hasActiveLocation: Boolean(ins.hasActiveLocation),
        lastLatitude: ins.lastLatitude ?? null,
        lastLongitude: ins.lastLongitude ?? null,
        lastLocationAtPersian: formatIsoDateTimeToPersian(ins.lastLocationAt),
        activeMissionsCount: ins.activeMissionsCount ?? 0,
        score: ins.score ?? 0,
      }))
      .sort((a, b) => Number(b.isOnline) - Number(a.isOnline) || b.activeMissionsCount - a.activeMissionsCount);
  });

  // --- Tab 7: Unions Performance ---
  const unionPerformances = computed<UnionPerformanceReportItemDTO[]>(() => {
    const source = backendReports.value.unionPerformances;
    return source.filter((u) => {
      if (filters.value.selectedUnion !== 'all' && u.unionName !== filters.value.selectedUnion) return false;
      return matchesSearch([u.unionName, u.categoryTitle, u.presidentName]);
    });
  });

  // --- Tab 8: Neighborhood Coverage ---
  const allNeighborhoodCoverages = computed<NeighborhoodCoverageReportItemDTO[]>(() => {
    const mergedByNormName = new Map<string, NeighborhoodCoverageReportItemDTO>();
    const customZonesByNormName = new Map<string, CustomZone>();

    for (const cz of zonesStore.zones) {
      const norm = normalizeNeighborhoodName(cz.name);
      if (norm && !customZonesByNormName.has(norm)) {
        customZonesByNormName.set(norm, cz);
      }
    }

    for (const nc of backendReports.value.neighborhoodCoverages) {
      const norm = normalizeNeighborhoodName(nc.neighborhoodName);
      if (!norm) continue;
      mergedByNormName.set(norm, { ...nc });
    }

    // Ensure all 40 official Ahvaz neighborhoods are represented if backend returned fewer items
    for (const ahv of ahvazNeighborhoods) {
      const norm = normalizeNeighborhoodName(ahv.name);
      if (!norm) continue;
      const existing = mergedByNormName.get(norm);
      if (!existing) {
        mergedByNormName.set(norm, {
          neighborhoodId: ahv.constantId,
          neighborhoodName: ahv.name,
          districtName: ahv.region,
          totalMissions: 0,
          totalShops: 0,
          warningsCount: 0,
          sealedCount: 0,
          dismissedOrUnsealedCount: 0,
          assignedInspectorsCount: 0,
          lastInspectionDatePersian: 'بدون سابقه',
          isCovered: false,
        });
      } else if (!existing.districtName || existing.districtName === 'اهواز') {
        mergedByNormName.set(norm, {
          ...existing,
          districtName: ahv.region,
        });
      }
    }

    // Ensure all user-drawn custom zones are represented
    for (const cz of zonesStore.zones) {
      const norm = normalizeNeighborhoodName(cz.name);
      if (!norm) continue;
      if (!mergedByNormName.has(norm)) {
        mergedByNormName.set(norm, {
          neighborhoodId: cz.id,
          neighborhoodName: cz.name,
          districtName: cz.region || 'اهواز',
          totalMissions: 0,
          totalShops: 0,
          warningsCount: 0,
          sealedCount: 0,
          dismissedOrUnsealedCount: 0,
          assignedInspectorsCount: 0,
          lastInspectionDatePersian: 'بدون سابقه',
          isCovered: false,
        });
      }
    }

    // Enrich any uncovered or custom-zone entries using live missions and units (including polygon containment)
    const result: NeighborhoodCoverageReportItemDTO[] = [];
    for (const [normName, item] of mergedByNormName.entries()) {
      const customZone = customZonesByNormName.get(normName);
      const staticNeigh = ahvazNeighborhoods.find(
        (n) =>
          n.constantId.toLowerCase() === item.neighborhoodId.toLowerCase() ||
          normalizeNeighborhoodName(n.name) === normName ||
          n.aliases.some((a) => normalizeNeighborhoodName(a) === normName),
      );
      const polygon = customZone?.polygon ?? staticNeigh?.polygon;
      const targetIdLower = item.neighborhoodId.toLowerCase();

      const matchedMissions = filteredMissions.value.filter((m) => {
        if (m.neighborhoodConstantId && m.neighborhoodConstantId.toLowerCase() === targetIdLower) return true;
        if (m.allowedNeighborhoodIds?.some((id) => id.toLowerCase() === targetIdLower)) return true;
        if (m.neighborhoodName && normalizeNeighborhoodName(m.neighborhoodName) === normName) return true;
        if (m.allowedNeighborhoodNames?.some((n) => normalizeNeighborhoodName(n) === normName)) return true;
        if (m.place && normalizeNeighborhoodName(m.place).includes(normName)) return true;
        const lat = typeof m.latitude === 'number' ? m.latitude : m.x;
        const lng = typeof m.longitude === 'number' ? m.longitude : m.y;
        if (polygon && polygon.length >= 3 && isValidCoordinate(lat, lng)) {
          if (isPointInPolygon([lat!, lng!], polygon)) return true;
        }
        return false;
      });

      const matchedUnits = filteredUnits.value.filter((u) => {
        if (u.neighborhoodConstantId && u.neighborhoodConstantId.toLowerCase() === targetIdLower) return true;
        if (u.neighborhoodName && normalizeNeighborhoodName(u.neighborhoodName) === normName) return true;
        if (u.address && normalizeNeighborhoodName(u.address).includes(normName)) return true;
        if (u.region && normalizeNeighborhoodName(u.region).includes(normName)) return true;
        const lat = typeof u.latitude === 'number' ? u.latitude : u.x;
        const lng = typeof u.longitude === 'number' ? u.longitude : u.y;
        if (polygon && polygon.length >= 3 && isValidCoordinate(lat, lng)) {
          if (isPointInPolygon([lat!, lng!], polygon)) return true;
        }
        return false;
      });

      const hasInspectorFilter = filters.value.selectedInspector !== 'all';
      const totalMissions = hasInspectorFilter
        ? matchedMissions.length
        : Math.max(item.totalMissions, matchedMissions.length);
      const totalShops = hasInspectorFilter
        ? matchedUnits.length
        : Math.max(item.totalShops, matchedUnits.length);

      const localWarnings = matchedUnits.filter(
        (u) => u.status === 'warning_72h' || u.status === 'warning_1' || u.status === 'warning',
      ).length;
      const localSealed = matchedUnits.filter((u) => u.status === 'sealed').length;
      const localResolved = matchedUnits.filter(
        (u) => u.status === 'dismissed' || u.status === 'unsealed' || u.status === 'completed',
      ).length;
      const localInspectors = new Set(
        matchedMissions.map((m) => m.inspectorBaseProfileId || m.inspector).filter(Boolean),
      ).size;

      let lastDate = item.lastInspectionDatePersian;
      if (!lastDate || lastDate === 'بدون سابقه') {
        const latestLocalDate =
          matchedMissions
            .map((m) => m.date || m.startDate)
            .concat(matchedUnits.map((u) => u.date || u.warning1Date))
            .filter((d): d is string => Boolean(d && d !== '—'))
            .sort((a, b) => toComparableDate(b).localeCompare(toComparableDate(a)))[0] || '';
        if (latestLocalDate) {
          lastDate = latestLocalDate;
        }
      }

      result.push({
        ...item,
        districtName:
          item.districtName && item.districtName !== 'اهواز'
            ? item.districtName
            : customZone?.region || staticNeigh?.region || 'اهواز',
        totalMissions,
        totalShops,
        warningsCount: hasInspectorFilter ? localWarnings : Math.max(item.warningsCount, localWarnings),
        sealedCount: hasInspectorFilter ? localSealed : Math.max(item.sealedCount, localSealed),
        dismissedOrUnsealedCount: hasInspectorFilter
          ? localResolved
          : Math.max(item.dismissedOrUnsealedCount, localResolved),
        assignedInspectorsCount: hasInspectorFilter
          ? localInspectors
          : Math.max(item.assignedInspectorsCount, localInspectors),
        lastInspectionDatePersian: lastDate || 'بدون سابقه',
        isCovered: totalMissions > 0 || totalShops > 0,
      });
    }

    return result.sort(
      (a, b) =>
        b.totalMissions + b.totalShops - (a.totalMissions + a.totalShops) ||
        a.neighborhoodName.localeCompare(b.neighborhoodName, 'fa'),
    );
  });

  const neighborhoodCoverages = computed<NeighborhoodCoverageReportItemDTO[]>(() => {
    return allNeighborhoodCoverages.value.filter((nc) => {
      if (filters.value.onlyUncoveredNeighborhoods && nc.isCovered) return false;
      if (
        filters.value.selectedRegion !== 'all' &&
        !nc.districtName.includes(filters.value.selectedRegion) &&
        !filters.value.selectedRegion.includes(nc.districtName) &&
        !filters.value.selectedRegion.includes(nc.neighborhoodName)
      ) {
        return false;
      }
      return matchesSearch([nc.neighborhoodName, nc.districtName]);
    });
  });

  // --- Tab 9: SLA Aging & Funnel ---
  const funnelStages = computed<LifecycleFunnelStageDTO[]>(() => backendReports.value.funnelStages);

  const slaAgingItems = computed<CaseSlaAgingReportItemDTO[]>(() => {
    return backendReports.value.slaAgingItems.filter((item) => {
      if (filters.value.onlySlaBreached && !item.isBreached) return false;
      if (filters.value.selectedUnion !== 'all' && item.unionName !== filters.value.selectedUnion) return false;
      if (filters.value.selectedInspector !== 'all' && item.inspectorName !== filters.value.selectedInspector) return false;
      if (filters.value.selectedRegion !== 'all' && !item.neighborhoodName.includes(filters.value.selectedRegion)) return false;
      return matchesSearch([item.shopName, item.operatorName, item.unionName, item.inspectorName, item.neighborhoodName]);
    });
  });

  // --- Tab 10: Monthly Trends ---
  const monthlyTrends = computed<MonthlyTrendDisplayRow[]>(() => {
    const raw = backendReports.value.monthlyTrends;
    return raw.map((item, idx) => {
      const prev = idx > 0 ? raw[idx - 1] : undefined;
      const deltaFromPrev = prev ? item.missionCount - prev.missionCount : null;
      const sealRatePercent =
        item.missionCount > 0 ? Math.round((item.sealCount / item.missionCount) * 1000) / 10 : 0;
      return {
        month: item.month,
        missionCount: item.missionCount,
        sealCount: item.sealCount,
        sealRatePercent,
        deltaFromPrev,
      };
    });
  });

  // --- Tab 11: Financial Resolutions ---
  const financialResolutions = computed<FinancialResolutionReportItemDTO[]>(() => {
    return backendReports.value.financialResolutions.filter((item) => {
      if (filters.value.selectedUnion !== 'all' && item.unionName !== filters.value.selectedUnion) return false;
      if (filters.value.selectedRegion !== 'all' && !item.districtName.includes(filters.value.selectedRegion) && !item.neighborhoodName.includes(filters.value.selectedRegion)) {
        return false;
      }
      if (!isWithinDateRange(item.resolvedAtPersian)) return false;
      return matchesSearch([
        item.shopName,
        item.operatorFullName,
        item.operatorNationalCode,
        item.paymentCode,
        item.letterNo,
        item.unionName,
        item.resolvedByUserName,
      ]);
    });
  });

  // --- Tab 12: Voided Missions & Audit Traces ---
  const voidedMissions = computed<VoidedMissionReportItemDTO[]>(() => {
    return backendReports.value.voidedMissions.filter((item) => {
      if (filters.value.selectedUnion !== 'all' && item.unionName !== filters.value.selectedUnion) return false;
      if (filters.value.selectedInspector !== 'all' && item.inspectorName !== filters.value.selectedInspector) return false;
      if (!isWithinDateRange(item.voidedAtPersian)) return false;
      return matchesSearch([item.shopName, item.operatorFullName, item.inspectorName, item.voidReason, item.voidedByInfo]);
    });
  });

  const auditTraces = computed<AuditTraceReportItemDTO[]>(() => {
    return backendReports.value.recentAuditTraces.filter((item) => {
      if (filters.value.selectedUnion !== 'all' && item.unionName !== filters.value.selectedUnion) return false;
      if (filters.value.selectedInspector !== 'all' && item.inspectorName !== filters.value.selectedInspector) return false;
      if (!isWithinDateRange(item.createdAtPersian)) return false;
      return matchesSearch([item.shopName, item.unionName, item.inspectorName, item.title, item.description, item.userCreatedName]);
    });
  });

  // --- Risk Summary ---
  const riskSummary = computed<RiskDistributionSummaryDTO>(
    () => backendReports.value.riskSummary ?? createEmptyRiskSummary(),
  );

  // --- Category-Specific Dynamic KPI Cards ---
  const activeKpis = computed<ReportKpiItem[]>(() => {
    if (activeCategory.value === 'operations') {
      const units = filteredUnits.value;
      const summary = riskSummary.value;
      const criticalOrHighLocal = units.filter(
        (u) => u.riskLevel === 'critical' || u.riskLevel === 'high',
      ).length;
      const criticalOrHighCount =
        summary.totalEvaluatedShops > 0
          ? summary.criticalCount + summary.highCount
          : criticalOrHighLocal;
      return [
        {
          key: 'total_ops',
          label: 'کل پرونده‌ها و عملیات',
          value: faNum(Math.max(units.length, filteredMissions.value.length)),
          tone: 'blue',
        },
        {
          key: 'warnings_72h',
          label: 'اخطارهای ۷۲ ساعته',
          value: faNum(units.filter((u) => u.status === 'warning_72h' || u.status === 'warning_1' || u.status === 'warning').length),
          tone: 'amber',
        },
        {
          key: 'amaken_ref',
          label: 'ارجاع اماکن / دستور پلمپ',
          value: faNum(units.filter((u) => u.status === 'amaken_secondary' || u.status === 'warning_2' || u.status === 'seal_ordered').length),
          tone: 'orange',
        },
        {
          key: 'repeat_cnt',
          label: 'پرونده‌های پرتخلف تکراری',
          value: faNum(repeatOffenders.value.length),
          tone: 'red',
        },
        {
          key: 'risk_critical_high',
          label: 'پرونده‌های ریسک بحرانی و بالا',
          value: faNum(criticalOrHighCount),
          tone: 'red',
        },
      ];
    }

    if (activeCategory.value === 'performance') {
      const onlineCount = inspectorGpsRows.value.filter((i) => i.isOnline).length;
      const totalWorkload = inspectorGpsRows.value.reduce((acc, cur) => acc + cur.activeMissionsCount, 0);
      return [
        {
          key: 'active_inspectors',
          label: 'کل بازرسان ثبت‌شده',
          value: faNum(Math.max(inspectorPerformance.value.length, inspectorGpsRows.value.length)),
          tone: 'blue',
        },
        {
          key: 'online_gps',
          label: 'بازرسان آنلاین (GPS فعال)',
          value: faNum(onlineCount),
          tone: 'emerald',
        },
        {
          key: 'active_workload',
          label: 'ماموریت‌های باز در دست بازرسان',
          value: faNum(totalWorkload),
          tone: 'amber',
        },
        {
          key: 'unions_count',
          label: 'اتحادیه‌های تحت پایش',
          value: faNum(unionPerformances.value.length),
          tone: 'teal',
        },
      ];
    }

    if (activeCategory.value === 'geotemporal') {
      const allNeigh = allNeighborhoodCoverages.value;
      const covered = allNeigh.filter((n) => n.isCovered).length;
      const breached = slaAgingItems.value.filter((s) => s.isBreached).length;
      return [
        {
          key: 'covered_neigh',
          label: 'محلات دارای پوشش بازرسی',
          value: `${faNum(covered)} از ${faNum(allNeigh.length)}`,
          tone: 'emerald',
        },
        {
          key: 'uncovered_neigh',
          label: 'محلات فاقد پوشش بازرسی',
          value: faNum(Math.max(0, allNeigh.length - covered)),
          tone: 'amber',
        },
        {
          key: 'sla_breached',
          label: 'پرونده‌های رسوبی (خارج از مهلت SLA)',
          value: faNum(breached),
          tone: 'red',
        },
        {
          key: 'months_tracked',
          label: 'دوره‌های ماهانه ثبت‌شده',
          value: faNum(monthlyTrends.value.length),
          tone: 'blue',
        },
      ];
    }

    if (activeCategory.value === 'live_inspectors') {
      const totalIns = liveInspectors.value.length;
      const onlineCount = liveInspectors.value.filter((i) => i.isOnline).length;
      const withGpsCount = liveInspectors.value.filter(
        (i) => i.isOnline && typeof i.lastLatitude === 'number' && typeof i.lastLongitude === 'number',
      ).length;
      const offlineCount = Math.max(0, totalIns - onlineCount);
      return [
        {
          key: 'live_total',
          label: 'کل بازرسان فیلترشده',
          value: faNum(totalIns),
          tone: 'blue',
        },
        {
          key: 'live_online',
          label: 'بازرسان آنلاین (برخط)',
          value: faNum(onlineCount),
          tone: 'emerald',
        },
        {
          key: 'live_gps',
          label: 'دارای موقعیت فعال روی نقشه',
          value: faNum(withGpsCount),
          tone: 'teal',
        },
        {
          key: 'live_offline',
          label: 'بازرسان آفلاین',
          value: faNum(offlineCount),
          tone: 'amber',
        },
      ];
    }

    const totalFin = financialResolutions.value.length;
    const unsealedFin = financialResolutions.value.filter((f) => f.resolutionType === 'unsealed').length;
    return [
      {
        key: 'fin_total',
        label: 'کل فیش‌ها و مختومه‌های مالی',
        value: faNum(totalFin),
        tone: 'emerald',
      },
      {
        key: 'fin_unsealed',
        label: 'فک پلمپ‌های دارای شناسه واریز',
        value: faNum(unsealedFin),
        tone: 'blue',
      },
      {
        key: 'voided_count',
        label: 'ماموریت‌های ابطال‌شده (خطای انسانی)',
        value: faNum(
          activeTab.value === 'system_audit_errors'
            ? pagedVoidedMeta.value.totalCount
            : voidedMissions.value.length,
        ),
        tone: 'red',
      },
      {
        key: 'audit_traces',
        label: 'رویدادهای ثبت‌شده زنجیره اقدامات',
        value: faNum(
          activeTab.value === 'system_audit_errors'
            ? pagedAuditTracesMeta.value.totalCount
            : auditTraces.value.length,
        ),
        tone: 'purple',
      },
    ];
  });

  function resetFilters(): void {
    filters.value.fromDate = '';
    filters.value.toDate = '';
    filters.value.selectedUnion = 'all';
    filters.value.selectedInspector = 'all';
    filters.value.selectedRegion = 'all';
    filters.value.searchQuery = '';
    filters.value.onlyUncoveredNeighborhoods = false;
    filters.value.onlySlaBreached = false;
    syncStateToUrl();
    void fetchBackendReports();
  }

  function handlePrint(): void {
    window.print();
  }

  function handleExportCsv(): void {
    let headers: string[] = [];
    let rows: (string | number)[][] = [];
    let fileName = `asnaf-report-${activeTab.value}.csv`;

    switch (activeTab.value) {
      case 'violations':
        headers = ['عنوان تخلف', 'واحد صنفی', 'اتحادیه', 'منطقه', 'بازرس', 'تاریخ', 'مرحله فعلی'];
        rows = filteredUnits.value.map((u) => [
          u.violation || 'سایر',
          u.name,
          u.union,
          u.region,
          getUnitInspector(u),
          u.warning1Date || u.date || '',
          getStageLabel(u.status),
        ]);
        break;
      case 'registered_missions':
        headers = ['عنوان مأموریت', 'بازرس مسئول', 'اتحادیه', 'منطقه / محلات مجاز', 'تاریخ شروع', 'تاریخ پایان', 'واحد صنفی / نوع', 'تعداد ردگیری', 'وضعیت فعلی'];
        rows = filteredMissions.value.map((m) => [
          m.title || m.type || 'مأموریت بازرسی',
          m.inspector,
          m.union,
          m.allowedNeighborhoodNames && m.allowedNeighborhoodNames.length > 0
            ? `${m.region} (${m.allowedNeighborhoodNames.join('، ')})`
            : `${m.region}${m.place ? ` - ${m.place}` : ''}`,
          m.startDate || m.date || '',
          m.endDate || m.startDate || m.date || '',
          m.targetUnit || 'گشت منطقه‌ای',
          m.traceCount ?? m.traces?.length ?? 0,
          getStageLabel(m.latestStatus || m.status),
        ]);
        break;
      case 'completed_inspections':
        headers = ['عنوان سرکشی', 'نام واحد صنفی', 'متصدی', 'شماره تماس', 'اتحادیه', 'منطقه / محله', 'بازرس', 'تاریخ سرکشی', 'ساعت', 'وضعیت فعلی'];
        rows = completedInspections.value.map((m) => [
          m.title || m.type || 'سرکشی میدانی',
          m.targetUnit || '—',
          m.operatorName || '—',
          m.operatorPhoneNumber || m.operatorPhone || '—',
          m.union,
          `${m.region}${m.neighborhoodName ? ` - ${m.neighborhoodName}` : ''}`,
          m.inspector,
          m.date || '',
          m.time || '',
          getStageLabel(m.latestStatus || m.status),
        ]);
        break;
      case 'warnings':
        headers = ['نام واحد', 'متصدی', 'اتحادیه', 'منطقه / محله', 'شماره اخطار', 'تاریخ اخطار', 'وضعیت'];
        rows = warningAndAmakenUnits.value.map((u) => [
          u.name,
          u.operator,
          u.union,
          `${u.region} - ${u.neighborhoodName || ''}`,
          u.warningNo || '',
          u.warning1Date || u.date || '',
          getStageLabel(u.status),
        ]);
        break;
      case 'enforcement':
        headers = ['نام واحد', 'متصدی', 'اتحادیه', 'منطقه', 'بازرس', 'تاریخ', 'نتیجه نهایی'];
        rows = enforcementUnits.value.map((u) => [
          u.name,
          u.operator,
          u.union,
          u.region,
          getUnitInspector(u),
          u.warning1Date || u.date || '',
          getStageLabel(u.status),
        ]);
        break;
      case 'repeat_offenders':
        headers = ['واحد صنفی', 'متصدی', 'کد ملی', 'موبایل', 'اتحادیه', 'محله', 'تعداد پرونده/تکرار', 'تعداد اخطار', 'پلمپ', 'آخرین وضعیت', 'آخرین تاریخ'];
        rows = repeatOffenders.value.map((r) => [
          r.shopName,
          r.operatorFullName,
          r.operatorNationalCode,
          r.operatorPhoneNumber,
          r.unionName,
          r.neighborhoodName,
          r.totalCasesCount,
          r.warningsCount,
          r.sealedCount,
          getStageLabel(r.latestStatus),
          r.lastIncidentDatePersian,
        ]);
        break;
      case 'inspectors':
        headers = ['نام بازرس', 'پرونده ثبتی', 'مأموریت تخصیصی', 'اخطار ۷۲ ساعته', 'پلمپ', 'منع پیگیری', 'مناطق تحت پوشش'];
        rows = inspectorPerformance.value.map((r) => [
          r.inspector,
          r.totalUnits,
          r.totalMissions,
          r.warningsCount,
          r.sealedCount,
          r.dismissedCount,
          r.regions,
        ]);
        break;
      case 'inspector_gps':
      case 'live_inspectors_map':
        headers = ['نام بازرس', 'اتحادیه', 'موبایل', 'وضعیت حساب', 'وضعیت GPS', 'آخرین زمان ارسال موقعیت', 'مأموریت‌های باز', 'امتیاز'];
        rows = inspectorGpsRows.value.map((r) => [
          r.fullName,
          r.unionName,
          r.phoneNumber,
          r.isActive ? 'فعال' : 'غیرفعال',
          r.isOnline ? 'آنلاین' : r.hasActiveLocation ? 'موقعیت ثبت‌شده' : 'بدون موقعیت',
          r.lastLocationAtPersian,
          r.activeMissionsCount,
          r.score,
        ]);
        break;
      case 'unions_performance':
        headers = ['نام اتحادیه', 'رسته/دسته', 'رئیس اتحادیه', 'بازرسان فعال', 'کاربران', 'کل پرونده‌ها', 'کل مأموریت‌ها', 'اخطار ۷۲ ساعته', 'اماکن', 'پلمپ', 'فک پلمپ', 'منع پیگیری', 'نرخ مختومه‌سازی (%)'];
        rows = unionPerformances.value.map((u) => [
          u.unionName,
          u.categoryTitle,
          u.presidentName,
          u.activeInspectorsCount,
          u.unionUsersCount,
          u.totalShopsCount,
          u.totalMissionsCount,
          u.warnings72hCount,
          u.amakenCount,
          u.sealedCount,
          u.unsealedCount,
          u.dismissedCount,
          u.resolutionRatePercent,
        ]);
        break;
      case 'regional_coverage':
        headers = ['نام محله', 'منطقه', 'وضعیت پوشش', 'تعداد مأموریت', 'پرونده‌های صنفی', 'اخطارها', 'پلمپ', 'مختومه', 'بازرسان تخصیصی', 'آخرین تاریخ بازرسی'];
        rows = neighborhoodCoverages.value.map((n) => [
          n.neighborhoodName,
          n.districtName,
          n.isCovered ? 'دارای پوشش' : 'بدون پوشش',
          n.totalMissions,
          n.totalShops,
          n.warningsCount,
          n.sealedCount,
          n.dismissedOrUnsealedCount,
          n.assignedInspectorsCount,
          n.lastInspectionDatePersian,
        ]);
        break;
      case 'sla_funnel':
        headers = ['واحد صنفی', 'متصدی', 'اتحادیه', 'بازرس', 'محله', 'مرحله فعلی', 'تاریخ ورود به مرحله', 'ساعت ماندگاری', 'سقف مجاز (ساعت)', 'وضعیت SLA'];
        rows = slaAgingItems.value.map((s) => [
          s.shopName,
          s.operatorName,
          s.unionName,
          s.inspectorName,
          s.neighborhoodName,
          getStageLabel(s.currentStatus),
          s.stageEnteredAtPersian,
          s.hoursInCurrentStage,
          s.slaThresholdHours,
          s.isBreached ? 'تاخیر و تخطی از مهلت' : 'در مهلت مجاز',
        ]);
        break;
      case 'monthly_trends':
        headers = ['ماه شمسی', 'تعداد مأموریت‌ها', 'تعداد پلمپ', 'نرخ پلمپ (%)', 'تغییر نسبت به ماه قبل'];
        rows = monthlyTrends.value.map((m) => [
          m.month,
          m.missionCount,
          m.sealCount,
          m.sealRatePercent,
          m.deltaFromPrev === null ? '—' : m.deltaFromPrev,
        ]);
        break;
      case 'financial_resolutions':
        headers = ['نوع اقدام', 'واحد صنفی', 'متصدی', 'کد ملی', 'اتحادیه', 'شناسه فیش واریزی', 'شماره نامه', 'مهلت مقرر', 'کاربر ثبت‌کننده', 'تاریخ اقدام'];
        rows = financialResolutions.value.map((f) => [
          f.resolutionTitle,
          f.shopName,
          f.operatorFullName,
          f.operatorNationalCode,
          f.unionName,
          f.paymentCode,
          f.letterNo,
          f.graceEndDate,
          f.resolvedByUserName,
          f.resolvedAtPersian,
        ]);
        break;
      case 'system_audit_errors':
        headers = ['نوع رویداد', 'واحد / مأموریت', 'اتحادیه', 'بازرس', 'کاربر اقدام‌کننده', 'تاریخ', 'شرح / علت'];
        rows = [
          ...voidedMissions.value.map((v) => [
            'ابطال مأموریت',
            v.shopName,
            v.unionName,
            v.inspectorName,
            v.voidedByInfo,
            v.voidedAtPersian,
            v.voidReason,
          ]),
          ...auditTraces.value.map((t) => [
            getStageLabel(t.missionStatus),
            t.shopName,
            t.unionName,
            t.inspectorName,
            t.userCreatedName,
            t.createdAtPersian,
            t.description || t.title,
          ]),
        ];
        break;
    }

    const csvLines = [
      headers.map(escapeCsvCell).join(','),
      ...rows.map((row) => row.map(escapeCsvCell).join(',')),
    ];
    const bom = '\uFEFF';
    const blob = new Blob([bom + csvLines.join('\n')], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    URL.revokeObjectURL(url);

    $q.notify({
      type: 'positive',
      message: 'فایل گزارش اکسل (CSV) با موفقیت دانلود شد.',
      position: 'top',
      timeout: 2200,
    });
  }

  const liveInspectors = computed(() => {
    const query = normalizeDigits(filters.value.searchQuery.trim()).toLowerCase();
    return unitsStore.inspectors.filter((ins) => {
      if (filters.value.selectedUnion !== 'all' && ins.unionName !== filters.value.selectedUnion) {
        return false;
      }
      if (filters.value.selectedInspector !== 'all' && ins.fullName !== filters.value.selectedInspector) {
        return false;
      }
      if (query) {
        const hay = `${ins.fullName || ''} ${ins.unionName || ''}`.toLowerCase();
        if (!hay.includes(query)) return false;
      }
      return true;
    });
  });

  async function refreshLiveInspectors(): Promise<void> {
    await unitsStore.fetchInspectors();
  }

  return {
    activeCategory,
    activeTab,
    activeTabMeta,
    visibleTabsForCategory,
    filters,
    loadingBackendReports,
    backendError,
    unionOptions,
    inspectorOptions,
    regionOptions,
    activeKpis,
    filteredUnits,
    filteredMissions,
    completedInspections,
    liveInspectors,
    refreshLiveInspectors,
    violationGroups,
    warningAndAmakenUnits,
    enforcementUnits,
    repeatOffenders,
    inspectorPerformance,
    inspectorGpsRows,
    unionPerformances,
    neighborhoodCoverages,
    funnelStages,
    slaAgingItems,
    monthlyTrends,
    financialResolutions,
    voidedMissions,
    auditTraces,
    voidedPage,
    voidedPageSize,
    tracesPage,
    tracesPageSize,
    loadingPagedAudit,
    pagedVoidedItems,
    pagedAuditTraceItems,
    pagedVoidedMeta,
    pagedAuditTracesMeta,
    riskSummary,
    selectCategory,
    selectTab,
    getUnitInspector,
    getStageLabel,
    resetFilters,
    refreshAllData,
    handlePrint,
    handleExportCsv,
  };
}
