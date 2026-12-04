import { defineStore } from 'pinia';
import { ref, computed } from 'vue';
import axios from 'axios';
import {
  shopsApi,
  type ShopDTO,
  type FetchShopsParams,
  type FetchPagedShopsParams,
  type PagedShopsResponseDTO,
  type CreateShopPayload,
  type UpdateShopPayload,
} from 'src/api/shopsApi';
import {
  missionsApi,
  type MissionDTO,
  type FetchMissionsParams,
  type FetchPagedMissionsParams,
  type PagedMissionsResponseDTO,
  type RegionalNeighborhoodAssignmentDTO,
  type AssignRegionalNeighborhoodPayload,
  type CreateFieldInspectionPayload,
  type AssignFollowupBatchPayload,
  type UpdateFollowupAssignmentPayload,
  type ResolveMissionPayload,
} from 'src/api/missionsApi';
import {
  inspectorsApi,
  type InspectorMonitoringDTO,
  type FetchInspectorsParams,
} from 'src/api/inspectorsApi';
import { matchNeighborhoodByName } from 'src/utils/ahvazNeighborhoods';
import { extractApiErrorMessage } from 'src/utils/sharedValidators';
import { parseJalaliToIso, formatGregorianToJalali } from 'src/utils/jalali';
import { fa } from 'src/utils/fa';
import { containsNoSignPhrase, evaluateFuzzyRisk } from 'src/utils/fuzzyRiskEngine';
import type {
  Unit,
  CaseStatus,
  AuditEntry,
  Article27Match,
  Article27Status,
  GracePeriodUnit,
  UnsealLetter,
  SmsLogEntry,
  InspectorWarningReportItem,
  Mission,
  MissionStatus,
  MissionCompletionReport,
  OperatorFiveFields,
  OperatorAuditLog,
  RegionalAssignmentInput,
  FollowupBatchAssignmentInput,
  FuzzyRiskSettings,
  RiskLevel,
} from 'src/types/asnaf';

const GUID_REGEX = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

function isGuid(val?: string | null): val is string {
  return typeof val === 'string' && GUID_REGEX.test(val.trim());
}

function toStableNumericId(guidOrId: string): number {
  let hash = 2166136261;
  for (let i = 0; i < guidOrId.length; i++) {
    hash ^= guidOrId.charCodeAt(i);
    hash = Math.imul(hash, 16777619);
  }
  return (hash >>> 0) % 90000000 + 10000000;
}

function formatPersianDate(isoString?: string | null): string {
  const d = isoString ? new Date(isoString) : new Date();
  if (Number.isNaN(d.getTime())) return '—';
  try {
    return new Intl.DateTimeFormat('fa-IR', {
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
    }).format(d);
  } catch {
    return d.toISOString().slice(0, 10);
  }
}

function formatPersianTime(isoString?: string | null): string {
  const d = isoString ? new Date(isoString) : new Date();
  if (Number.isNaN(d.getTime())) return '—';
  try {
    return new Intl.DateTimeFormat('fa-IR', {
      hour: '2-digit',
      minute: '2-digit',
      hour12: false,
    }).format(d);
  } catch {
    return d.toISOString().slice(11, 16);
  }
}

function formatPersianDateTime(isoString?: string | null): string {
  return `${formatPersianDate(isoString)} ${formatPersianTime(isoString)}`;
}

function mapShopStatusToCaseStatus(status?: string | null): CaseStatus {
  const clean = (status || '').trim();
  const valid: CaseStatus[] = [
    'new_inspection',
    'field_inspection',
    'regional_assigned',
    'warning_72h',
    'warning_1',
    'amaken_secondary',
    'warning_2',
    'seal_requested',
    'seal_ordered',
    'sealed',
    'dismissed',
    'unsealed',
    'completed',
    'vacated',
    'licensed',
    'warning',
    'readySeal',
    'collect',
  ];
  if (valid.includes(clean as CaseStatus)) {
    return clean as CaseStatus;
  }
  return 'new_inspection';
}

function mapLatestStatusToMissionStatus(latestStatus?: string | null): MissionStatus {
  const clean = (latestStatus || '').trim().toLowerCase();
  if (clean === 'completed' || clean === 'done' || clean === 'dismissed' || clean === 'sealed' || clean === 'unsealed') {
    return 'done';
  }
  if (clean === 'pending_approval' || clean === 'seal_requested') {
    return 'pending_approval';
  }
  return 'active';
}

function mapPriorityTitle(title?: string | null): 'normal' | 'high' | 'urgent' {
  const t = (title || '').trim().toLowerCase();
  if (t.includes('فوری') || t.includes('آنی') || t.includes('urgent')) return 'urgent';
  if (t.includes('بالا') || t.includes('مهم') || t.includes('high')) return 'high';
  return 'normal';
}

function normalizeRiskLevel(raw?: string | null): RiskLevel {
  switch ((raw || '').trim().toLowerCase()) {
    case 'critical':
      return 'critical';
    case 'high':
      return 'high';
    case 'medium':
      return 'medium';
    default:
      return 'low';
  }
}

export function mapShopDtoToUnit(dto: ShopDTO, settings?: FuzzyRiskSettings | null): Unit {
  const neigh = matchNeighborhoodByName(dto.neighborhoodConstantId || dto.neighborhoodName || dto.businessUnitAddress);
  const regionLabel = neigh?.region ? `اهواز - ${neigh.region}` : 'اهواز';
  const status = mapShopStatusToCaseStatus(dto.currentStatus);
  const hasLicense = typeof dto.hasLicense === 'boolean' ? dto.hasLicense : status === 'licensed';
  const noSign = Boolean(dto.hasNoSignboard) || containsNoSignPhrase(dto.businessUnitName, settings);
  const immediateCritical = settings?.immediateCriticalStatuses ?? ['readySeal', 'seal_ordered', 'seal_requested'];
  const warningExpired =
    Boolean(dto.isWarningExpired) ||
    immediateCritical.some((s) => s.toLowerCase() === (dto.currentStatus || '').trim().toLowerCase());

  return {
    id: toStableNumericId(dto.id),
    backendId: dto.id,
    missionId: dto.missionId || undefined,
    inspector: dto.inspectorFullName || undefined,
    inspectorBaseProfileId: dto.inspectorBaseProfileId || undefined,
    unionId: dto.unionId,
    name: dto.businessUnitName || 'واحد صنفی',
    operator: dto.operatorFullName || `${dto.operatorFirstName} ${dto.operatorLastName}`.trim(),
    operatorFirstName: dto.operatorFirstName,
    operatorLastName: dto.operatorLastName,
    nationalId: dto.operatorNationalCode || '',
    mobile: dto.operatorPhoneNumber || '',
    birthDate: dto.operatorBirthDate ? formatGregorianToJalali(dto.operatorBirthDate) : undefined,
    union: dto.unionName || 'اتحادیه صنفی',
    region: dto.neighborhoodName ? `${regionLabel} (${dto.neighborhoodName})` : regionLabel,
    address: dto.businessUnitAddress || dto.neighborhoodName || '',
    violation: dto.inspectionReasonTitle || 'سرکشی و بازرسی صنفی',
    status,
    date: formatPersianDate(dto.createAt),
    createAt: dto.createAt,
    distance: 0,
    x: dto.latitude,
    y: dto.longitude,
    latitude: dto.latitude,
    longitude: dto.longitude,
    neighborhoodConstantId: dto.neighborhoodConstantId ?? neigh?.constantId,
    neighborhoodName: dto.neighborhoodName ?? neigh?.name,
    municipalDistrictConstantId: dto.municipalDistrictConstantId ?? neigh?.regionConstantId,
    inspectionReasonConstantId: dto.inspectionReasonConstantId ?? undefined,
    inspectionReasonTitle: dto.inspectionReasonTitle ?? undefined,
    hasLicense,
    licenseNumber: dto.licenseNumber ?? undefined,
    licenseFileUrl: dto.licenseFileUrl ?? undefined,
    graceEndDate: dto.graceEndDatePersian ?? (dto.graceEndDate ? formatGregorianToJalali(dto.graceEndDate) : undefined),
    simbaTrackingCode: dto.simbaTrackingCode ?? undefined,
    riskScore: dto.riskScore,
    riskLevel: dto.riskLevel ? normalizeRiskLevel(dto.riskLevel) : undefined,
    riskLevelTitlePersian: dto.riskLevelTitlePersian ?? undefined,
    riskTriggeredRules: dto.riskTriggeredRules,
    riskActionRecommendation: dto.riskActionRecommendation ?? undefined,
    risk: {
      noLicense: !hasLicense,
      nonCooperation: Boolean(dto.hasNonCooperation),
      noSign,
      warningExpired,
    },
  };
}

