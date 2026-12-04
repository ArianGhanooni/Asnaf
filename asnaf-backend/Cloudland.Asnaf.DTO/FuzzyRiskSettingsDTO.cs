namespace Cloudland.Asnaf.DTO;

public sealed class FuzzyRiskSettingsDTO
{
    public double SlaWarning72hHours { get; set; }
    public double SlaAmaken240hHours { get; set; }
    public double SlaRampStartRatio { get; set; }
    public int MaxSimbaComplaints { get; set; }
    public int ThresholdLowMax { get; set; }
    public int ThresholdMediumMax { get; set; }
    public int ThresholdHighMax { get; set; }
    public double SynergyBonusPerRule { get; set; }
    public double SynergyMinWeight { get; set; }
    public double Rule2ImmediateThreshold { get; set; }
    public double Rule5MaxSimbaBonus { get; set; }

    public double Rule1CenterNonCoop { get; set; }
    public double Rule2CenterExpired { get; set; }
    public double Rule3CenterCompound { get; set; }
    public double Rule4CenterUnlicensedSimba { get; set; }
    public double Rule5BaseMultiSimba { get; set; }
    public double Rule6CenterUnlicensedNoSign { get; set; }
    public double Rule7CenterMedium { get; set; }
    public double Rule8CenterLow { get; set; }

    public string Rule1Title { get; set; } = string.Empty;
    public string Rule2Title { get; set; } = string.Empty;
    public string Rule3Title { get; set; } = string.Empty;
    public string Rule4Title { get; set; } = string.Empty;
    public string Rule5Title { get; set; } = string.Empty;
    public string Rule6Title { get; set; } = string.Empty;
    public string Rule7Title { get; set; } = string.Empty;
    public string Rule8Title { get; set; } = string.Empty;

    public string ActionRule1 { get; set; } = string.Empty;
    public string ActionRule2 { get; set; } = string.Empty;
    public string ActionRule2Near { get; set; } = string.Empty;
    public string ActionRule3 { get; set; } = string.Empty;
    public string ActionRule4 { get; set; } = string.Empty;
    public string ActionRule5 { get; set; } = string.Empty;
    public string ActionRule6 { get; set; } = string.Empty;
    public string ActionRule7 { get; set; } = string.Empty;
    public string ActionRule8 { get; set; } = string.Empty;

    public List<string> NoSignKeywords { get; set; } = [];

    public string LevelLabelLow { get; set; } = string.Empty;
    public string LevelLabelMedium { get; set; } = string.Empty;
    public string LevelLabelHigh { get; set; } = string.Empty;
    public string LevelLabelCritical { get; set; } = string.Empty;

    public List<string> ClosedStatuses { get; set; } = [];
    public List<string> ImmediateCriticalStatuses { get; set; } = [];
    public List<string> Warning72hStatuses { get; set; } = [];
    public List<string> Amaken240hStatuses { get; set; } = [];
}
