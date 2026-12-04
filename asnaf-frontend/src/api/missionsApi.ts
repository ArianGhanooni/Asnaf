import { api } from 'src/boot/axios';
import type { ShopDTO } from './shopsApi';
import type { RiskLevel } from 'src/types/asnaf';

export type AllowedMissionTraceStatus =
  | 'field_inspection'
  | 'regional_assigned'
  | 'warning_72h'
  | 'warning_1'
  | 'amaken_secondary'
  | 'warning_2'
  | 'seal_requested'
  | 'seal_ordered'
  | 'sealed'
  | 'dismissed'
  | 'unsealed'
  | 'completed';

export interface TraceDTO {
  readonly id: string;
  readonly missionId: string;
  readonly missionStatus: string;
  readonly createAt: string;
  readonly userCreatedId: string;
  readonly userCreatedName?: string | null;
  readonly desc?: string | null;
}

export interface MissionDTO {
  readonly id: string;
  readonly parentMissionId?: string | null;
  readonly childMissionsCount?: number;
  readonly inspectorBaseProfileId: string;
  readonly inspectorFullName?: string | null;
  readonly inspectorPhoneNumber?: string | null;
  readonly shopId?: string | null;
  readonly shopName?: string | null;
  readonly operatorFullName?: string | null;
  readonly operatorNationalCode?: string | null;
  readonly operatorPhoneNumber?: string | null;
  readonly operatorBirthDate?: string | null;
  readonly businessUnitAddress?: string | null;
  readonly latitude?: number | null;
  readonly longitude?: number | null;
  readonly unionId: string;
  readonly unionName?: string | null;
  readonly neighborhoodConstantId: string;
  readonly neighborhoodName?: string | null;
  readonly municipalDistrictConstantId: string;
  readonly municipalDistrictName?: string | null;
  readonly priorityConstantId: string;
  readonly priorityTitle?: string | null;
  readonly latestStatus?: string | null;
  readonly traceCount: number;
  readonly traces: TraceDTO[];
  readonly createAt: string;
  readonly lastModifiedAt: string;
  readonly title?: string | null;
  readonly desc?: string | null;
  readonly disabled: boolean;
  readonly allowedNeighborhoodIds?: string[];
  readonly allowedNeighborhoodNames?: string[];
  readonly missionDate?: string | null;
  readonly missionDatePersian?: string | null;
  readonly missionEndDate?: string | null;
  readonly missionEndDatePersian?: string | null;
  readonly missionTime?: string | null;
  readonly shops?: ShopDTO[];
  readonly riskScore?: number;
  readonly riskLevel?: RiskLevel | string | null;
  readonly riskActionRecommendation?: string | null;
  readonly hasNonCooperation?: boolean;
  readonly simbaTrackingCode?: string | null;
  readonly smsSent?: boolean | null;
  readonly smsStatusMessage?: string | null;
}

export interface FetchMissionsParams {
  fromDatePersian?: string | null | undefined;
  toDatePersian?: string | null | undefined;
  status?: string | undefined;
  neighborhoodId?: string | undefined;
  unionId?: string | undefined;
  inspectorId?: string | undefined;
  search?: string | undefined;
  onlyMine?: boolean | undefined;
  minRiskScore?: number | undefined;
  riskLevel?: string | undefined;
  sortBy?: string | undefined;
}

export interface FetchPagedMissionsParams extends FetchMissionsParams {
  page?: number | undefined;
  pageSize?: number | undefined;
  unionName?: string | undefined;
  inspectorName?: string | undefined;
  regionName?: string | undefined;
  missionKind?: 'all_missions' | 'regional' | 'warning_72h' | 'seal_execution' | 'units' | undefined;
}

export interface MissionKpiStatsDTO {
  readonly total: number;
  readonly warnings: number;
  readonly seal: number;
  readonly resolved: number;
  readonly regionalCount?: number;
  readonly warning72hCount?: number;
  readonly sealExecutionCount?: number;
}

export interface PagedMissionsResponseDTO {
  readonly items: MissionDTO[];
  readonly totalCount: number;
  readonly page: number;
  readonly pageSize: number;
  readonly totalPages: number;
  readonly stats: MissionKpiStatsDTO;
  readonly availableUnions: string[];
  readonly availableInspectors: string[];
  readonly availableRegions: string[];
  readonly searchEngineUsed: boolean;
}

