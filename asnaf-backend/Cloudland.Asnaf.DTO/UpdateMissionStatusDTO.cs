using System.ComponentModel.DataAnnotations;

namespace Cloudland.Asnaf.DTO;

public sealed class UpdateMissionStatusDTO
{
    public Guid? MissionId { get; set; }

    [Required]
    [MaxLength(50)]
    public string MissionStatus { get; set; } = string.Empty;

    public string? Desc { get; set; }
    public bool? HasLicense { get; set; }
    [MaxLength(50)]
    public string? SimbaTrackingCode { get; set; }
    public bool? HasNonCooperation { get; set; }
    public bool? HasNoSignboard { get; set; }
    public bool? IsWarningExpired { get; set; }
}
