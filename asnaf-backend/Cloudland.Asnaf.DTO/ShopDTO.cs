namespace Cloudland.Asnaf.DTO;

public sealed class ShopDTO
{
    public Guid Id { get; set; }
    public Guid UnionId { get; set; }
    public string UnionName { get; set; } = string.Empty;
    public string BusinessUnitName { get; set; } = string.Empty;
    public string OperatorFirstName { get; set; } = string.Empty;
    public string OperatorLastName { get; set; } = string.Empty;
    public string OperatorFullName { get; set; } = string.Empty;
    public string? OperatorNationalCode { get; set; }
    public DateTime? OperatorBirthDate { get; set; }
    public string? OperatorPhoneNumber { get; set; }
    public string? BusinessUnitAddress { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public Guid? NeighborhoodConstantId { get; set; }
    public string? NeighborhoodName { get; set; }
    public Guid? MunicipalDistrictConstantId { get; set; }
    public string? MunicipalDistrictName { get; set; }
    public string? CurrentStatus { get; set; }
    public Guid? MissionId { get; set; }
    public Guid? InspectorBaseProfileId { get; set; }
    public string? InspectorFullName { get; set; }
    public Guid? InspectionReasonConstantId { get; set; }
    public string? InspectionReasonTitle { get; set; }
    public bool HasLicense { get; set; }
    public string? LicenseNumber { get; set; }
    public string? LicenseFileUrl { get; set; }
    public DateTime? GraceEndDate { get; set; }
    public string? GraceEndDatePersian { get; set; }
    public string? SimbaTrackingCode { get; set; }
    public bool HasNonCooperation { get; set; }
    public bool HasNoSignboard { get; set; }
    public bool IsWarningExpired { get; set; }
    public int RiskScore { get; set; }
    public string RiskLevel { get; set; } = "low";
    public string RiskLevelTitlePersian { get; set; } = string.Empty;
    public List<string> RiskTriggeredRules { get; set; } = [];
    public string? RiskActionRecommendation { get; set; }
    public DateTime CreateAt { get; set; }
    public bool Disabled { get; set; }
}
