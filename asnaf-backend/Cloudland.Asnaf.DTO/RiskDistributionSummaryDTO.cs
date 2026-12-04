namespace Cloudland.Asnaf.DTO;

public sealed class RiskDistributionSummaryDTO
{
    public int TotalEvaluatedShops { get; set; }
    public int CriticalCount { get; set; }
    public int HighCount { get; set; }
    public int MediumCount { get; set; }
    public int LowCount { get; set; }
    public double AverageRiskScore { get; set; }
    public List<RiskDistributionItemDTO> ByUnion { get; set; } = [];
    public List<RiskDistributionItemDTO> ByNeighborhood { get; set; } = [];
}
