using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Cloudland.APM.Models;

namespace Cloudland.Asnaf.Models;

[Table("tblBaseProfile")]
public class BaseProfile : BaseModel<Guid>
{
    [MaxLength(500)]
    public string? AvatarUrl { get; set; }

    [Required]
    [MaxLength(10)]
    public string NationalCode { get; set; } = string.Empty;

    [Required]
    public Guid FusionUserId { get; set; }

    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;

    public virtual UserInspector? UserInspector { get; set; }
    public virtual UserUnion? UserUnion { get; set; }
    public virtual UserRoom? UserRoom { get; set; }
    public virtual UserAdmin? UserAdmin { get; set; }
    public virtual ICollection<Mission> Missions { get; set; } = [];
}
