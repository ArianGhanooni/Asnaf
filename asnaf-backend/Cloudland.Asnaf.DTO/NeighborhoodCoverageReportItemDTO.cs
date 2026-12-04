namespace Cloudland.Asnaf.DTO;

public sealed class NeighborhoodCoverageReportItemDTO
{
    public Guid NeighborhoodId { get; set; }
    public string NeighborhoodName { get; set; } = string.Empty;
    public string DistrictName { get; set; } = string.Empty;
    public int TotalMissions { get; set; }
    public int TotalShops { get; set; }
    public int WarningsCount { get; set; }
    public int SealedCount { get; set; }
    public int DismissedOrUnsealedCount { get; set; }
    public int AssignedInspectorsCount { get; set; }
    public string LastInspectionDatePersian { get; set; } = string.Empty;
    public bool IsCovered { get; set; }
}
