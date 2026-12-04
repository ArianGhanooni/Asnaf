namespace Cloudland.Asnaf.DTO;

public sealed class MissionDTO
{
    public Guid Id { get; set; }
    public Guid? ParentMissionId { get; set; }
    public int ChildMissionsCount { get; set; }
    public Guid InspectorBaseProfileId { get; set; }
    public string? InspectorFullName { get; set; }
    public string? InspectorPhoneNumber { get; set; }
    public Guid? ShopId { get; set; }
    public string? ShopName { get; set; }
    public string? OperatorFullName { get; set; }
    public string? OperatorNationalCode { get; set; }
    public string? OperatorPhoneNumber { get; set; }
    public DateTime? OperatorBirthDate { get; set; }
    public string? BusinessUnitAddress { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public Guid UnionId { get; set; }
    public string? UnionName { get; set; }
    public Guid NeighborhoodConstantId { get; set; }
    public string? NeighborhoodName { get; set; }
    public Guid MunicipalDistrictConstantId { get; set; }
    public string? MunicipalDistrictName { get; set; }
    public Guid PriorityConstantId { get; set; }
    public string? PriorityTitle { get; set; }
    public string? LatestStatus { get; set; }
    public int TraceCount { get; set; }
    public List<TraceDTO> Traces { get; set; } = [];
    public List<ShopDTO> Shops { get; set; } = [];
    public List<Guid> AllowedNeighborhoodIds { get; set; } = [];
    public List<string> AllowedNeighborhoodNames { get; set; } = [];
    public DateTime? MissionDate { get; set; }
    public string? MissionDatePersian { get; set; }
    public DateTime? MissionEndDate { get; set; }
    public string? MissionEndDatePersian { get; set; }
    public string? MissionTime { get; set; }
    public DateTime CreateAt { get; set; }
    public DateTime LastModifiedAt { get; set; }
    public string? Title { get; set; }
    public string? Desc { get; set; }
    public bool Disabled { get; set; }
    public int RiskScore { get; set; }
    public string RiskLevel { get; set; } = "low";
    public string? RiskActionRecommendation { get; set; }
    public bool HasNonCooperation { get; set; }
    public string? SimbaTrackingCode { get; set; }
    public bool? SmsSent { get; set; }
    public string? SmsStatusMessage { get; set; }
}
