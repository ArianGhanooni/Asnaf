namespace Cloudland.Asnaf.DTO;

public sealed class DashboardOverviewDTO
{
    public int TotalShops { get; set; }
    public int ActiveMissions { get; set; }
    public int Warnings72hCount { get; set; }
    public int SealOrderedCount { get; set; }
    public int SealedCount { get; set; }
    public int DismissedOrUnsealedCount { get; set; }
    public Dictionary<string, int> NeighborhoodHeatCounts { get; set; } = new();
    public Dictionary<string, int> UnionBreakdown { get; set; } = new();
    public List<MonthlyTrendItemDTO> MonthlyTrends { get; set; } = [];
}
