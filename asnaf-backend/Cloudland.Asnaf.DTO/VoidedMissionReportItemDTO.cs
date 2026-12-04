namespace Cloudland.Asnaf.DTO;

public sealed class VoidedMissionReportItemDTO
{
    public Guid MissionId { get; set; }
    public string ShopName { get; set; } = string.Empty;
    public string OperatorFullName { get; set; } = string.Empty;
    public string UnionName { get; set; } = string.Empty;
    public string InspectorName { get; set; } = string.Empty;
    public string NeighborhoodName { get; set; } = string.Empty;
    public string VoidReason { get; set; } = string.Empty;
    public string VoidedByInfo { get; set; } = string.Empty;
    public string CreatedAtPersian { get; set; } = string.Empty;
    public string VoidedAtPersian { get; set; } = string.Empty;
    public DateTime VoidedAtUtc { get; set; }
}
