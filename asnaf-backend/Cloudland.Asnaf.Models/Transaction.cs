using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Cloudland.APM.Models;

namespace Cloudland.Asnaf.Models;

[Table("tblTransaction")]
public class Transaction : BaseModel<Guid>
{
    [Required]
    [MaxLength(100)]
    public string PaymentCode { get; set; } = string.Empty;

    public Guid MissionId { get; set; }
    public virtual Mission? Mission { get; set; }
}

