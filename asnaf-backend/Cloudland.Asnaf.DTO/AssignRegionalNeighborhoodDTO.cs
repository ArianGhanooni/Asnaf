namespace Cloudland.Asnaf.DTO;

public sealed class AssignRegionalNeighborhoodDTO
{
    public Guid? NeighborhoodConstantId { get; set; }

    public List<Guid> NeighborhoodConstantIds { get; set; } = [];

    public Guid? MunicipalDistrictConstantId { get; set; }

    public Guid? InspectorBaseProfileId { get; set; }

    public List<Guid> InspectorBaseProfileIds { get; set; } = [];

    public Guid? UnionId { get; set; }

    public Guid? PriorityConstantId { get; set; }

    public string? MissionDatePersian { get; set; }
    public string? MissionEndDatePersian { get; set; }
    public string? MissionTime { get; set; }
    public string? Title { get; set; }
    public string? Desc { get; set; }
}
