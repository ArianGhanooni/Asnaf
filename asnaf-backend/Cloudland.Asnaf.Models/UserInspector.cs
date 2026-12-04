using System.ComponentModel.DataAnnotations.Schema;
using Cloudland.APM.Models;

namespace Cloudland.Asnaf.Models;

[Table("tblUserInspector")]
public class UserInspector : BaseModel<Guid>
{
    public int Score { get; set; }

    public Guid UnionId { get; set; }
    public virtual Union? Union { get; set; }

    public Guid BaseProfileId { get; set; }
    public virtual BaseProfile? BaseProfile { get; set; }

    public double? LastLatitude { get; set; }
    public double? LastLongitude { get; set; }
    public DateTime? LastLocationAt { get; set; }
}

