namespace Cloudland.Asnaf.DTO;

public sealed class PagedAuditTracesDTO
{
    public List<AuditTraceReportItemDTO> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public bool SearchEngineUsed { get; set; }
}

public sealed class PagedVoidedMissionsDTO
{
    public List<VoidedMissionReportItemDTO> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public bool SearchEngineUsed { get; set; }
}

public sealed class PagedAuditReportsDTO
{
    public PagedVoidedMissionsDTO VoidedMissions { get; set; } = new();
    public PagedAuditTracesDTO AuditTraces { get; set; } = new();
}