export function mapMissionDtoToMission(dto: MissionDTO): Mission {
  const rawRecord = dto as unknown as Record<string, unknown>;
  const inspectorProfileId =
    (typeof rawRecord.inspectorBaseProfileId === 'string' ? rawRecord.inspectorBaseProfileId : undefined) ??
    (typeof rawRecord.baseProfileId === 'string' ? rawRecord.baseProfileId : undefined);
  const neigh = matchNeighborhoodByName(
    dto.neighborhoodConstantId || dto.neighborhoodName || dto.businessUnitAddress,
  );
  const place = dto.neighborhoodName || neigh?.name || dto.businessUnitAddress || 'اهواز';
  const region = dto.municipalDistrictName || neigh?.region || 'اهواز';

  const missionDatePersian =
    dto.missionDatePersian ||
    (dto.missionDate ? formatPersianDate(dto.missionDate) : formatPersianDate(dto.createAt));
  const missionEndDatePersian =
    dto.missionEndDatePersian ||
    (dto.missionEndDate ? formatPersianDate(dto.missionEndDate) : undefined) ||
    missionDatePersian;
  const rawMissionTime = dto.missionTime?.trim();
  const missionTime =
    rawMissionTime && rawMissionTime !== '00:00' && rawMissionTime !== '۰۰:۰۰'
      ? rawMissionTime
      : formatPersianTime(dto.createAt || dto.missionDate);

  return {
    id: toStableNumericId(dto.id),
    backendId: dto.id,
    inspectorBaseProfileId: inspectorProfileId,
    inspector: dto.inspectorFullName || 'بازرس تعیین‌نشده',
    inspectorPhoneNumber: dto.inspectorPhoneNumber ?? undefined,
    region,
    place,
    status: mapLatestStatusToMissionStatus(dto.latestStatus),
    latestStatus: dto.latestStatus ?? undefined,
    x: dto.latitude ?? 0,
    y: dto.longitude ?? 0,
    latitude: dto.latitude ?? null,
    longitude: dto.longitude ?? null,
    time: missionTime,
    date: missionDatePersian,
    startDate: missionDatePersian,
    endDate: missionEndDatePersian,
    createAt: dto.createAt,
    lastModifiedAt: dto.lastModifiedAt,
    type: dto.title || 'ماموریت بازرسی میدانی',
    title: dto.title ?? undefined,
    priority: mapPriorityTitle(dto.priorityTitle),
    priorityConstantId: dto.priorityConstantId,
    shopId: dto.shopId ?? undefined,
    targetUnit: dto.shopName ?? undefined,
    operatorName: dto.operatorFullName ?? undefined,
    operatorNationalCode: dto.operatorNationalCode ?? undefined,
    operatorPhoneNumber: dto.operatorPhoneNumber ?? undefined,
    operatorPhone: dto.operatorPhoneNumber ?? undefined,
    operatorBirthDate: dto.operatorBirthDate ? formatGregorianToJalali(dto.operatorBirthDate) : undefined,
    businessUnitAddress: dto.businessUnitAddress ?? undefined,
    union: dto.unionName || 'اتاق اصناف اهواز',
    unionId: dto.unionId,
    neighborhoodConstantId: dto.neighborhoodConstantId,
    neighborhoodName: dto.neighborhoodName ?? neigh?.name,
    municipalDistrictConstantId: dto.municipalDistrictConstantId,
    allowedNeighborhoodIds: dto.allowedNeighborhoodIds,
    allowedNeighborhoodNames: dto.allowedNeighborhoodNames,
    traceCount: dto.traceCount,
    traces: dto.traces || [],
    notes: dto.desc ?? undefined,
    riskScore: dto.riskScore,
    riskLevel: dto.riskLevel ? normalizeRiskLevel(dto.riskLevel) : undefined,
    riskActionRecommendation: dto.riskActionRecommendation ?? undefined,
    hasNonCooperation: dto.hasNonCooperation,
    simbaTrackingCode: dto.simbaTrackingCode ?? undefined,
    smsSent: typeof dto.smsSent === 'boolean' ? dto.smsSent : undefined,
    smsStatusMessage: dto.smsStatusMessage ?? undefined,
  };
}

