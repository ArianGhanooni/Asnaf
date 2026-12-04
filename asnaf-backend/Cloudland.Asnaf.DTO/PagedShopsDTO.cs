namespace Cloudland.Asnaf.DTO;

public sealed class PagedShopsDTO
{
    public List<ShopDTO> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public int TotalPages { get; set; } = 1;
}
