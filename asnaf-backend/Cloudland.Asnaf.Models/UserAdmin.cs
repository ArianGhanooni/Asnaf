using System.ComponentModel.DataAnnotations.Schema;
using Cloudland.APM.Models;

namespace Cloudland.Asnaf.Models;

[Table("tblUserAdmin")]
public class UserAdmin : BaseModel<Guid>
{
    public Guid BaseProfileId { get; set; }
    public virtual BaseProfile? BaseProfile { get; set; }
}

