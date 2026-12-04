using System.ComponentModel.DataAnnotations;

namespace Cloudland.Asnaf.DTO;

public sealed class CreateMissionDTO
{
    [Required]
    public Guid InspectorBaseProfileId { get; set; }

    [Required]
    public Guid UnionId { get; set; }

    public Guid? ShopId { get; set; }

    [Required]
    public Guid NeighborhoodConstantId { get; set; }

    [Required]
    public Guid MunicipalDistrictConstantId { get; set; }

    [Required]
    public Guid PriorityConstantId { get; set; }

    public string? Title { get; set; }
    public string? Desc { get; set; }
}
