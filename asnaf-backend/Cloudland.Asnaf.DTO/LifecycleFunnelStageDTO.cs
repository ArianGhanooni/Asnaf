namespace Cloudland.Asnaf.DTO;

public sealed class LifecycleFunnelStageDTO
{
    public string StageKey { get; set; } = string.Empty;
    public string StageTitle { get; set; } = string.Empty;
    public int CasesCount { get; set; }
    public double ConversionPercent { get; set; }
    public int AvgDurationHours { get; set; }
}
