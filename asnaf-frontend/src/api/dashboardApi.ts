import { api } from 'src/boot/axios';

export interface MonthlyTrendItemDTO {
  readonly month: string;
  readonly missionCount: number;
  readonly sealCount: number;
}

export interface DashboardOverviewDTO {
  readonly totalShops: number;
  readonly activeMissions: number;
  readonly warnings72hCount: number;
  readonly sealOrderedCount: number;
  readonly sealedCount: number;
  readonly dismissedOrUnsealedCount: number;
  readonly neighborhoodHeatCounts: Record<string, number>;
  readonly unionBreakdown: Record<string, number>;
  readonly monthlyTrends: MonthlyTrendItemDTO[];
}

export interface FinancialResolutionReportItemDTO {
  readonly missionId: string;
  readonly shopId?: string | null | undefined;
  readonly shopName: string;
  readonly operatorFullName: string;
  readonly operatorNationalCode: string;
  readonly unionName: string;
  readonly neighborhoodName: string;
  readonly districtName: string;
  readonly resolutionType: string;
  readonly resolutionTitle: string;
  readonly paymentCode: string;
  readonly letterNo: string;
  readonly graceEndDate: string;
  readonly notes: string;
  readonly resolvedByUserName: string;
  readonly resolvedAtPersian: string;
  readonly resolvedAtUtc: string;
}

export interface VoidedMissionReportItemDTO {
  readonly missionId: string;
  readonly shopName: string;
  readonly operatorFullName: string;
  readonly unionName: string;
  readonly inspectorName: string;
  readonly neighborhoodName: string;
  readonly voidReason: string;
  readonly voidedByInfo: string;
  readonly createdAtPersian: string;
  readonly voidedAtPersian: string;
  readonly voidedAtUtc: string;
}

export interface NeighborhoodCoverageReportItemDTO {
  readonly neighborhoodId: string;
  readonly neighborhoodName: string;
  readonly districtName: string;
  readonly totalMissions: number;
  readonly totalShops: number;
  readonly warningsCount: number;
  readonly sealedCount: number;
  readonly dismissedOrUnsealedCount: number;
  readonly assignedInspectorsCount: number;
  readonly lastInspectionDatePersian: string;
  readonly isCovered: boolean;
}

export interface UnionPerformanceReportItemDTO {
  readonly unionId: string;
  readonly unionName: string;
  readonly categoryTitle: string;
  readonly presidentName: string;
  readonly activeInspectorsCount: number;
  readonly unionUsersCount: number;
  readonly totalShopsCount: number;
  readonly totalMissionsCount: number;
  readonly warnings72hCount: number;
  readonly amakenCount: number;
  readonly sealedCount: number;
  readonly unsealedCount: number;
  readonly dismissedCount: number;
  readonly resolutionRatePercent: number;
}

export interface CaseSlaAgingReportItemDTO {
  readonly shopId: string;
  readonly missionId?: string | null | undefined;
  readonly shopName: string;
  readonly operatorName: string;
  readonly unionName: string;
  readonly inspectorName: string;
  readonly neighborhoodName: string;
  readonly currentStatus: string;
  readonly stageEnteredAtPersian: string;
  readonly daysInCurrentStage: number;
  readonly hoursInCurrentStage: number;
  readonly slaThresholdHours: number;
  readonly isBreached: boolean;
  readonly severity: 'normal' | 'warning' | 'critical';
}

export interface RepeatOffenderReportItemDTO {
  readonly identifierKey: string;
  readonly shopName: string;
  readonly operatorFullName: string;
  readonly operatorNationalCode: string;
  readonly operatorPhoneNumber: string;
  readonly unionName: string;
  readonly neighborhoodName: string;
  readonly totalCasesCount: number;
  readonly warningsCount: number;
  readonly sealedCount: number;
  readonly dismissedOrUnsealedCount: number;
  readonly latestStatus: string;
  readonly lastIncidentDatePersian: string;
}

export interface LifecycleFunnelStageDTO {
  readonly stageKey: string;
  readonly stageTitle: string;
  readonly casesCount: number;
  readonly conversionPercent: number;
  readonly avgDurationHours: number;
}

export interface AuditTraceReportItemDTO {
  readonly traceId: string;
  readonly missionId: string;
  readonly shopName: string;
  readonly unionName: string;
  readonly inspectorName: string;
  readonly missionStatus: string;
  readonly title: string;
  readonly description: string;
  readonly userCreatedName: string;
  readonly createdAtPersian: string;
  readonly createdAtUtc: string;
}

export interface RiskDistributionItemDTO {
  readonly groupName: string;
  readonly totalCount: number;
  readonly criticalCount: number;
  readonly highCount: number;
  readonly mediumCount: number;
  readonly lowCount: number;
  readonly averageRiskScore: number;
}

export interface RiskDistributionSummaryDTO {
  readonly totalEvaluatedShops: number;
  readonly criticalCount: number;
  readonly highCount: number;
  readonly mediumCount: number;
  readonly lowCount: number;
  readonly averageRiskScore: number;
  readonly byUnion: RiskDistributionItemDTO[];
  readonly byNeighborhood: RiskDistributionItemDTO[];
}

export interface AdminReportsOverviewDTO {
  readonly financialResolutions: FinancialResolutionReportItemDTO[];
  readonly voidedMissions: VoidedMissionReportItemDTO[];
  readonly neighborhoodCoverages: NeighborhoodCoverageReportItemDTO[];
  readonly unionPerformances: UnionPerformanceReportItemDTO[];
  readonly slaAgingItems: CaseSlaAgingReportItemDTO[];
  readonly repeatOffenders: RepeatOffenderReportItemDTO[];
  readonly funnelStages: LifecycleFunnelStageDTO[];
  readonly recentAuditTraces: AuditTraceReportItemDTO[];
  readonly monthlyTrends: MonthlyTrendItemDTO[];
  readonly riskSummary?: RiskDistributionSummaryDTO | undefined;
}

