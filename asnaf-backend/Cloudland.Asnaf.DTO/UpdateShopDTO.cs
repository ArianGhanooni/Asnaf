using System.ComponentModel.DataAnnotations;

namespace Cloudland.Asnaf.DTO;

public sealed class UpdateShopDTO
{
    public Guid? Id { get; set; }

    [Required]
    public Guid UnionId { get; set; }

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

    public DateTime? OperatorBirthDate { get; set; }

    [MaxLength(20)]
    public string? OperatorPhoneNumber { get; set; }

    [MaxLength(500)]
    public string? BusinessUnitAddress { get; set; }

    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public Guid? NeighborhoodConstantId { get; set; }
    public Guid? MunicipalDistrictConstantId { get; set; }
    public Guid? InspectionReasonConstantId { get; set; }
    public string? CurrentStatus { get; set; }
    public bool? HasLicense { get; set; }
    [MaxLength(100)]
    public string? LicenseNumber { get; set; }
    public string? LicenseFileUrl { get; set; }
    public DateTime? GraceEndDate { get; set; }
    [MaxLength(50)]
    public string? SimbaTrackingCode { get; set; }
    public bool? HasNonCooperation { get; set; }
    public bool? HasNoSignboard { get; set; }
    public bool? IsWarningExpired { get; set; }
}
