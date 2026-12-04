using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Cloudland.APM.Models;

namespace Cloudland.Asnaf.Models;

[Table("tblUnion")]
public class Union : BaseModel<Guid>
{
    [Required]
    [MaxLength(200)]
    public string OfficialName { get; set; } = string.Empty;

    public Guid? UnionCategoryConstantId { get; set; }

    [MaxLength(100)]
    public string? PresidentName { get; set; }

    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    public virtual ICollection<UserInspector> UserInspectors { get; set; } = [];
    public virtual ICollection<UserUnion> UserUnions { get; set; } = [];
    public virtual ICollection<Shop> Shops { get; set; } = [];
    public virtual ICollection<Mission> Missions { get; set; } = [];
}
