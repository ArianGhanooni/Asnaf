import { api } from 'src/boot/axios';
import type {
  FuzzyRiskEvaluation,
  FuzzyRiskInput,
  FuzzyRiskSettings,
  RiskLevel,
} from 'src/types/asnaf';

export interface ShopDTO {
  readonly id: string;
  readonly missionId?: string | null;
  readonly inspectorBaseProfileId?: string | null;
  readonly inspectorFullName?: string | null;
  readonly unionId: string;
  readonly unionName: string;
  readonly businessUnitName: string;
  readonly operatorFirstName: string;
  readonly operatorLastName: string;
  readonly operatorFullName: string;
  readonly operatorNationalCode?: string | null;
  readonly operatorBirthDate?: string | null;
  readonly operatorPhoneNumber?: string | null;
  readonly businessUnitAddress?: string | null;
  readonly latitude: number;
  readonly longitude: number;
  readonly neighborhoodConstantId?: string | null;
  readonly neighborhoodName?: string | null;
  readonly municipalDistrictConstantId?: string | null;
  readonly municipalDistrictName?: string | null;
  readonly currentStatus?: string | null;
  readonly inspectionReasonConstantId?: string | null;
  readonly inspectionReasonTitle?: string | null;
  readonly hasLicense?: boolean;
  readonly licenseNumber?: string | null;
  readonly licenseFileUrl?: string | null;
  readonly graceEndDate?: string | null;
  readonly graceEndDatePersian?: string | null;
  readonly simbaTrackingCode?: string | null;
  readonly hasNonCooperation?: boolean;
  readonly hasNoSignboard?: boolean;
  readonly isWarningExpired?: boolean;
  readonly riskScore?: number;
  readonly riskLevel?: RiskLevel | string | null;
  readonly riskLevelTitlePersian?: string | null;
  readonly riskTriggeredRules?: string[];
  readonly riskActionRecommendation?: string | null;
  readonly createAt: string;
  readonly disabled: boolean;
}

export interface FetchShopsParams {
  unionId?: string | undefined;
  neighborhoodId?: string | undefined;
  status?: string | undefined;
  search?: string | undefined;
  minRiskScore?: number | undefined;
  riskLevel?: string | undefined;
  sortBy?: string | undefined;
}

export interface FetchPagedShopsParams extends FetchShopsParams {
  page?: number | undefined;
  pageSize?: number | undefined;
  unionName?: string | undefined;
  regionName?: string | undefined;
  inspectorName?: string | undefined;
  onlyExpiredWarnings?: boolean | undefined;
  onlyAssignedToCurrentInspector?: boolean | undefined;
}

export interface PagedShopsResponseDTO {
  readonly items: ShopDTO[];
  readonly totalCount: number;
  readonly page: number;
  readonly pageSize: number;
  readonly totalPages: number;
}

export interface CreateShopPayload {
  missionId?: string | undefined;
  unionId: string;
  businessUnitName: string;
  operatorFirstName: string;
  operatorLastName: string;
  operatorNationalCode?: string | undefined;
  operatorBirthDate?: string | undefined;
  operatorPhoneNumber?: string | undefined;
  businessUnitAddress?: string | undefined;
  latitude: number;
  longitude: number;
  neighborhoodConstantId?: string | undefined;
  municipalDistrictConstantId?: string | undefined;
  inspectionReasonConstantId?: string | undefined;
  hasLicense?: boolean | undefined;
  licenseNumber?: string | undefined;
  licenseFileUrl?: string | undefined;
  graceEndDate?: string | undefined;
  simbaTrackingCode?: string | undefined;
  hasNonCooperation?: boolean | undefined;
  hasNoSignboard?: boolean | undefined;
  isWarningExpired?: boolean | undefined;
}

export interface UpdateShopPayload extends CreateShopPayload {
  id?: string | undefined;
  currentStatus?: string | undefined;
}

export const shopsApi = {
  async getAll(params?: FetchShopsParams, signal?: AbortSignal): Promise<ShopDTO[]> {
    const query: Record<string, string | number> = {};
    if (params?.unionId?.trim()) query.unionId = params.unionId.trim();
    if (params?.neighborhoodId?.trim()) query.neighborhoodId = params.neighborhoodId.trim();
    if (params?.status?.trim()) query.status = params.status.trim();
    if (params?.search?.trim()) query.search = params.search.trim();
    if (typeof params?.minRiskScore === 'number') query.minRiskScore = params.minRiskScore;
    if (params?.riskLevel?.trim()) query.riskLevel = params.riskLevel.trim();
    if (params?.sortBy?.trim()) query.sortBy = params.sortBy.trim();

    const response = await api.get<ShopDTO[]>('/Shops', {
      params: query,
      ...(signal ? { signal } : {}),
    });
    return response.data || [];
  },

  async getPaged(params?: FetchPagedShopsParams, signal?: AbortSignal): Promise<PagedShopsResponseDTO> {
    const query: Record<string, string | number | boolean> = {};
    if (typeof params?.page === 'number') query.page = params.page;
    if (typeof params?.pageSize === 'number') query.pageSize = params.pageSize;
    if (params?.unionId?.trim()) query.unionId = params.unionId.trim();
    if (params?.unionName?.trim()) query.unionName = params.unionName.trim();
    if (params?.neighborhoodId?.trim()) query.neighborhoodId = params.neighborhoodId.trim();
    if (params?.regionName?.trim()) query.regionName = params.regionName.trim();
    if (params?.inspectorName?.trim()) query.inspectorName = params.inspectorName.trim();
    if (params?.status?.trim()) query.status = params.status.trim();
    if (params?.search?.trim()) query.search = params.search.trim();
    if (typeof params?.minRiskScore === 'number') query.minRiskScore = params.minRiskScore;
    if (params?.riskLevel?.trim()) query.riskLevel = params.riskLevel.trim();
    if (params?.sortBy?.trim()) query.sortBy = params.sortBy.trim();
    if (typeof params?.onlyExpiredWarnings === 'boolean') query.onlyExpiredWarnings = params.onlyExpiredWarnings;
    if (typeof params?.onlyAssignedToCurrentInspector === 'boolean') {
      query.onlyAssignedToCurrentInspector = params.onlyAssignedToCurrentInspector;
    }

    const response = await api.get<PagedShopsResponseDTO>('/Shops/paged', {
      params: query,
      ...(signal ? { signal } : {}),
    });
    return response.data;
  },

  async getById(id: string, signal?: AbortSignal): Promise<ShopDTO> {
    const response = await api.get<ShopDTO>(`/Shops/${id}`, {
      ...(signal ? { signal } : {}),
    });
    return response.data;
  },

  async create(payload: CreateShopPayload): Promise<ShopDTO> {
    const response = await api.post<ShopDTO>('/Shops', payload);
    return response.data;
  },

  async update(id: string, payload: UpdateShopPayload): Promise<ShopDTO> {
    const response = await api.put<ShopDTO>(`/Shops/${id}`, payload);
    return response.data;
  },

  async delete(id: string): Promise<void> {
    await api.delete(`/Shops/${id}`);
  },

  async getRiskSettings(signal?: AbortSignal): Promise<FuzzyRiskSettings> {
    const response = await api.get<FuzzyRiskSettings>('/Shops/risk-settings', {
      ...(signal ? { signal } : {}),
    });
    return response.data;
  },

  async evaluateRisk(input: FuzzyRiskInput): Promise<FuzzyRiskEvaluation> {
    const response = await api.post<FuzzyRiskEvaluation>('/Shops/evaluate-risk', input);
    return response.data;
  },
};