export interface CreateFieldInspectionPayload {
  missionId?: string | undefined;
  inspectorBaseProfileId?: string | undefined;
  unionId: string;
  priorityConstantId?: string | undefined;
  neighborhoodConstantId?: string | undefined;
  municipalDistrictConstantId?: string | undefined;
  inspectionReasonConstantId?: string | undefined;
  shopId?: string | undefined;
  businessUnitName?: string | undefined;
  operatorFirstName?: string | undefined;
  operatorLastName?: string | undefined;
  operatorNationalCode?: string | undefined;
  operatorBirthDate?: string | undefined;
  operatorBirthDatePersian?: string | undefined;
  operatorPhoneNumber?: string | undefined;
  businessUnitAddress?: string | undefined;
  latitude?: number | undefined;
  longitude?: number | undefined;
  title?: string | undefined;
  desc?: string | undefined;
  hasLicense?: boolean | undefined;
  simbaTrackingCode?: string | undefined;
  hasNonCooperation?: boolean | undefined;
  hasNoSignboard?: boolean | undefined;
  isWarningExpired?: boolean | undefined;
}

export interface RegionalNeighborhoodAssignmentDTO {
  readonly neighborhoodConstantId: string;
  readonly neighborhoodName?: string | null;
  readonly assignedInspectorId?: string | null;
  readonly assignedInspectorName?: string | null;
  readonly activeMissionsCount: number;
  readonly lastAssignedAt?: string | null;
}

export interface AssignRegionalNeighborhoodPayload {
  neighborhoodConstantId?: string | undefined;
  neighborhoodConstantIds?: string[] | undefined;
  municipalDistrictConstantId?: string | undefined;
  inspectorBaseProfileId?: string | undefined;
  inspectorBaseProfileIds?: string[] | undefined;
  unionId?: string | undefined;
  priorityConstantId?: string | undefined;
  missionDatePersian?: string | undefined;
  missionEndDatePersian?: string | undefined;
  missionTime?: string | undefined;
  title?: string | undefined;
  desc?: string | undefined;
}

export interface UpdateMissionStatusPayload {
  missionId?: string | undefined;
  missionStatus: AllowedMissionTraceStatus | string;
  desc?: string | undefined;
  hasLicense?: boolean | undefined;
  simbaTrackingCode?: string | undefined;
  hasNonCooperation?: boolean | undefined;
  hasNoSignboard?: boolean | undefined;
  isWarningExpired?: boolean | undefined;
}

export interface AssignFollowupBatchPayload {
  inspectorBaseProfileId: string;
  actionType: 'warning_72h' | 'seal_execution';
  shopIds: string[];
  priorityConstantId?: string | undefined;
  missionDatePersian?: string | undefined;
  missionEndDatePersian?: string | undefined;
  missionTime?: string | undefined;
  orderNo?: string | undefined;
  notes?: string | undefined;
}

export interface UpdateFollowupAssignmentPayload {
  inspectorBaseProfileId: string;
  actionType: 'warning_72h' | 'seal_execution';
  priorityConstantId?: string | undefined;
  orderNo?: string | undefined;
  notes?: string | undefined;
}

export interface ResolveMissionPayload {
  resolutionType: 'dismissal' | 'unseal';
  paymentCode: string;
  resolutionLetterNo?: string | undefined;
  graceEndDate?: string | undefined;
  notes?: string | undefined;
}

