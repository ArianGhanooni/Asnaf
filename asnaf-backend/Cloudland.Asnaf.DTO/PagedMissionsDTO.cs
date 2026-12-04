namespace Cloudland.Asnaf.DTO;

public sealed class MissionKpiStatsDTO
{
    public int Total { get; set; }
    public int Warnings { get; set; }
    public int Seal { get; set; }
    public int Resolved { get; set; }
    public int RegionalCount { get; set; }
    public int Warning72hCount { get; set; }
    public int SealExecutionCount { get; set; }
}

public sealed class PagedMissionsDTO
{
    public List<MissionDTO> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public MissionKpiStatsDTO Stats { get; set; } = new();
    public List<string> AvailableUnions { get; set; } = [];
    public List<string> AvailableInspectors { get; set; } = [];
    public List<string> AvailableRegions { get; set; } = [];
    public bool SearchEngineUsed { get; set; }
}
