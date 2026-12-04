using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Cloudland.APM.Models;

namespace Cloudland.Asnaf.Models;

[Table("tblTrace")]
public class Trace : BaseModel<Guid>
{
    public Guid MissionId { get; set; }
    public virtual Mission? Mission { get; set; }

    [Required]
    [MaxLength(50)]
    public string MissionStatus { get; set; } = string.Empty;

    public Guid? MissionStatusConstantId { get; set; }
}