export const useUnitsStore = defineStore('units', () => {
  // Real backend-backed state (starts strictly empty [] until fetched from API)
  const units = ref<Unit[]>([]);
  const rawShops = ref<ShopDTO[]>([]);
  const missions = ref<Mission[]>([]);
  const rawMissions = ref<MissionDTO[]>([]);
  const fuzzyRiskSettings = ref<FuzzyRiskSettings | null>(null);
  const inspectors = ref<InspectorMonitoringDTO[]>([]);
  const regionalAssignments = ref<RegionalNeighborhoodAssignmentDTO[]>([]);

  const auditLog = ref<AuditEntry[]>([]);
  const article27Matches = ref<Article27Match[]>([]);
  const graceUnits = ref<GracePeriodUnit[]>([]);
  const unsealLetters = ref<UnsealLetter[]>([]);
  const smsLogs = ref<SmsLogEntry[]>([]);
  const inspectorWarnings = ref<InspectorWarningReportItem[]>([]);

  const loadingUnits = ref(false);
  const loadingMissions = ref(false);
  const loadingInspectors = ref(false);
  const loadingRegional = ref(false);
  const saving = ref(false);
  const fetchError = ref<string | null>(null);

  let unitsAbortController: AbortController | null = null;
  let missionsAbortController: AbortController | null = null;
  let pagedMissionsAbortController: AbortController | null = null;
  let inspectorsAbortController: AbortController | null = null;
  let regionalAbortController: AbortController | null = null;

  const missionStats = computed(() => {
    const total = missions.value.length;
    const active = missions.value.filter((m) => m.status === 'active').length;
    const pending = missions.value.filter((m) => m.status === 'pending_approval').length;
    const done = missions.value.filter((m) => m.status === 'done').length;
    return { total, active, pending, done };
  });

  function getPersianNow(): string {
    return formatPersianDateTime();
  }

  async function fetchFuzzyRiskSettings(force = false): Promise<FuzzyRiskSettings | null> {
    if (!force && fuzzyRiskSettings.value) {
      return fuzzyRiskSettings.value;
    }
    try {
      const settings = await shopsApi.getRiskSettings();
      fuzzyRiskSettings.value = settings;
      if (rawShops.value.length > 0) {
        units.value = rawShops.value.map((s) => mapShopDtoToUnit(s, settings));
      }
      return settings;
    } catch {
      return fuzzyRiskSettings.value;
    }
  }

  async function fetchUnits(params?: FetchShopsParams): Promise<Unit[]> {
    if (unitsAbortController) unitsAbortController.abort();
    unitsAbortController = new AbortController();
    loadingUnits.value = true;
    fetchError.value = null;

    try {
      const list = await shopsApi.getAll(params, unitsAbortController.signal);
      rawShops.value = list;
      units.value = list.map((s) => mapShopDtoToUnit(s, fuzzyRiskSettings.value));
      return units.value;
    } catch (err) {
      if (axios.isCancel(err)) return units.value;
      fetchError.value = extractApiErrorMessage(err, 'خطا در دریافت لیست واحدهای صنفی از سرور');
      return units.value;
    } finally {
      loadingUnits.value = false;
    }
  }

  const pagedShopUnits = ref<Unit[]>([]);
  const pagedMissions = ref<Mission[]>([]);
  const loadingPagedShops = ref(false);
  const pagedShopsMeta = ref<Omit<PagedShopsResponseDTO, 'items'>>({
    totalCount: 0,
    page: 1,
    pageSize: 20,
    totalPages: 1,
  });
  let shopsAbortController: AbortController | null = null;

  async function fetchPagedShops(params?: FetchPagedShopsParams): Promise<Unit[]> {
    if (shopsAbortController) shopsAbortController.abort();
    shopsAbortController = new AbortController();
    loadingPagedShops.value = true;
    try {
      const res = await shopsApi.getPaged(params, shopsAbortController.signal);
      pagedShopUnits.value = (res.items || []).map((dto) =>
        mapShopDtoToUnit(dto, fuzzyRiskSettings.value),
      );
      pagedShopsMeta.value = {
        totalCount: res.totalCount ?? 0,
        page: res.page ?? 1,
        pageSize: res.pageSize ?? 20,
        totalPages: res.totalPages ?? 1,
      };
      return pagedShopUnits.value;
    } catch (err) {
      if (axios.isCancel(err)) return pagedShopUnits.value;
      fetchError.value = extractApiErrorMessage(err, 'خطا در دریافت لیست واحدهای صنفی از سرور');
      return pagedShopUnits.value;
    } finally {
      loadingPagedShops.value = false;
    }
  }

  const pagedMissionsMeta = ref<Omit<PagedMissionsResponseDTO, 'items'>>({
    totalCount: 0,
    page: 1,
    pageSize: 20,
    totalPages: 1,
    stats: { total: 0, warnings: 0, seal: 0, resolved: 0 },
    availableUnions: [],
    availableInspectors: [],
    availableRegions: [],
    searchEngineUsed: false,
  });

  async function fetchPagedMissions(params?: FetchPagedMissionsParams): Promise<Mission[]> {
    if (pagedMissionsAbortController) pagedMissionsAbortController.abort();
    pagedMissionsAbortController = new AbortController();
    loadingMissions.value = true;
    fetchError.value = null;

    try {
      const res = await missionsApi.getPaged(params, pagedMissionsAbortController.signal);
      pagedMissions.value = (res.items || []).map(mapMissionDtoToMission);
      pagedMissionsMeta.value = {
        totalCount: res.totalCount ?? 0,
        page: res.page ?? 1,
        pageSize: res.pageSize ?? 20,
        totalPages: res.totalPages ?? 1,
        stats: res.stats ?? { total: 0, warnings: 0, seal: 0, resolved: 0 },
        availableUnions: res.availableUnions ?? [],
        availableInspectors: res.availableInspectors ?? [],
        availableRegions: res.availableRegions ?? [],
        searchEngineUsed: Boolean(res.searchEngineUsed),
      };
      return pagedMissions.value;
    } catch (err) {
      if (axios.isCancel(err)) return pagedMissions.value;
      fetchError.value = extractApiErrorMessage(err, 'خطا در دریافت لیست ماموریت‌ها از سرور');
      return pagedMissions.value;
    } finally {
      loadingMissions.value = false;
    }
  }

  async function fetchMissions(params?: FetchMissionsParams): Promise<Mission[]> {
    if (missionsAbortController) missionsAbortController.abort();
    missionsAbortController = new AbortController();
    loadingMissions.value = true;
    fetchError.value = null;

    try {
      const list = await missionsApi.getAll(params, missionsAbortController.signal);
      rawMissions.value = list;
      missions.value = list.map(mapMissionDtoToMission);
      return missions.value;
    } catch (err) {
      if (axios.isCancel(err)) return missions.value;
      fetchError.value = extractApiErrorMessage(err, 'خطا در دریافت لیست ماموریت‌ها از سرور');
      return missions.value;
    } finally {
      loadingMissions.value = false;
    }
  }

  async function fetchInspectors(params?: FetchInspectorsParams): Promise<InspectorMonitoringDTO[]> {
    if (inspectorsAbortController) inspectorsAbortController.abort();
    inspectorsAbortController = new AbortController();
    loadingInspectors.value = true;
    fetchError.value = null;

    try {
      const queryParams = params
        ? ({
            ...(params.unionId ? { unionId: params.unionId } : {}),
            ...(params.search ? { search: params.search } : {}),
            ...(typeof params.activeOnly === 'boolean'
              ? { activeOnly: params.activeOnly, onlyActive: params.activeOnly }
              : {}),
          } as FetchInspectorsParams)
        : undefined;
      const list = await inspectorsApi.getAll(queryParams, inspectorsAbortController.signal);
      inspectors.value = list;
      return list;
    } catch (err) {
      if (axios.isCancel(err)) return inspectors.value;
      fetchError.value = extractApiErrorMessage(err, 'خطا در دریافت لیست ماموران از سرور');
      return inspectors.value;
    } finally {
      loadingInspectors.value = false;
    }
  }

  async function fetchRegionalAssignments(params?: {
    fromDatePersian?: string | null | undefined;
    toDatePersian?: string | null | undefined;
  }): Promise<RegionalNeighborhoodAssignmentDTO[]> {
    if (regionalAbortController) regionalAbortController.abort();
    regionalAbortController = new AbortController();
    loadingRegional.value = true;
    fetchError.value = null;

    try {
      const list = await missionsApi.getRegionalAssignments(params, regionalAbortController.signal);
      regionalAssignments.value = list;
      return list;
    } catch (err) {
      if (axios.isCancel(err)) return regionalAssignments.value;
      fetchError.value = extractApiErrorMessage(err, 'خطا در دریافت تخصیص‌های منطقه‌ای از سرور');
      return regionalAssignments.value;
    } finally {
      loadingRegional.value = false;
    }
  }

  async function fetchAll(params?: FetchMissionsParams): Promise<void> {
    await Promise.all([fetchFuzzyRiskSettings(), fetchUnits(), fetchMissions(params), fetchInspectors()]);
  }

  async function createShopAsync(payload: CreateShopPayload): Promise<Unit> {
    saving.value = true;
    try {
      const created = await shopsApi.create(payload);
      rawShops.value = [created, ...rawShops.value];
      const mapped = mapShopDtoToUnit(created, fuzzyRiskSettings.value);
      units.value = [mapped, ...units.value];
      return mapped;
    } catch (err) {
      throw new Error(extractApiErrorMessage(err, 'خطا در ثبت واحد صنفی'));
    } finally {
      saving.value = false;
    }
  }

  async function updateShopAsync(id: string, payload: UpdateShopPayload): Promise<Unit> {
    saving.value = true;
    try {
      const updated = await shopsApi.update(id, payload);
      rawShops.value = rawShops.value.map((s) => (s.id === updated.id ? updated : s));
      const mapped = mapShopDtoToUnit(updated, fuzzyRiskSettings.value);
      units.value = units.value.map((u) => (u.backendId === updated.id ? mapped : u));
      return mapped;
    } catch (err) {
      throw new Error(extractApiErrorMessage(err, 'خطا در ویرایش واحد صنفی'));
    } finally {
      saving.value = false;
    }
  }

  async function deleteShopAsync(id: string, deletedBy = 'مدیر سیستم'): Promise<void> {
    saving.value = true;
    try {
      await shopsApi.delete(id);
      const existing = units.value.find((u) => u.backendId === id || String(u.id) === id);
      rawShops.value = rawShops.value.filter((s) => s.id !== id);
      units.value = units.value.filter((u) => u.backendId !== id && String(u.id) !== id);
      addAudit(
        deletedBy,
        'حذف واحد صنفی',
        existing ? `واحد ${existing.name} (${id})` : `شناسه ${id}`,
      );
    } catch (err) {
      throw new Error(extractApiErrorMessage(err, 'خطا در حذف واحد صنفی'));
    } finally {
      saving.value = false;
    }
  }

  async function assignRegionalAsync(payload: AssignRegionalNeighborhoodPayload): Promise<Mission> {
    saving.value = true;
    try {
      const created = await missionsApi.assignRegional(payload);
      rawMissions.value = [created, ...rawMissions.value];
      const mapped = mapMissionDtoToMission(created);
      missions.value = [mapped, ...missions.value];
      return mapped;
    } catch (err) {
      throw new Error(extractApiErrorMessage(err, 'خطا در ثبت تخصیص سرکشی منطقه‌ای'));
    } finally {
      saving.value = false;
    }
  }

  async function deleteMissionAsync(missionId: string, user?: string): Promise<void> {
    saving.value = true;
    try {
      if (isGuid(missionId)) {
        await missionsApi.deleteMission(missionId);
      }
      const target = missions.value.find((m) => m.backendId === missionId || String(m.id) === missionId);

      missions.value = missions.value.filter(
        (m) => m.backendId !== missionId && String(m.id) !== missionId,
      );
      rawMissions.value = rawMissions.value.filter((m) => m.id !== missionId);

      addAudit(
        user || 'مدیر سیستم',
        'حذف رکورد ماموریت',
        `ماموریت ${target?.targetUnit || missionId} به صورت کامل حذف شد`,
      );
    } finally {
      saving.value = false;
    }
  }

  async function createFieldInspectionAsync(
    payload: CreateFieldInspectionPayload & { inspectorBaseProfileId?: string | undefined; title?: string | undefined },
  ): Promise<Mission> {
    saving.value = true;
    try {
      const created = await missionsApi.createFieldInspection(payload as CreateFieldInspectionPayload);
      rawMissions.value = [created, ...rawMissions.value];
      const mapped = mapMissionDtoToMission(created);
      missions.value = [mapped, ...missions.value];
      await fetchUnits();
      return mapped;
    } catch (err) {
      throw new Error(extractApiErrorMessage(err, 'خطا در ثبت سرکشی میدانی'));
    } finally {
      saving.value = false;
    }
  }

  async function addMissionTraceAsync(
    missionId: string,
    missionStatus: string,
    desc?: string,
    riskPatch?: {
      hasLicense?: boolean | undefined;
      simbaTrackingCode?: string | undefined;
      hasNonCooperation?: boolean | undefined;
      hasNoSignboard?: boolean | undefined;
      isWarningExpired?: boolean | undefined;
    },
  ): Promise<Mission> {
    saving.value = true;
    try {
      const updated = await missionsApi.addTrace(missionId, {
        missionId,
        missionStatus,
        desc,
        ...(riskPatch ?? {}),
      });
      rawMissions.value = rawMissions.value.map((m) => (m.id === updated.id ? updated : m));
      const mapped = mapMissionDtoToMission(updated);
      missions.value = missions.value.map((m) => (m.backendId === updated.id ? mapped : m));
      await fetchUnits();
      return mapped;
    } catch (err) {
      throw new Error(extractApiErrorMessage(err, 'خطا در ثبت مرحله جدید ماموریت'));
    } finally {
      saving.value = false;
    }
  }

  async function assignFollowupBatchAsync(
    payload: AssignFollowupBatchPayload,
  ): Promise<Mission[]> {
    saving.value = true;
    try {
      const createdDtos = await missionsApi.assignFollowupBatch(payload);
      rawMissions.value = [...createdDtos, ...rawMissions.value];
      const mappedList = createdDtos.map(mapMissionDtoToMission);
      missions.value = [...mappedList, ...missions.value];
      await fetchUnits();
      return mappedList;
    } catch (err) {
      throw new Error(extractApiErrorMessage(err, 'خطا در تخصیص گروهی ماموریت'));
    } finally {
      saving.value = false;
    }
  }

  async function updateFollowupAssignmentAsync(
    missionId: string,
    payload: UpdateFollowupAssignmentPayload,
  ): Promise<Mission> {
    saving.value = true;
    try {
      const updatedDto = await missionsApi.updateFollowupAssignment(missionId, payload);
      rawMissions.value = rawMissions.value.map((m) => (m.id === updatedDto.id ? updatedDto : m));
      const mapped = mapMissionDtoToMission(updatedDto);
      missions.value = missions.value.map((m) => (m.backendId === updatedDto.id ? mapped : m));
      await fetchUnits();
      return mapped;
    } catch (err) {
      throw new Error(extractApiErrorMessage(err, 'خطا در ویرایش تخصیص ماموریت پیگیری'));
    } finally {
      saving.value = false;
    }
  }

  async function resolveMissionAsync(
    missionId: string,
    payload: ResolveMissionPayload,
  ): Promise<Mission> {
    saving.value = true;
    try {
      const updated = await missionsApi.resolveMission(missionId, payload);
      rawMissions.value = rawMissions.value.map((m) => (m.id === updated.id ? updated : m));
      const mapped = mapMissionDtoToMission(updated);
      missions.value = missions.value.map((m) => (m.backendId === updated.id ? mapped : m));
      await fetchUnits();
      return mapped;
    } catch (err) {
      throw new Error(extractApiErrorMessage(err, 'خطا در ثبت حل‌وفصل و پرداخت جریمه'));
    } finally {
      saving.value = false;
    }
  }

  async function markMissionAsErrorAsync(
    missionId: string,
    reason?: string,
    user?: string,
  ): Promise<void> {
    saving.value = true;
    try {
      if (isGuid(missionId)) {
        await missionsApi.markAsError(missionId, reason);
      }
      const target = missions.value.find((m) => m.backendId === missionId || String(m.id) === missionId);
      const missionNumericId = target?.id;
      const targetShopId = target?.shopId;

      // Remove from missions arrays
      missions.value = missions.value.filter(
        (m) => m.backendId !== missionId && String(m.id) !== missionId,
      );
      rawMissions.value = rawMissions.value.filter((m) => m.id !== missionId);

      // If unit was linked to this mission, check if other missions exist; if not, remove or hide unit
      if (targetShopId) {
        const hasOtherMissions = missions.value.some((m) => m.shopId === targetShopId);
        if (!hasOtherMissions) {
          units.value = units.value.filter((u) => u.backendId !== targetShopId);
          rawShops.value = rawShops.value.filter((s) => s.id !== targetShopId);
        }
      }

      addAudit(
        user || 'کاربر سیستم',
        'ثبت خطای انسانی و عدم نمایش پرونده',
        `کد مأموریت: ${missionNumericId ? fa(missionNumericId) : missionId}${reason ? ` · دلیل: ${reason}` : ''}`,
      );
    } catch (err) {
      throw new Error(extractApiErrorMessage(err, 'خطا در ثبت عدم نمایش پرونده به عنوان خطای انسانی'));
    } finally {
      saving.value = false;
    }
  }

  function syncShopTraceToMission(unitId: number, missionStatus: string, desc: string): void {
    const unit = units.value.find((u) => u.id === unitId);
    if (!unit?.backendId) return;
    const relatedMission = missions.value.find((m) => m.shopId === unit.backendId && isGuid(m.backendId));
    if (relatedMission?.backendId) {
      void addMissionTraceAsync(relatedMission.backendId, missionStatus, desc).catch(() => undefined);
    }
  }

  function addMission(payload: Omit<Mission, 'id'>, user: string): Mission {
    const newId = missions.value.length > 0 ? Math.max(...missions.value.map((m) => m.id)) + 1 : 1;
    const mission: Mission = {
      id: newId,
      ...payload,
    };
    missions.value.unshift(mission);
    addAudit(user, `تخصیص ماموریت جدید (کد ${newId})`, `بازرس ${payload.inspector} · ${payload.place}`);
    return mission;
  }

  function assignInspectionMission(
    payload: {
      targetUnit: string;
      operatorName?: string | undefined;
      union: string;
      place: string;
      region: string;
      inspector: string;
      type: string;
      priority: 'normal' | 'high' | 'urgent';
      time: string;
      notes?: string | undefined;
      inspectorBaseProfileId?: string | undefined;
      unionId?: string | undefined;
      shopId?: string | undefined;
      neighborhoodConstantId?: string | undefined;
      municipalDistrictConstantId?: string | undefined;
      priorityConstantId?: string | undefined;
    },
    user: string,
  ): Mission {
    const mission = addMission(
      {
        inspector: payload.inspector,
        inspectorBaseProfileId: payload.inspectorBaseProfileId,
        region: payload.region,
        place: payload.place,
        status: 'active',
        x: 0,
        y: 0,
        time: payload.time || formatPersianTime(),
        date: formatPersianDate(),
        type: payload.type || 'بازرسی نوبتی و تطبیق پروانه (ماده ۲۷)',
        priority: payload.priority,
        targetUnit: payload.targetUnit,
        operatorName: payload.operatorName,
        union: payload.union,
        unionId: payload.unionId,
        shopId: payload.shopId,
        neighborhoodConstantId: payload.neighborhoodConstantId,
        municipalDistrictConstantId: payload.municipalDistrictConstantId,
        priorityConstantId: payload.priorityConstantId,
        notes: payload.notes || 'سرکشی دوره‌ای و بررسی پروانه کسب و رعایت نرخ‌نامه مصوب.',
      },
      user,
    );

    if (
      isGuid(payload.inspectorBaseProfileId) &&
      isGuid(payload.unionId) &&
      isGuid(payload.neighborhoodConstantId) &&
      isGuid(payload.municipalDistrictConstantId) &&
      isGuid(payload.priorityConstantId)
    ) {
      void missionsApi
        .createFieldInspection({
          inspectorBaseProfileId: payload.inspectorBaseProfileId,
          unionId: payload.unionId,
          shopId: isGuid(payload.shopId) ? payload.shopId : undefined,
          neighborhoodConstantId: payload.neighborhoodConstantId,
          municipalDistrictConstantId: payload.municipalDistrictConstantId,
          priorityConstantId: payload.priorityConstantId,
          title: payload.type,
          desc: payload.notes,
        })
        .then((created: MissionDTO) => {
          const mapped = mapMissionDtoToMission(created);
          missions.value = missions.value.map((item) => (item.id === mission.id ? mapped : item));
        })
        .catch(() => undefined);
    }

    addAudit(user, `تخصیص بازرسی واحد صنفی (${payload.targetUnit}) به ${payload.inspector}`, payload.union);
    return mission;
  }

  function assignRegionalMission(input: RegionalAssignmentInput, user: string): Mission {
    const regionText = input.regions.length > 0 ? input.regions.join('، ') : 'اهواز';
    const placeText =
      input.neighborhoods.length > 0
        ? input.neighborhoods.join('، ')
        : `کلیه محلات ${regionText}`;
    const unionText =
      input.unionName === 'all' || !input.unionName ? 'اتاق اصناف (عمومی)' : input.unionName;
    const targetText =
      input.unionName === 'all' || !input.unionName
        ? `سرکشی صنوف مختلف (${regionText})`
        : `واحدهای صنفی ${input.unionName}`;

    const startDate = input.startDate || input.date || formatPersianDate();
    const endDate = input.endDate || startDate;

    const mission = addMission(
      {
        inspector: input.inspectorName || 'بازرس مسئول',
        region: regionText,
        place: placeText,
        status: 'active',
        x: 0,
        y: 0,
        time: input.time || '',
        date: startDate,
        startDate,
        endDate,
        type: input.inspectionScope || 'سرکشی میدانی و بازرسی منطقه‌ای',
        priority: input.priority || 'normal',
        targetUnit: targetText,
        operatorName: 'متصدیان صنفی منطقه',
        union: unionText,
        notes: `[بازه: ${startDate} تا ${endDate}] ${
          input.notes || `اعزام بازرس جهت گشت منطقه‌ای و ثبت سرکشی جدید در ${regionText}`
        }`,
      },
      user,
    );

    addAudit(user, `تخصیص سرکشی منطقه‌ای به ${input.inspectorName}`, `${regionText} · ${placeText}`);
    return mission;
  }

  function assignFollowupBatch(input: FollowupBatchAssignmentInput, user: string): Mission[] {
    const createdMissions: Mission[] = [];
    const typeLabel =
      input.actionType === 'warning_72h'
        ? 'ابلاغ و پیگیری اخطار ۷۲ ساعته'
        : 'اجرای دستور پلمپ انتظامی';

    input.targetUnitIds.forEach((uId) => {
      const u = units.value.find((item) => item.id === uId);
      if (!u) return;

      const m = addMission(
        {
          inspector: input.inspectorName,
          region: u.region,
          place: u.neighborhoodName || u.address.split('،')[0]?.trim() || u.region,
          status: 'active',
          x: u.latitude ?? 0,
          y: u.longitude ?? 0,
          latitude: u.latitude ?? null,
          longitude: u.longitude ?? null,
          time: input.time || formatPersianTime(),
          date: input.date || formatPersianDate(),
          type: typeLabel,
          priority: input.priority || 'high',
          shopId: u.backendId,
          targetUnit: u.name,
          operatorName: u.operator,
          union: u.union,
          unionId: u.unionId,
          neighborhoodConstantId: u.neighborhoodConstantId,
          municipalDistrictConstantId: u.municipalDistrictConstantId,
          notes: `${input.notes ? input.notes + ' | ' : ''}واحد: ${u.name} (متصدی: ${u.operator})${input.orderNo ? ' | دستور: ' + input.orderNo : ''}`,
        },
        user,
      );
      createdMissions.push(m);
    });

    const targetShopIds = input.targetUnitIds
      .map((uId) => units.value.find((item) => item.id === uId)?.backendId)
      .filter((id): id is string => isGuid(id));

    const inspector = inspectors.value.find(
      (i) =>
        (input.inspectorBaseProfileId &&
          (i.inspectorId === input.inspectorBaseProfileId || i.baseProfileId === input.inspectorBaseProfileId)) ||
        i.fullName === input.inspectorName,
    );
    const resolvedProfileId = input.inspectorBaseProfileId || inspector?.baseProfileId || inspector?.inspectorId;

    if (isGuid(resolvedProfileId) && targetShopIds.length > 0) {
      void assignFollowupBatchAsync({
        inspectorBaseProfileId: resolvedProfileId,
        actionType: input.actionType,
        shopIds: targetShopIds,
        missionDatePersian: input.date,
        orderNo: input.orderNo,
        notes: input.notes,
      }).catch(() => undefined);
    }

    addAudit(
      user,
      `تخصیص گروهی ${typeLabel} به ${input.inspectorName}`,
      `${createdMissions.length} واحد صنفی انتخاب‌شده`,
    );
    return createdMissions;
  }

  function submitMissionReport(missionId: number, report: MissionCompletionReport, user: string): void {
    const m = missions.value.find((item) => item.id === missionId);
    if (!m) return;

    m.status = 'pending_approval';
    m.completionReport = report;

    if (isGuid(m.backendId)) {
      void addMissionTraceAsync(m.backendId, 'completed', `${report.subject} — ${report.findings}`).catch(
        () => undefined,
      );
    }

    addAudit(user, `ثبت گزارش پایان ماموریت ${missionId} و ارسال به اتحادیه`, `نامه ${report.letterNumber}`);
  }

  function approveMissionReport(missionId: number, user: string): void {
    const m = missions.value.find((item) => item.id === missionId);
    if (!m) return;

    const nowStr = getPersianNow();
    m.status = 'done';
    if (m.completionReport) {
      m.completionReport = {
        ...m.completionReport,
        approvedBy: user,
        approvedAt: nowStr,
      };
    }

    if (isGuid(m.backendId)) {
      void addMissionTraceAsync(m.backendId, 'completed', `تایید نهایی توسط ${user}`).catch(() => undefined);
    }

    addAudit(user, `تایید پایان ماموریت کد ${missionId} توسط اتحادیه و اعلان به اتاق اصناف`, m.targetUnit || m.place);
  }

  function toggleMissionStatus(id: number, user: string): void {
    const m = missions.value.find((item) => item.id === id);
    if (!m) return;
    m.status = m.status === 'done' ? 'active' : 'done';
    const statusLabel = m.status === 'done' ? 'تکمیل ماموریت بازرسی' : 'فعال‌سازی مجدد ماموریت';

    if (isGuid(m.backendId)) {
      const nextTrace = m.status === 'done' ? 'completed' : 'field_inspection';
      void addMissionTraceAsync(m.backendId, nextTrace, statusLabel).catch(() => undefined);
    }

    addAudit(user, statusLabel, `ماموریت کد ${id} (${m.place})`);
  }

  function updateUnit(id: number, patch: Partial<Unit>): void {
    units.value = units.value.map((u) => (u.id === id ? { ...u, ...patch } : u));
  }

  function addAudit(user: string, action: string, target: string): void {
    auditLog.value.unshift({
      t: getPersianNow(),
      user,
      action,
      target,
      ip: '—',
    });
  }

  function addSms(
    recipientMobile: string,
    recipientName: string,
    unitName: string,
    templateType: SmsLogEntry['templateType'],
    messageSnippet: string,
    gateway: 'Magfa' | 'Kavenegar' = 'Magfa',
  ): void {
    const newSms: SmsLogEntry = {
      id: `SMS-${Date.now().toString().slice(-5)}`,
      recipientMobile,
      recipientName,
      unitName,
      templateType,
      messageSnippet,
      sendTime: getPersianNow(),
      gateway,
      deliveryStatus: 'delivered',
    };
    smsLogs.value.unshift(newSms);
  }

  function updateArticle27Status(id: number, status: Article27Status, user: string): void {
    const item = article27Matches.value.find((m) => m.id === id);
    if (!item) return;
    item.status = status;
    const actionLabel =
      status === 'verified'
        ? 'تأیید تطبیق ماده ۲۷'
        : status === 'investigate'
          ? 'ارجاع به بررسی میدانی'
          : 'رد تطبیق ماده ۲۷';
    addAudit(user, actionLabel, `اخطار ${item.warningId} (${item.unitName})`);

    if (status === 'verified') {
      updateUnit(item.warningId, { status: 'licensed' });
    } else if (status === 'rejected') {
      updateUnit(item.warningId, { status: 'readySeal' });
    }
  }

  function extendGrace(id: number, extraDays: number, user: string): void {
    const item = graceUnits.value.find((g) => g.id === id);
    if (!item) return;
    item.graceDays += extraDays;
    item.daysRemaining += extraDays;
    item.status = 'extended';
    addAudit(user, `تمدید امهال به مدت ${extraDays} روز`, `واحد ${item.unitId} (${item.unitName})`);
  }

  function sendGraceSms(id: number, user: string): void {
    const item = graceUnits.value.find((g) => g.id === id);
    if (!item) return;
    item.smsNotified = true;
    addSms(
      item.mobile,
      item.operator,
      item.unitName,
      'grace_notice',
      `متصدی گرامی، مهلت قانونی پرونده امهال واحد صنفی ${item.unitName} در حال اتمام است.`,
    );
    addAudit(user, 'ارسال پیامک تذکر امهال', `موبایل ${item.mobile}`);
  }

  function referToSeal(id: number, user: string): void {
    const item = graceUnits.value.find((g) => g.id === id);
    if (!item) return;
    item.daysRemaining = 0;
    item.status = 'expired';
    updateUnit(item.unitId, { status: 'readySeal' });
    addAudit(user, 'ارجاع امهال منقضی‌شده به پلمپ', `واحد ${item.unitId} (${item.unitName})`);
  }

  function issueUnsealLetter(letter: UnsealLetter, user: string): void {
    unsealLetters.value.unshift(letter);
    updateUnit(letter.unitId, { status: 'licensed' });
    syncShopTraceToMission(letter.unitId, 'unsealed', `صدور نامه فک پلمپ ${letter.letterNumber}`);
    addAudit(user, `صدور نامه فک پلمپ ${letter.letterNumber}`, `واحد ${letter.unitId} (${letter.unitName})`);
  }

  function escalateToAmaken(unitId: number, inspector: string, user: string): void {
    const u = units.value.find((item) => item.id === unitId);
    if (!u) return;
    u.status = 'warning_2';
    u.warning2Date = getPersianNow();
    syncShopTraceToMission(unitId, 'amaken_secondary', `ارجاع به اداره اماکن (بازرس: ${inspector})`);
    addSms(
      u.mobile,
      u.operator,
      u.name,
      'warning',
      `اخطار ثانویه و نهایی؛ متصدی واحد صنفی ${u.name}؛ نظر به انقضای مهلت ۳ روزه، پرونده در نوبت پلمپ قرار گرفت.`,
    );
    addAudit(user, `ارجاع به اداره اماکن و صدور اخطار ثانویه (بازرس: ${inspector})`, `واحد ${u.id} (${u.name})`);
  }

  function editOperatorWithAudit(unitId: number, fields: OperatorFiveFields, user: string): OperatorAuditLog {
    const u = units.value.find((item) => item.id === unitId);
    if (!u) {
      throw new Error('واحد صنفی یافت نشد');
    }

    const diffParts: string[] = [];
    const newFullName = `${fields.firstName.trim()} ${fields.lastName.trim()}`.trim();
    const oldFullName = u.operator;

    if (newFullName && newFullName !== oldFullName) {
      diffParts.push(`نام و نام خانوادگی از «${oldFullName}» به «${newFullName}» تغییر یافت.`);
    }
    if (fields.nationalId && fields.nationalId !== u.nationalId) {
      diffParts.push(`کد ملی از «${u.nationalId}» به «${fields.nationalId}» تغییر یافت.`);
    }
    const oldMobile = u.mobile;
    const mobileChanged = Boolean(fields.mobile && fields.mobile !== oldMobile);
    if (mobileChanged) {
      diffParts.push(`شماره موبایل از «${oldMobile}» به «${fields.mobile}» تغییر یافت.`);
    }
    if (fields.birthDate && fields.birthDate !== u.birthDate) {
      diffParts.push(`تاریخ تولد به «${fields.birthDate}» به‌روزرسانی شد.`);
    }

    const logEntry: OperatorAuditLog = {
      timestamp: getPersianNow(),
      operatorName: newFullName || oldFullName,
      diffText: diffParts.length > 0 ? diffParts.join('\n') : 'مشخصات متصدی بررسی و بدون تغییر تایید شد.',
      modifiedBy: user,
    };

    if (newFullName) u.operator = newFullName;
    if (fields.firstName.trim()) u.operatorFirstName = fields.firstName.trim();
    if (fields.lastName.trim()) u.operatorLastName = fields.lastName.trim();
    if (fields.nationalId) u.nationalId = fields.nationalId;
    if (fields.mobile) u.mobile = fields.mobile;
    if (fields.birthDate) u.birthDate = fields.birthDate;

    if (!u.auditTrail) u.auditTrail = [];
    u.auditTrail.unshift(logEntry);

    if (isGuid(u.backendId) && isGuid(u.unionId) && typeof u.latitude === 'number' && typeof u.longitude === 'number') {
      void shopsApi
        .update(u.backendId, {
          id: u.backendId,
          unionId: u.unionId,
          businessUnitName: u.name,
          operatorFirstName: u.operatorFirstName || fields.firstName.trim(),
          operatorLastName: u.operatorLastName || fields.lastName.trim(),
          operatorNationalCode: u.nationalId || undefined,
          operatorBirthDate: parseJalaliToIso(u.birthDate) || undefined,
          operatorPhoneNumber: u.mobile || undefined,
          businessUnitAddress: u.address || undefined,
          latitude: u.latitude,
          longitude: u.longitude,
          neighborhoodConstantId: u.neighborhoodConstantId,
          municipalDistrictConstantId: u.municipalDistrictConstantId,
          inspectionReasonConstantId: u.inspectionReasonConstantId,
          currentStatus: u.status,
          hasLicense: !u.risk.noLicense,
          simbaTrackingCode: u.simbaTrackingCode,
          hasNonCooperation: u.risk.nonCooperation,
          hasNoSignboard: u.risk.noSign,
          isWarningExpired: u.risk.warningExpired,
        })
        .catch(() => undefined);
    }

    if (mobileChanged) {
      addSms(
        u.mobile,
        u.operator,
        u.name,
        'warning',
        `متصدی محترم ${u.operator}؛ مشخصات شما در سامانه بازرسی اصناف به‌روزرسانی شد.`,
      );
    }

    addAudit(user, 'ویرایش مشخصات متصدی (۵ قلم داده)', `واحد ${u.id} (${u.name})`);
    return logEntry;
  }

  function requestSealByUnion(unitId: number, user: string): void {
    const u = units.value.find((item) => item.id === unitId);
    if (!u) return;
    u.status = 'seal_requested';
    u.sealRequestedDate = getPersianNow();
    syncShopTraceToMission(unitId, 'seal_requested', 'درخواست پلمپ توسط اتحادیه');
    addAudit(user, 'صدور نامه درخواست پلمپ توسط اتحادیه و ارسال به اتاق اصناف', `واحد ${u.id} (${u.name})`);
  }

  function issueChamberSealOrder(unitId: number, sealOrderNo: string, user: string): void {
    const u = units.value.find((item) => item.id === unitId);
    if (!u) return;
    u.status = 'seal_ordered';
    u.sealOrderNo = sealOrderNo;
    u.sealOrderDate = getPersianNow();
    syncShopTraceToMission(unitId, 'seal_ordered', `صدور دستور پلمپ ${sealOrderNo}`);
    addSms(
      u.mobile,
      u.operator,
      u.name,
      'warning',
      `دستور رسمی پلمپ واحد صنفی ${u.name} صادر گردید. شناسه ارجاع: ${sealOrderNo}`,
    );
    addAudit(user, `صدور رسمی دستور پلمپ و ابلاغ به اماکن (نامه ${sealOrderNo})`, `واحد ${u.id} (${u.name})`);
  }

  function executeFieldSeal(unitId: number, reportNo: string, inspector: string): void {
    const u = units.value.find((item) => item.id === unitId);
    if (!u) return;
    u.status = 'sealed';
    u.amakenReportNo = reportNo;
    u.sealExecutionDate = getPersianNow();
    syncShopTraceToMission(unitId, 'sealed', `اجرای حکم پلمپ با صورتمجلس ${reportNo}`);
    addSms(
      u.mobile,
      u.operator,
      u.name,
      'warning',
      `حکم پلمپ واحد صنفی ${u.name} با صورتمجلس شماره ${reportNo} در محل اجرا گردید.`,
    );
    addAudit(inspector, `اجرای میدانی حکم پلمپ اماکن (صورتمجلس ${reportNo})`, `واحد ${u.id} (${u.name})`);
  }

  function submitUnionDismissalDraft(
    unitId: number,
    resolutionType: 'dismissal' | 'unseal',
    feeTrackingCode: string,
    graceEndDate: string,
    user: string,
  ): void {
    const u = units.value.find((item) => item.id === unitId);
    if (!u) return;
    u.status = resolutionType === 'dismissal' ? 'dismissed' : 'unsealed';
    if (resolutionType === 'dismissal' && !u.dismissalDuration) {
      u.dismissalDuration = '2m';
    }
    u.resolutionType = resolutionType;
    u.fineTrackingCode = feeTrackingCode;
    u.graceEndDate = graceEndDate;

    if (u.backendId) {
      const relatedMission = missions.value.find((m) => m.shopId === u.backendId && isGuid(m.backendId));
      if (relatedMission?.backendId) {
        void resolveMissionAsync(relatedMission.backendId, {
          resolutionType,
          paymentCode: feeTrackingCode,
          graceEndDate,
          notes: `پیش‌نویس نامه توسط ${user}`,
        }).catch(() => undefined);
      }
    }

    addAudit(
      user,
      `صدور پیش‌نویس نامه ${resolutionType === 'dismissal' ? 'منع پیگیری' : 'فک پلمپ'} با شناسه پرداخت جریمه ${feeTrackingCode}`,
      `واحد ${u.id} (${u.name})`,
    );
  }

  function approveChamberResolution(
    unitId: number,
    resolutionType: 'dismissal' | 'unseal',
    letterNo: string,
    user: string,
  ): void {
    const u = units.value.find((item) => item.id === unitId);
    if (!u) return;
    const nextStatus = resolutionType === 'dismissal' ? 'dismissed' : 'unsealed';
    u.status = nextStatus;
    u.resolutionLetterNo = letterNo;
    u.resolutionDate = getPersianNow();

    if (u.backendId) {
      const relatedMission = missions.value.find((m) => m.shopId === u.backendId && isGuid(m.backendId));
      if (relatedMission?.backendId) {
        void resolveMissionAsync(relatedMission.backendId, {
          resolutionType,
          paymentCode: u.fineTrackingCode || `TX-${Date.now().toString().slice(-6)}`,
          resolutionLetterNo: letterNo,
          notes: `تایید نهایی و ممهور نمودن نامه توسط ${user}`,
        }).catch(() => undefined);
      }
    } else {
      syncShopTraceToMission(unitId, nextStatus, `تایید ${resolutionType === 'dismissal' ? 'منع پیگیری' : 'فک پلمپ'} (${letterNo})`);
    }

    addSms(
      u.mobile,
      u.operator,
      u.name,
      'unseal',
      `پرونده صنفی واحد ${u.name} به وضعیت ${resolutionType === 'dismissal' ? 'منع پیگیری' : 'فک پلمپ'} تغییر یافت. شناسه ابلاغ: ${letterNo}`,
    );
    addAudit(
      user,
      `تایید و ممهور نمودن نامه ${resolutionType === 'dismissal' ? 'منع پیگیری' : 'فک پلمپ'}`,
      `واحد ${u.id} (${u.name})`,
    );
  }

  function autoReconcileArticle27(nationalId: string, licenseNumber: string, user: string): number {
    let reconciledCount = 0;
    const nowStr = getPersianNow();

    units.value.forEach((u) => {
      if (
        u.nationalId === nationalId &&
        (u.status === 'warning_1' ||
          u.status === 'warning_2' ||
          u.status === 'seal_requested' ||
          u.status === 'seal_ordered' ||
          u.status === 'warning' ||
          u.status === 'readySeal')
      ) {
        u.status = 'dismissed';
        u.resolutionType = 'dismissal';
        u.resolutionLetterNo = `LIC-${licenseNumber}`;
        u.resolutionDate = nowStr;

        const auditDiff: OperatorAuditLog = {
          timestamp: nowStr,
          operatorName: u.operator,
          diffText: `تطبیق هوشمند ماده ۲۷: پروانه کسب رسمی به شماره ${licenseNumber} احراز گردید و پرونده خودکار به منع پیگیری منتقل شد.`,
          modifiedBy: 'موتور هوشمند تطبیق ماده ۲۷',
        };
        if (!u.auditTrail) u.auditTrail = [];
        u.auditTrail.unshift(auditDiff);
        syncShopTraceToMission(u.id, 'dismissed', `تطبیق ماده ۲۷ (${licenseNumber})`);
        reconciledCount++;
      }
    });

    if (reconciledCount > 0) {
      addAudit(user, `تطبیق خودکار ماده ۲۷ با شماره پروانه ${licenseNumber} (${reconciledCount} واحد)`, `کد ملی ${nationalId}`);
    }
    return reconciledCount;
  }

  function vacateUnit(unitId: number, notes: string, user = 'بازرس اتاق اصناف'): void {
    const u = units.value.find((item) => item.id === unitId);
    if (!u) return;
    u.status = 'vacated';
    const noteText = notes.trim() ? `تخلیه کامل واحد صنفی: ${notes.trim()}` : 'تخلیه کامل واحد صنفی از محل کسب احراز گردید.';
    u.notes = u.notes ? `${u.notes} | ${noteText}` : noteText;

    if (u.backendId && u.unionId) {
      void shopsApi
        .update(u.backendId, {
          unionId: u.unionId,
          businessUnitName: u.name,
          operatorFirstName: u.operatorFirstName || u.operator,
          operatorLastName: u.operatorLastName || '-',
          operatorNationalCode: u.nationalId || undefined,
          operatorPhoneNumber: u.mobile || undefined,
          businessUnitAddress: u.address || undefined,
          latitude: u.latitude ?? u.x,
          longitude: u.longitude ?? u.y,
          neighborhoodConstantId: u.neighborhoodConstantId,
          municipalDistrictConstantId: u.municipalDistrictConstantId,
          inspectionReasonConstantId: u.inspectionReasonConstantId,
          currentStatus: 'vacated',
        })
        .catch(() => undefined);
    }
    syncShopTraceToMission(unitId, 'vacated', noteText);
    addAudit(user, 'ثبت تخلیه واحد صنفی', `واحد ${u.id} (${u.name})`);
  }

  function registerUnitLicense(
    unitId: number,
    licenseNumber: string,
    licenseFileUrl: string,
    notes: string,
    user = 'کاربر سامانه',
  ): void {
    const u = units.value.find((item) => item.id === unitId);
    if (!u) return;
    u.status = 'licensed';
    u.hasLicense = true;
    u.licenseNumber = licenseNumber;
    u.licenseFileUrl = licenseFileUrl;
    u.risk.noLicense = false;
    const noteText = `دریافت پروانه کسب شماره ${licenseNumber}${notes.trim() ? ` — ${notes.trim()}` : ''}`;
    u.notes = u.notes ? `${u.notes} | ${noteText}` : noteText;

    if (u.backendId && u.unionId) {
      void shopsApi
        .update(u.backendId, {
          unionId: u.unionId,
          businessUnitName: u.name,
          operatorFirstName: u.operatorFirstName || u.operator,
          operatorLastName: u.operatorLastName || '-',
          operatorNationalCode: u.nationalId || undefined,
          operatorPhoneNumber: u.mobile || undefined,
          businessUnitAddress: u.address || undefined,
          latitude: u.latitude ?? u.x,
          longitude: u.longitude ?? u.y,
          neighborhoodConstantId: u.neighborhoodConstantId,
          municipalDistrictConstantId: u.municipalDistrictConstantId,
          inspectionReasonConstantId: u.inspectionReasonConstantId,
          currentStatus: 'licensed',
          hasLicense: true,
          licenseNumber,
          licenseFileUrl,
        })
        .catch(() => undefined);
    }
    syncShopTraceToMission(unitId, 'licensed', noteText);
    addAudit(user, `ثبت پروانه کسب (${licenseNumber}) و خروج از چرخه بازرسی ماده ۲۷`, `واحد ${u.id} (${u.name})`);
  }

  function registerFieldInspection(payload: {
    name: string;
    hasSign: boolean;
    operator: string;
    nationalId: string;
    mobile: string;
    birthDate?: string | undefined;
    union: string;
    unionId?: string | undefined;
    region: string;
    address: string;
    postalCode?: string | undefined;
    violation: string;
    warningNo: string;
    nonCooperation: boolean;
    hasLicense?: boolean | undefined;
    simbaComplaintsCount?: number | undefined;
    simbaTrackingCode?: string | undefined;
    isWarningExpired?: boolean | undefined;
    inspectionReasonConstantId?: string | undefined;
    notes?: string | undefined;
    inspector: string;
    inspectorBaseProfileId?: string | undefined;
    latitude?: number | undefined;
    longitude?: number | undefined;
    neighborhoodConstantId?: string | undefined;
    municipalDistrictConstantId?: string | undefined;
    x?: number | undefined;
    y?: number | undefined;
  }): Unit {
    const nextId = Math.max(...units.value.map((u) => u.id), 10000) + 1;
    const nowStr = getPersianNow();
    const cleanDate = formatPersianDate();
    const lat = payload.latitude ?? (typeof payload.x === 'number' && payload.x > 25 ? payload.x : undefined);
    const lng = payload.longitude ?? (typeof payload.y === 'number' && payload.y > 40 ? payload.y : undefined);
    const noLicense = payload.hasLicense !== undefined ? !payload.hasLicense : payload.violation.includes('پروانه');
    const noSign = !payload.hasSign || containsNoSignPhrase(payload.name, fuzzyRiskSettings.value);
    const warningExpired = Boolean(payload.isWarningExpired);
    const localEval = fuzzyRiskSettings.value
      ? evaluateFuzzyRisk(
          {
            noLicense,
            hasNonCooperation: payload.nonCooperation,
            hasNoSignboard: noSign,
            isWarningExpired: warningExpired,
          },
          fuzzyRiskSettings.value,
        )
      : undefined;

    const newUnit: Unit = {
      id: nextId,
      unionId: payload.unionId,
      name: payload.name.trim() || 'واحد صنفی فاقد تابلو',
      operator: payload.operator.trim(),
      nationalId: payload.nationalId.trim(),
      mobile: payload.mobile.trim(),
      birthDate: payload.birthDate,
      union: payload.union,
      region: payload.region,
      address: payload.address.trim(),
      violation: payload.violation,
      status: 'warning_1',
      warningNo: payload.warningNo.trim() || `۱۴۰۵-ب-${nextId}`,
      date: cleanDate,
      warning1Date: cleanDate,
      distance: 0,
      x: lat ?? 0,
      y: lng ?? 0,
      latitude: lat,
      longitude: lng,
      neighborhoodConstantId: payload.neighborhoodConstantId,
      municipalDistrictConstantId: payload.municipalDistrictConstantId,
      inspectionReasonConstantId: payload.inspectionReasonConstantId,
      hasLicense: !noLicense,
      simbaTrackingCode: payload.simbaTrackingCode,
      riskScore: localEval?.score,
      riskLevel: localEval?.level,
      riskLevelTitlePersian: localEval?.levelTitlePersian,
      riskTriggeredRules: localEval?.triggeredRules,
      riskActionRecommendation: localEval?.recommendedAction,
      notes: payload.notes,
      risk: {
        noLicense,
        nonCooperation: payload.nonCooperation,
        noSign,
        warningExpired,
      },
      auditTrail: [
        {
          timestamp: nowStr,
          operatorName: payload.operator,
          diffText: `واحد با اخطار بدوی شماره ${payload.warningNo} ثبت شد.`,
          modifiedBy: payload.inspector,
        },
      ],
    };

    units.value.unshift(newUnit);

    const nameParts = payload.operator.trim().split(' ');
    const firstName = nameParts[0] || '';
    const lastName = nameParts.slice(1).join(' ') || firstName;

    if (isGuid(payload.unionId) && typeof lat === 'number' && typeof lng === 'number') {
      const birthDateIso = parseJalaliToIso(payload.birthDate);
      void createFieldInspectionAsync({
        inspectorBaseProfileId: payload.inspectorBaseProfileId,
        unionId: payload.unionId,
        neighborhoodConstantId: isGuid(payload.neighborhoodConstantId) ? payload.neighborhoodConstantId : undefined,
        municipalDistrictConstantId: isGuid(payload.municipalDistrictConstantId) ? payload.municipalDistrictConstantId : undefined,
        inspectionReasonConstantId: isGuid(payload.inspectionReasonConstantId) ? payload.inspectionReasonConstantId : undefined,
        businessUnitName: payload.name.trim() || 'واحد صنفی فاقد تابلو',
        operatorFirstName: firstName,
        operatorLastName: lastName,
        operatorNationalCode: payload.nationalId,
        operatorBirthDate: birthDateIso || undefined,
        operatorBirthDatePersian: payload.birthDate,
        operatorPhoneNumber: payload.mobile,
        businessUnitAddress: payload.address,
        latitude: lat,
        longitude: lng,
        title: `سرکشی میدانی ${payload.name}`,
        desc: `${payload.violation} | شماره اخطار: ${payload.warningNo}${payload.notes ? ' | ' + payload.notes : ''}`,
        hasLicense: !noLicense,
        simbaTrackingCode: payload.simbaTrackingCode?.trim() || undefined,
        hasNonCooperation: payload.nonCooperation,
        hasNoSignboard: noSign,
        isWarningExpired: warningExpired,
      }).catch(() => undefined);
    }

    addAudit(payload.inspector, 'ثبت سرکشی میدانی و صدور اخطاریه بدوی', `واحد ${newUnit.id} (${newUnit.name}) - ${newUnit.union}`);
    return newUnit;
  }

  async function registerFieldInspectionAsync(payload: {
    missionId?: string | undefined;
    name: string;
    hasSign: boolean;
    operatorFirstName: string;
    operatorLastName: string;
    nationalId?: string | undefined;
    mobile: string;
    birthDate?: string | undefined;
    unionId: string;
    union?: string | undefined;
    region?: string | undefined;
    address: string;
    violation: string;
    warningNo: string;
    nonCooperation?: boolean | undefined;
    hasLicense?: boolean | undefined;
    simbaTrackingCode?: string | undefined;
    hasNoSignboard?: boolean | undefined;
    isWarningExpired?: boolean | undefined;
    inspectionReasonConstantId?: string | undefined;
    notes?: string | undefined;
    inspector: string;
    inspectorBaseProfileId?: string | undefined;
    latitude?: number | undefined;
    longitude?: number | undefined;
    neighborhoodConstantId?: string | undefined;
    municipalDistrictConstantId?: string | undefined;
  }): Promise<Mission> {
    saving.value = true;
    try {
      const birthDateIso = parseJalaliToIso(payload.birthDate);
      const activeMission = payload.missionId
        ? undefined
        : missions.value.find((m) => {
            const isMyMission =
              !payload.inspectorBaseProfileId ||
              !m.inspectorBaseProfileId ||
              m.inspectorBaseProfileId.toLowerCase() === payload.inspectorBaseProfileId.toLowerCase();
            const matchesNeigh =
              (payload.neighborhoodConstantId && m.neighborhoodConstantId === payload.neighborhoodConstantId) ||
              (payload.neighborhoodConstantId && m.allowedNeighborhoodIds?.includes(payload.neighborhoodConstantId));
            return isMyMission && matchesNeigh;
          });

      const resolvedMissionId = payload.missionId || activeMission?.backendId;

      const mission = await createFieldInspectionAsync({
        missionId: resolvedMissionId,
        inspectorBaseProfileId: payload.inspectorBaseProfileId,
        unionId: payload.unionId,
        neighborhoodConstantId: isGuid(payload.neighborhoodConstantId) ? payload.neighborhoodConstantId : undefined,
        municipalDistrictConstantId: isGuid(payload.municipalDistrictConstantId) ? payload.municipalDistrictConstantId : undefined,
        inspectionReasonConstantId: isGuid(payload.inspectionReasonConstantId) ? payload.inspectionReasonConstantId : undefined,
        businessUnitName: payload.name.trim() || 'واحد صنفی فاقد تابلو',
        operatorFirstName: payload.operatorFirstName.trim(),
        operatorLastName: payload.operatorLastName.trim(),
        operatorNationalCode: payload.nationalId?.trim() ? payload.nationalId.trim() : undefined,
        operatorBirthDate: birthDateIso || undefined,
        operatorBirthDatePersian: payload.birthDate?.trim() || undefined,
        operatorPhoneNumber: payload.mobile.trim(),
        businessUnitAddress: payload.address.trim(),
        latitude: payload.latitude,
        longitude: payload.longitude,
        title: `سرکشی میدانی ${payload.name}`,
        desc: `${payload.violation} | شماره اخطار: ${payload.warningNo}${payload.notes ? ' | ' + payload.notes : ''}`,
        hasLicense: payload.hasLicense,
        simbaTrackingCode: payload.simbaTrackingCode?.trim() || undefined,
        hasNonCooperation: payload.nonCooperation,
        hasNoSignboard: payload.hasNoSignboard ?? !payload.hasSign,
        isWarningExpired: payload.isWarningExpired,
      });
      addAudit(payload.inspector, 'ثبت سرکشی میدانی و صدور اخطاریه بدوی', `واحد ${payload.name}`);
      return mission;
    } catch (err) {
      throw new Error(extractApiErrorMessage(err, 'خطا در ثبت سرکشی میدانی'));
    } finally {
      saving.value = false;
    }
  }

  function resetState(): void {
    units.value = [];
    rawShops.value = [];
    missions.value = [];
    rawMissions.value = [];
    inspectors.value = [];
    regionalAssignments.value = [];
    auditLog.value = [];
    article27Matches.value = [];
    graceUnits.value = [];
    unsealLetters.value = [];
    smsLogs.value = [];
    inspectorWarnings.value = [];
    fetchError.value = null;
  }

  return {
    units,
    rawShops,
    missions,
    rawMissions,
    fuzzyRiskSettings,
    inspectors,
    regionalAssignments,
    auditLog,
    article27Matches,
    graceUnits,
    unsealLetters,
    smsLogs,
    inspectorWarnings,
    loadingUnits,
    loadingMissions,
    pagedShopUnits,
    pagedMissions,
    loadingPagedShops,
    pagedShopsMeta,
    pagedMissionsMeta,
    loadingInspectors,
    loadingRegional,
    saving,
    fetchError,
    missionStats,
    fetchFuzzyRiskSettings,
    fetchUnits,
    fetchPagedShops,
    fetchMissions,
    fetchPagedMissions,
    fetchInspectors,
    fetchRegionalAssignments,
    fetchAll,
    createShopAsync,
    updateShopAsync,
    deleteShopAsync,
    assignRegionalAsync,
    assignFollowupBatchAsync,
    updateFollowupAssignmentAsync,
    resolveMissionAsync,
    markMissionAsErrorAsync,
    deleteMissionAsync,
    createFieldInspectionAsync,
    registerFieldInspectionAsync,
    addMissionTraceAsync,
    addMission,
    assignInspectionMission,
    assignRegionalMission,
    assignFollowupBatch,
    submitMissionReport,
    approveMissionReport,
    toggleMissionStatus,
    updateUnit,
    addAudit,
    addSms,
    updateArticle27Status,
    extendGrace,
    sendGraceSms,
    referToSeal,
    issueUnsealLetter,
    escalateToAmaken,
    editOperatorWithAudit,
    requestSealByUnion,
    issueChamberSealOrder,
    executeFieldSeal,
    submitUnionDismissalDraft,
    approveChamberResolution,
    autoReconcileArticle27,
    vacateUnit,
    registerUnitLicense,
    registerFieldInspection,
    resetState,
  };
});
