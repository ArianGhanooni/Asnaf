using System.ComponentModel.DataAnnotations;

namespace Cloudland.Asnaf.DTO;

public sealed class CreateFieldInspectionDTO
{
    public Guid? InspectorBaseProfileId { get; set; }

    [Required]
    public Guid UnionId { get; set; }

    public Guid? PriorityConstantId { get; set; }

    public Guid? NeighborhoodConstantId { get; set; }
    public Guid? MunicipalDistrictConstantId { get; set; }
    public Guid? InspectionReasonConstantId { get; set; }

    // Shop info – if ShopId is null, a new shop record is created
    public Guid? ShopId { get; set; }
    public Guid? MissionId { get; set; }
    public string? BusinessUnitName { get; set; }
    public string? OperatorFirstName { get; set; }
    public string? OperatorLastName { get; set; }
    public string? OperatorNationalCode { get; set; }
    public DateTime? OperatorBirthDate { get; set; }
    public string? OperatorBirthDatePersian { get; set; }
    public string? OperatorPhoneNumber { get; set; }
    public string? BusinessUnitAddress { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    public string? Title { get; set; }
    public string? Desc { get; set; }
    public bool? HasLicense { get; set; }
    [MaxLength(50)]
    public string? SimbaTrackingCode { get; set; }
    public bool? HasNonCooperation { get; set; }
    public bool? HasNoSignboard { get; set; }
    public bool? IsWarningExpired { get; set; }
}
