namespace Cloudland.Asnaf.DTO;

public sealed class AuditTraceReportItemDTO
{
    public Guid TraceId { get; set; }
    public Guid MissionId { get; set; }
    public string ShopName { get; set; } = string.Empty;
    public string UnionName { get; set; } = string.Empty;
    public string InspectorName { get; set; } = string.Empty;
    public string MissionStatus { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string UserCreatedName { get; set; } = string.Empty;
    public string CreatedAtPersian { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}
