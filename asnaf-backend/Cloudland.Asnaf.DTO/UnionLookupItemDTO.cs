namespace Cloudland.Asnaf.DTO;

public sealed class UnionLookupItemDTO
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ConstantValue { get; set; } = string.Empty;
    public int Priority { get; set; }
    public string? Color { get; set; }
    public string? Icon { get; set; }
}

