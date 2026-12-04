namespace Cloudland.Asnaf.DTO;

public sealed class AdminReportsOverviewDTO
{
    public List<FinancialResolutionReportItemDTO> FinancialResolutions { get; set; } = [];
    public List<VoidedMissionReportItemDTO> VoidedMissions { get; set; } = [];
    public List<NeighborhoodCoverageReportItemDTO> NeighborhoodCoverages { get; set; } = [];
    public List<UnionPerformanceReportItemDTO> UnionPerformances { get; set; } = [];
    public List<CaseSlaAgingReportItemDTO> SlaAgingItems { get; set; } = [];
    public List<RepeatOffenderReportItemDTO> RepeatOffenders { get; set; } = [];
    public List<LifecycleFunnelStageDTO> FunnelStages { get; set; } = [];
    public List<AuditTraceReportItemDTO> RecentAuditTraces { get; set; } = [];
    public List<MonthlyTrendItemDTO> MonthlyTrends { get; set; } = [];
    public RiskDistributionSummaryDTO RiskSummary { get; set; } = new();
}
