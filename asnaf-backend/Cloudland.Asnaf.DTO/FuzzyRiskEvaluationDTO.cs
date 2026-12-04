namespace Cloudland.Asnaf.DTO;

public sealed class FuzzyRiskEvaluationDTO
{
    public int Score { get; set; }
    public string Level { get; set; } = "low";
    public string LevelTitlePersian { get; set; } = string.Empty;
    public List<string> TriggeredRules { get; set; } = [];
    public string RecommendedAction { get; set; } = string.Empty;
    public double EffectiveWarningExpiryDegree { get; set; }
}
