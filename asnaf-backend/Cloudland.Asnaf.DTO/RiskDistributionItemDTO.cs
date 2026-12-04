namespace Cloudland.Asnaf.DTO;

public sealed class RiskDistributionItemDTO
{
    public string GroupName { get; set; } = string.Empty;
    public int TotalCount { get; set; }
    public int CriticalCount { get; set; }
    public int HighCount { get; set; }
    public int MediumCount { get; set; }
    public int LowCount { get; set; }
    public double AverageRiskScore { get; set; }
}