export interface FetchDashboardStatsParams {
  fromDatePersian?: string | null | undefined;
  toDatePersian?: string | null | undefined;
  unionId?: string | undefined;
}

export interface PagedVoidedMissionsDTO {
  readonly items: VoidedMissionReportItemDTO[];
  readonly totalCount: number;
  readonly page: number;
  readonly pageSize: number;
  readonly totalPages: number;
  readonly searchEngineUsed: boolean;
}

export interface PagedAuditTracesDTO {
  readonly items: AuditTraceReportItemDTO[];
  readonly totalCount: number;
  readonly page: number;
  readonly pageSize: number;
  readonly totalPages: number;
  readonly searchEngineUsed: boolean;
}

export interface PagedAuditReportsDTO {
  readonly voidedMissions: PagedVoidedMissionsDTO;
  readonly auditTraces: PagedAuditTracesDTO;
}

export interface FetchPagedAuditReportsParams extends FetchDashboardStatsParams {
  voidedPage?: number | undefined;
  voidedPageSize?: number | undefined;
  tracesPage?: number | undefined;
  tracesPageSize?: number | undefined;
  search?: string | undefined;
  unionName?: string | undefined;
  inspectorName?: string | undefined;
}

export const dashboardApi = {
  async getStats(
    params?: FetchDashboardStatsParams,
    signal?: AbortSignal,
  ): Promise<DashboardOverviewDTO> {
    const query: Record<string, string> = {};
    if (params?.fromDatePersian?.trim()) query.fromDatePersian = params.fromDatePersian.trim();
    if (params?.toDatePersian?.trim()) query.toDatePersian = params.toDatePersian.trim();
    if (params?.unionId?.trim()) query.unionId = params.unionId.trim();

    const response = await api.get<DashboardOverviewDTO>('/DashboardStats/stats', {
      params: query,
      ...(signal ? { signal } : {}),
    });
    return response.data;
  },

  async getAdminReports(
    params?: FetchDashboardStatsParams,
    signal?: AbortSignal,
  ): Promise<AdminReportsOverviewDTO> {
    const query: Record<string, string> = {};
    if (params?.fromDatePersian?.trim()) query.fromDatePersian = params.fromDatePersian.trim();
    if (params?.toDatePersian?.trim()) query.toDatePersian = params.toDatePersian.trim();
    if (params?.unionId?.trim()) query.unionId = params.unionId.trim();

    const response = await api.get<AdminReportsOverviewDTO>('/DashboardStats/admin-reports', {
      params: query,
      ...(signal ? { signal } : {}),
    });
    return response.data;
  },

  async getPagedAuditReports(
    params?: FetchPagedAuditReportsParams,
    signal?: AbortSignal,
  ): Promise<PagedAuditReportsDTO> {
    const query: Record<string, string | number> = {};
    if (typeof params?.voidedPage === 'number') query.voidedPage = params.voidedPage;
    if (typeof params?.voidedPageSize === 'number') query.voidedPageSize = params.voidedPageSize;
    if (typeof params?.tracesPage === 'number') query.tracesPage = params.tracesPage;
    if (typeof params?.tracesPageSize === 'number') query.tracesPageSize = params.tracesPageSize;
    if (params?.search?.trim()) query.search = params.search.trim();
    if (params?.fromDatePersian?.trim()) query.fromDatePersian = params.fromDatePersian.trim();
    if (params?.toDatePersian?.trim()) query.toDatePersian = params.toDatePersian.trim();
    if (params?.unionId?.trim()) query.unionId = params.unionId.trim();
    if (params?.unionName?.trim()) query.unionName = params.unionName.trim();
    if (params?.inspectorName?.trim()) query.inspectorName = params.inspectorName.trim();

    const response = await api.get<PagedAuditReportsDTO>('/DashboardStats/admin-reports/audit-paged', {
      params: query,
      ...(signal ? { signal } : {}),
    });
    return response.data;
  },

  async getPagedReportTable<T = Record<string, unknown>>(
    params: {
      tableKey: string;
      page?: number | undefined;
      pageSize?: number | undefined;
      search?: string | undefined;
      fromDatePersian?: string | undefined;
      toDatePersian?: string | undefined;
      unionId?: string | undefined;
      unionName?: string | undefined;
      inspectorName?: string | undefined;
      regionName?: string | undefined;
    },
    signal?: AbortSignal,
  ): Promise<{
    items: T[];
    totalCount: number;
    page: number;
    pageSize: number;
    totalPages: number;
    searchEngineUsed: boolean;
  }> {
    const query: Record<string, string | number> = {
      tableKey: params.tableKey,
    };
    if (typeof params.page === 'number') query.page = params.page;
    if (typeof params.pageSize === 'number') query.pageSize = params.pageSize;
    if (params.search?.trim()) query.search = params.search.trim();
    if (params.fromDatePersian?.trim()) query.fromDatePersian = params.fromDatePersian.trim();
    if (params.toDatePersian?.trim()) query.toDatePersian = params.toDatePersian.trim();
    if (params.unionId?.trim()) query.unionId = params.unionId.trim();
    if (params.unionName?.trim() && params.unionName !== 'all') query.unionName = params.unionName.trim();
    if (params.inspectorName?.trim() && params.inspectorName !== 'all') query.inspectorName = params.inspectorName.trim();
    if (params.regionName?.trim() && params.regionName !== 'all') query.regionName = params.regionName.trim();

    const response = await api.get('/DashboardStats/admin-reports/table-paged', {
      params: query,
      ...(signal ? { signal } : {}),
    });
    return response.data;
  },
};
