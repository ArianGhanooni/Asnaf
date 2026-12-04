using System.ComponentModel.DataAnnotations.Schema;
using Cloudland.APM.Models;

namespace Cloudland.Asnaf.Models;

[Table("tblMission")]
public class Mission : BaseModel<Guid>
{
    public Guid BaseProfileId { get; set; }
    public virtual BaseProfile? BaseProfile { get; set; }

    public Guid UnionId { get; set; }
    public virtual Union? Union { get; set; }

    public Guid MunicipalDistrictConstantId { get; set; }

    public Guid NeighborhoodConstantId { get; set; }

    public Guid PriorityConstantId { get; set; }

    public DateTime? MissionDate { get; set; }

    public DateTime? MissionEndDate { get; set; }

    public Guid? ParentMissionId { get; set; }
    public virtual Mission? ParentMission { get; set; }
    public virtual ICollection<Mission> ChildMissions { get; set; } = [];

    public virtual ICollection<Shop> Shops { get; set; } = [];
    public virtual ICollection<MissionAllowedNeighborhood> AllowedNeighborhoods { get; set; } = [];
    public virtual ICollection<Trace> Traces { get; set; } = [];
    public virtual ICollection<Transaction> Transactions { get; set; } = [];
}
