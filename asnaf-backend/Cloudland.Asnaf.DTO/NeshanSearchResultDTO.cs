namespace Cloudland.Asnaf.DTO;

public sealed class NeshanSearchResultDTO
{
    public int Count { get; set; }
    public List<NeshanSearchItemDTO> Items { get; set; } = [];
}
