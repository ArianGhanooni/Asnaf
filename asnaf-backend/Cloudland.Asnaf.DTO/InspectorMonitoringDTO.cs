namespace Cloudland.Asnaf.DTO;

public sealed class InspectorMonitoringDTO
{
    public Guid InspectorId { get; set; }
    public Guid BaseProfileId { get; set; }
    public Guid FusionUserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string NationalCode { get; set; } = string.Empty;
    public Guid? UnionId { get; set; }
    public string? UnionName { get; set; }
    public int Score { get; set; }
    public bool IsActive { get; set; }
    public int ActiveMissionsCount { get; set; }
    public List<Guid> AssignedNeighborhoodIds { get; set; } = [];
    public double? LastLatitude { get; set; }
    public double? LastLongitude { get; set; }
    public DateTime? LastLocationAt { get; set; }
    public bool IsOnline { get; set; }
    public bool HasActiveLocation { get; set; }
}
