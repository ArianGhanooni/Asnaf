using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Cloudland.APM.Models;

namespace Cloudland.Asnaf.Models;

[Table("tblShop")]
public class Shop : BaseModel<Guid>
{
    public Guid? InspectionReasonConstantId { get; set; }

    public Guid UnionId { get; set; }
    public virtual Union? Union { get; set; }

    [Required]
    [MaxLength(200)]
    public string BusinessUnitName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string OperatorFirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string OperatorLastName { get; set; } = string.Empty;

    [MaxLength(10)]
    public string? OperatorNationalCode { get; set; }

    /// <summary>
    /// Stored as Gregorian DateTime in database; formatted to Persian (Solar Hijri) in frontend.
    /// </summary>
    public DateTime? OperatorBirthDate { get; set; }

    [MaxLength(20)]
    public string? OperatorPhoneNumber { get; set; }

    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public Guid? NeighborhoodConstantId { get; set; }

    public Guid? MunicipalDistrictConstantId { get; set; }

    [MaxLength(500)]
    public string? BusinessUnitAddress { get; set; }

    [MaxLength(50)]
    public string? CurrentStatus { get; set; }

    public bool HasLicense { get; set; }

    [MaxLength(100)]
    public string? LicenseNumber { get; set; }

    public string? LicenseFileUrl { get; set; }

    public DateTime? GraceEndDate { get; set; }

    [MaxLength(50)]
    public string? SimbaTrackingCode { get; set; }

    public bool HasNonCooperation { get; set; }
    public bool HasNoSignboard { get; set; }
    public bool IsWarningExpired { get; set; }
    public int RiskScore { get; set; }

    [MaxLength(20)]
    public string RiskLevel { get; set; } = "low";

    [MaxLength(300)]
    public string? RiskActionRecommendation { get; set; }

    public Guid? MissionId { get; set; }
    public virtual Mission? Mission { get; set; }
}

