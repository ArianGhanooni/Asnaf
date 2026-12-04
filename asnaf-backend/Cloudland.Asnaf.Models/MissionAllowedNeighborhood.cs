using System.ComponentModel.DataAnnotations.Schema;
using Cloudland.APM.Models;

namespace Cloudland.Asnaf.Models;

[Table("tblMissionAllowedNeighborhood")]
public class MissionAllowedNeighborhood : BaseModel<Guid>
{
    public Guid MissionId { get; set; }
    public virtual Mission? Mission { get; set; }

    public Guid NeighborhoodConstantId { get; set; }
}