export const missionsApi = {
  async getAll(params?: FetchMissionsParams, signal?: AbortSignal): Promise<MissionDTO[]> {
    const query: Record<string, string | boolean | number> = {};
    if (params?.fromDatePersian?.trim()) query.fromDatePersian = params.fromDatePersian.trim();
    if (params?.toDatePersian?.trim()) query.toDatePersian = params.toDatePersian.trim();
    if (params?.status?.trim()) query.status = params.status.trim();
    if (params?.neighborhoodId?.trim()) query.neighborhoodId = params.neighborhoodId.trim();
    if (params?.unionId?.trim()) query.unionId = params.unionId.trim();
    if (params?.inspectorId?.trim()) query.inspectorId = params.inspectorId.trim();
    if (params?.search?.trim()) query.search = params.search.trim();
    if (typeof params?.onlyMine === 'boolean') query.onlyMine = params.onlyMine;
    if (typeof params?.minRiskScore === 'number') query.minRiskScore = params.minRiskScore;
    if (params?.riskLevel?.trim()) query.riskLevel = params.riskLevel.trim();
    if (params?.sortBy?.trim()) query.sortBy = params.sortBy.trim();

    const response = await api.get<MissionDTO[]>('/Missions', {
      params: query,
      ...(signal ? { signal } : {}),
    });
    return response.data || [];
  },

  async getPaged(
    params?: FetchPagedMissionsParams,
    signal?: AbortSignal,
  ): Promise<PagedMissionsResponseDTO> {
    const query: Record<string, string | boolean | number> = {};
    if (typeof params?.page === 'number') query.page = params.page;
    if (typeof params?.pageSize === 'number') query.pageSize = params.pageSize;
    if (params?.fromDatePersian?.trim()) query.fromDatePersian = params.fromDatePersian.trim();
    if (params?.toDatePersian?.trim()) query.toDatePersian = params.toDatePersian.trim();
    if (params?.status?.trim()) query.status = params.status.trim();
    if (params?.neighborhoodId?.trim()) query.neighborhoodId = params.neighborhoodId.trim();
    if (params?.unionId?.trim()) query.unionId = params.unionId.trim();
    if (params?.inspectorId?.trim()) query.inspectorId = params.inspectorId.trim();
    if (params?.unionName?.trim()) query.unionName = params.unionName.trim();
    if (params?.inspectorName?.trim()) query.inspectorName = params.inspectorName.trim();
    if (params?.regionName?.trim()) query.regionName = params.regionName.trim();
    if (params?.search?.trim()) query.search = params.search.trim();
    if (typeof params?.onlyMine === 'boolean') query.onlyMine = params.onlyMine;
    if (typeof params?.minRiskScore === 'number') query.minRiskScore = params.minRiskScore;
    if (params?.riskLevel?.trim()) query.riskLevel = params.riskLevel.trim();
    if (params?.sortBy?.trim()) query.sortBy = params.sortBy.trim();
    if (params?.missionKind) query.missionKind = params.missionKind;

    const response = await api.get<PagedMissionsResponseDTO>('/Missions/paged', {
      params: query,
      ...(signal ? { signal } : {}),
    });
    return response.data;
  },

  async getById(id: string, signal?: AbortSignal): Promise<MissionDTO> {
    const response = await api.get<MissionDTO>(`/Missions/${id}`, {
      ...(signal ? { signal } : {}),
    });
    return response.data;
  },

  async getRegionalAssignments(
    params?: {
      fromDatePersian?: string | null | undefined;
      toDatePersian?: string | null | undefined;
    },
    signal?: AbortSignal,
  ): Promise<RegionalNeighborhoodAssignmentDTO[]> {
    const query: Record<string, string> = {};
    if (params?.fromDatePersian?.trim()) query.fromDatePersian = params.fromDatePersian.trim();
    if (params?.toDatePersian?.trim()) query.toDatePersian = params.toDatePersian.trim();

    const response = await api.get<RegionalNeighborhoodAssignmentDTO[]>(
      '/Missions/regional-assignments',
      {
        params: query,
        ...(signal ? { signal } : {}),
      },
    );
    return response.data || [];
  },

  async assignRegional(payload: AssignRegionalNeighborhoodPayload): Promise<MissionDTO> {
    const response = await api.post<MissionDTO>('/Missions/regional-assignments', payload);
    return response.data;
  },

  async createFieldInspection(payload: CreateFieldInspectionPayload): Promise<MissionDTO> {
    const response = await api.post<MissionDTO>('/Missions/field-inspection', payload);
    return response.data;
  },

  async addTrace(missionId: string, payload: UpdateMissionStatusPayload): Promise<MissionDTO> {
    const response = await api.post<MissionDTO>(`/Missions/${missionId}/traces`, {
      missionId,
      ...payload,
    });
    return response.data;
  },

  async assignFollowupBatch(payload: AssignFollowupBatchPayload): Promise<MissionDTO[]> {
    const response = await api.post<MissionDTO[]>('/Missions/followup-assignments', payload);
    return response.data || [];
  },

  async updateFollowupAssignment(
    missionId: string,
    payload: UpdateFollowupAssignmentPayload,
  ): Promise<MissionDTO> {
    const response = await api.put<MissionDTO>(`/Missions/followup-assignments/${missionId}`, payload);
    return response.data;
  },

  async resolveMission(missionId: string, payload: ResolveMissionPayload): Promise<MissionDTO> {
    const response = await api.post<MissionDTO>(`/Missions/${missionId}/resolution`, payload);
    return response.data;
  },

  async markAsError(missionId: string, reason?: string): Promise<{ success: boolean; message: string }> {
    const response = await api.post<{ success: boolean; message: string }>(`/Missions/${missionId}/mark-error`, {
      reason,
    });
    return response.data;
  },

  async deleteMission(missionId: string): Promise<{ success: boolean; message: string }> {
    const response = await api.delete<{ success: boolean; message: string }>(`/Missions/${missionId}`);
    return response.data;
  },
};
