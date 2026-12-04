namespace Cloudland.Asnaf.DTO;

public sealed class CreateUnionDTO
{
    public string OfficialName { get; set; } = string.Empty;
    public Guid UnionCategoryConstantId { get; set; }
    public string PresidentName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? Desc { get; set; }
}

