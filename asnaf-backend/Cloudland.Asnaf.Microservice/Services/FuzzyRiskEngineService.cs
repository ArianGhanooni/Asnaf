using Cloudland.APM.ShareObjects.Common;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Models;

namespace Cloudland.Asnaf.Microservice.Services;

public sealed class FuzzyRiskEngineService(
    IFuzzyRiskConfigProvider configProvider) : IFuzzyRiskEngineService
{
    public Task<FuzzyRiskSettingsDTO> GetSettingsAsync(CancellationToken ct = default)
        => configProvider.GetSettingsAsync(ct);

    public async Task<FuzzyRiskEvaluationDTO> EvaluateAsync(FuzzyRiskInputDTO input, CancellationToken ct = default)
    {
        var settings = await configProvider.GetSettingsAsync(ct);
        return Evaluate(input, settings);
    }

    public async Task<FuzzyRiskEvaluationDTO> EvaluateShopAsync(
        Shop shop,
        IEnumerable<Trace>? traces = null,
        DateTime? nowUtc = null,
        CancellationToken ct = default)
    {
        var settings = await configProvider.GetSettingsAsync(ct);
        return EvaluateShop(shop, settings, traces, nowUtc);
    }

    public async Task<FuzzyRiskEvaluationDTO> ApplyEvaluationToShopAsync(
        Shop shop,
        IEnumerable<Trace>? traces = null,
        DateTime? nowUtc = null,
        CancellationToken ct = default)
    {
        var settings = await configProvider.GetSettingsAsync(ct);
        return ApplyEvaluationToShop(shop, settings, traces, nowUtc);
    }

    public FuzzyRiskEvaluationDTO Evaluate(FuzzyRiskInputDTO input, FuzzyRiskSettingsDTO settings)
    {
        var x1 = input.NoLicense ? 1.0 : 0.0;
        const double x2 = 0.0; // Simba complaints count removed from all calculations
        var x3 = input.HasNonCooperation ? 1.0 : 0.0;
        var x4 = input.HasNoSignboard ? 1.0 : 0.0;
        var x5 = input.WarningExpiryDegree.HasValue
            ? Math.Clamp(input.WarningExpiryDegree.Value, 0.0, 1.0)
            : (input.IsWarningExpired ? 1.0 : 0.0);

        var muNone = Math.Max(0.0, 1.0 - x2);
        var muAtLeastOne = Math.Min(1.0, Math.Max(0.0, x2));
        var muLow = Math.Max(0.0, Math.Min(x2, (3.0 - x2) / 2.0));
        var muHigh = Math.Clamp(x2 - 1.0, 0.0, 1.0);

        var w1 = x3;
        var w2 = x5;
        var w3 = Math.Min(x1, Math.Min(muAtLeastOne, Math.Max(x3, x5)));
        var w4 = Math.Min(x1, muAtLeastOne);
        var w5 = muHigh;
        var w6 = Math.Min(x4, x1);

        var w7a = Math.Min(x1, Math.Min(muNone, Math.Min(1.0 - x3, Math.Min(1.0 - x4, 1.0 - x5))));
        var w7b = Math.Min(1.0 - x1, muLow);
        var w7c = Math.Min(1.0 - x1, x4);
        var w7 = Math.Max(w7a, Math.Max(w7b, w7c));

        var w8 = Math.Min(1.0 - x1, Math.Min(muNone, Math.Min(1.0 - x3, Math.Min(1.0 - x4, 1.0 - x5))));

        var rule2Action = w2 >= settings.Rule2ImmediateThreshold
            ? settings.ActionRule2
            : settings.ActionRule2Near;

        var candidateRules = new (string Code, string Title, string Tier, double Weight, double Center, string Action)[]
        {
            ("RULE_1_NON_COOPERATION", settings.Rule1Title, "critical", w1, settings.Rule1CenterNonCoop, settings.ActionRule1),
            ("RULE_2_WARNING_EXPIRED", settings.Rule2Title, "critical", w2, settings.Rule2CenterExpired, rule2Action),
            ("RULE_3_CRITICAL_COMPOUND", settings.Rule3Title, "critical", w3, settings.Rule3CenterCompound, settings.ActionRule3),
            ("RULE_4_UNLICENSED_WITH_SIMBA", settings.Rule4Title, "high", w4, settings.Rule4CenterUnlicensedSimba, settings.ActionRule4),
            ("RULE_5_MULTIPLE_SIMBA", settings.Rule5Title, "high", w5, settings.Rule5BaseMultiSimba + Math.Min(settings.Rule5MaxSimbaBonus, x2), settings.ActionRule5),
            ("RULE_6_UNLICENSED_NO_SIGN", settings.Rule6Title, "high", w6, settings.Rule6CenterUnlicensedNoSign, settings.ActionRule6),
            ("RULE_7_MEDIUM_BASE", settings.Rule7Title, "medium", w7, settings.Rule7CenterMedium, settings.ActionRule7),
            ("RULE_8_LOW_NORMAL", settings.Rule8Title, "low", w8, settings.Rule8CenterLow, settings.ActionRule8)
        };

        var activeRules = candidateRules
            .Where(r => r.Weight > 0.0)
            .OrderByDescending(r => r.Weight * r.Center)
            .ThenByDescending(r => r.Center)
            .ToList();

        if (activeRules.Count == 0)
        {
            var defaultScore = Math.Clamp((int)Math.Round(settings.Rule8CenterLow, MidpointRounding.AwayFromZero), 0, 100);
            var (defaultLevel, defaultTitle) = MapScoreToLevel(defaultScore, settings);
            return new FuzzyRiskEvaluationDTO
            {
                Score = defaultScore,
                Level = defaultLevel,
                LevelTitlePersian = defaultTitle,
                TriggeredRules = [settings.Rule8Title],
                RecommendedAction = settings.ActionRule8,
                EffectiveWarningExpiryDegree = x5
            };
        }

        var dominant = activeRules[0];
        var baseScore = dominant.Weight * dominant.Center;

        var (dominantTier, tierCeiling) =
            baseScore <= settings.ThresholdLowMax ? ("low", (double)settings.ThresholdLowMax)
            : baseScore <= settings.ThresholdMediumMax ? ("medium", (double)settings.ThresholdMediumMax)
            : baseScore <= settings.ThresholdHighMax ? ("high", (double)settings.ThresholdHighMax)
            : ("critical", 100.0);

        var sameTierCount = activeRules.Count(r => r.Weight >= settings.SynergyMinWeight && r.Tier == dominantTier);
        var finalRaw = sameTierCount > 1
            ? Math.Min(tierCeiling, baseScore + (sameTierCount - 1) * settings.SynergyBonusPerRule)
            : baseScore;

        var score = Math.Clamp((int)Math.Round(finalRaw, MidpointRounding.AwayFromZero), 0, 100);
        var (level, levelTitle) = MapScoreToLevel(score, settings);

        return new FuzzyRiskEvaluationDTO
        {
            Score = score,
            Level = level,
            LevelTitlePersian = levelTitle,
            TriggeredRules = activeRules.Select(r => r.Title).ToList(),
            RecommendedAction = dominant.Action,
            EffectiveWarningExpiryDegree = x5
        };
    }

    public FuzzyRiskEvaluationDTO EvaluateShop(
        Shop shop,
        FuzzyRiskSettingsDTO settings,
        IEnumerable<Trace>? traces = null,
        DateTime? nowUtc = null)
    {
        var status = (shop.CurrentStatus ?? string.Empty).Trim();
        var isLicensed = string.Equals(status, "licensed", StringComparison.OrdinalIgnoreCase) || shop.HasLicense;
        var noLicense = !isLicensed;

        var hasNoSignboard = shop.HasNoSignboard
            || ContainsNoSignPhrase(shop.BusinessUnitName, settings)
            || ContainsNoSignPhrase(shop.desc, settings);

        var expiryDegree = ComputeWarningExpiryDegree(shop, status, settings, traces, nowUtc ?? DateTime.UtcNow);

        return Evaluate(new FuzzyRiskInputDTO
        {
            NoLicense = noLicense,
            HasNonCooperation = shop.HasNonCooperation,
            HasNoSignboard = hasNoSignboard,
            IsWarningExpired = expiryDegree >= 1.0,
            WarningExpiryDegree = expiryDegree
        }, settings);
    }

    public FuzzyRiskEvaluationDTO ApplyEvaluationToShop(
        Shop shop,
        FuzzyRiskSettingsDTO settings,
        IEnumerable<Trace>? traces = null,
        DateTime? nowUtc = null)
    {

        if (!shop.HasNoSignboard && (ContainsNoSignPhrase(shop.BusinessUnitName, settings) || ContainsNoSignPhrase(shop.desc, settings)))
        {
            shop.HasNoSignboard = true;
        }

        var evaluation = EvaluateShop(shop, settings, traces, nowUtc);
        var status = (shop.CurrentStatus ?? string.Empty).Trim();
        if (ContainsStatus(settings.ClosedStatuses, status))
        {
            shop.IsWarningExpired = false;
        }
        else if (evaluation.EffectiveWarningExpiryDegree >= 1.0)
        {
            shop.IsWarningExpired = true;
        }

        shop.RiskScore = evaluation.Score;
        shop.RiskLevel = evaluation.Level;
        shop.RiskActionRecommendation = evaluation.RecommendedAction;

        return evaluation;
    }

    private static double ComputeWarningExpiryDegree(
        Shop shop,
        string status,
        FuzzyRiskSettingsDTO settings,
        IEnumerable<Trace>? traces,
        DateTime utcNow)
    {
        if (ContainsStatus(settings.ClosedStatuses, status))
            return 0.0;

        if (shop.IsWarningExpired || ContainsStatus(settings.ImmediateCriticalStatuses, status))
            return 1.0;

        double? slaHours = ContainsStatus(settings.Warning72hStatuses, status)
            ? settings.SlaWarning72hHours
            : (ContainsStatus(settings.Amaken240hStatuses, status) ? settings.SlaAmaken240hHours : null);

        if (!slaHours.HasValue || slaHours.Value <= 0.0)
            return 0.0;

        var matchingTrace = traces?
            .Where(t => !t.hidden && string.Equals(t.MissionStatus, status, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(t => t.CreateAt)
            .FirstOrDefault();

        var enteredAtUtc = matchingTrace?.CreateAt
            ?? (shop.LastModifiedAt != default ? shop.LastModifiedAt : shop.CreateAt);

        if (enteredAtUtc == default)
            return 0.0;

        var elapsedHours = Math.Max(0.0, (utcNow - enteredAtUtc).TotalHours);
        var rampStart = Math.Clamp(settings.SlaRampStartRatio, 0.0, 0.999);
        return Math.Clamp((elapsedHours - rampStart * slaHours.Value) / ((1.0 - rampStart) * slaHours.Value), 0.0, 1.0);
    }

    private static bool ContainsNoSignPhrase(string? text, FuzzyRiskSettingsDTO settings)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        var clean = text.CleanPersianText();
        return settings.NoSignKeywords.Any(keyword =>
            !string.IsNullOrWhiteSpace(keyword)
            && clean.Contains(keyword.CleanPersianText(), StringComparison.OrdinalIgnoreCase));
    }

    private static bool ContainsStatus(IReadOnlyCollection<string> statuses, string status)
    {
        if (string.IsNullOrWhiteSpace(status)) return false;
        return statuses.Any(s => string.Equals(s, status, StringComparison.OrdinalIgnoreCase));
    }

    private static (string Level, string Title) MapScoreToLevel(int score, FuzzyRiskSettingsDTO settings)
    {
        if (score <= settings.ThresholdLowMax) return ("low", settings.LevelLabelLow);
        if (score <= settings.ThresholdMediumMax) return ("medium", settings.LevelLabelMedium);
        if (score <= settings.ThresholdHighMax) return ("high", settings.LevelLabelHigh);
        return ("critical", settings.LevelLabelCritical);
    }
}
