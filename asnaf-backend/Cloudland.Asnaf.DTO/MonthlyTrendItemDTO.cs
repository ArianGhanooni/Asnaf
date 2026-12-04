namespace Cloudland.Asnaf.DTO;

public sealed class MonthlyTrendItemDTO
{
    public string Month { get; set; } = string.Empty;
    public int MissionCount { get; set; }
    public int SealCount { get; set; }
}
