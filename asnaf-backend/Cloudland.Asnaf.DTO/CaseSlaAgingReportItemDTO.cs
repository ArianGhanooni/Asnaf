namespace Cloudland.Asnaf.DTO;

public sealed class CaseSlaAgingReportItemDTO
{
    public Guid ShopId { get; set; }
    public Guid? MissionId { get; set; }
    public string ShopName { get; set; } = string.Empty;
    public string OperatorName { get; set; } = string.Empty;
    public string UnionName { get; set; } = string.Empty;
    public string InspectorName { get; set; } = string.Empty;
    public string NeighborhoodName { get; set; } = string.Empty;
    public string CurrentStatus { get; set; } = string.Empty;
    public string StageEnteredAtPersian { get; set; } = string.Empty;
    public int DaysInCurrentStage { get; set; }
    public int HoursInCurrentStage { get; set; }
    public int SlaThresholdHours { get; set; }
    public bool IsBreached { get; set; }
    public string Severity { get; set; } = "normal";
}
