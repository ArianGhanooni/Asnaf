using System.ComponentModel.DataAnnotations.Schema;
using Cloudland.APM.Models;

namespace Cloudland.Asnaf.Models;

[Table("tblUserUnion")]
public class UserUnion : BaseModel<Guid>
{
    public Guid UnionId { get; set; }
    public virtual Union? Union { get; set; }

    public Guid BaseProfileId { get; set; }
    public virtual BaseProfile? BaseProfile { get; set; }
}

