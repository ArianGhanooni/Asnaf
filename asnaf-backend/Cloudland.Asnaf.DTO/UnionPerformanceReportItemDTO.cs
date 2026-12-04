namespace Cloudland.Asnaf.DTO;

public sealed class UnionPerformanceReportItemDTO
{
    public Guid UnionId { get; set; }
    public string UnionName { get; set; } = string.Empty;
    public string CategoryTitle { get; set; } = string.Empty;
    public string PresidentName { get; set; } = string.Empty;
    public int ActiveInspectorsCount { get; set; }
    public int UnionUsersCount { get; set; }
    public int TotalShopsCount { get; set; }
    public int TotalMissionsCount { get; set; }
    public int Warnings72hCount { get; set; }
    public int AmakenCount { get; set; }
    public int SealedCount { get; set; }
    public int UnsealedCount { get; set; }
    public int DismissedCount { get; set; }
    public double ResolutionRatePercent { get; set; }
}
