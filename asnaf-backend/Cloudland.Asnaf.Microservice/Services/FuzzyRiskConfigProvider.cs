using System.Globalization;
using System.Text.Json;
using Cloudland.APM.Models;
using Cloudland.Asnaf.DTO;
using EntityFrameworkCore.Repository.Interfaces;
using Microsoft.Extensions.Caching.Distributed;

namespace Cloudland.Asnaf.Microservice.Services;

public sealed class FuzzyRiskConfigProvider(
    IRepository<Constant> constantRepository,
    IDistributedCache distributedCache,
    ILogger<FuzzyRiskConfigProvider> logger) : IFuzzyRiskConfigProvider
{
    private const string CacheKey = "asnaf:fuzzy-risk-settings";
    private const string RootConstantCode = "FUZZY_RISK_SETTINGS";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(60);

    public async Task<FuzzyRiskSettingsDTO> GetSettingsAsync(CancellationToken ct = default)
    {
        try
        {
            var cachedJson = await distributedCache.GetStringAsync(CacheKey, ct);
            if (!string.IsNullOrWhiteSpace(cachedJson))
            {
                var cached = JsonSerializer.Deserialize<FuzzyRiskSettingsDTO>(cachedJson);
                if (cached is not null) return cached;
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Distributed cache read failed for {CacheKey}; falling back to database.", CacheKey);
        }

        var rootQuery = constantRepository.SingleResultQuery()
            .AndFilter(c => !c.hidden && !c.Disabled && c.ParentId == null && c.ConstantValue == RootConstantCode);
        var root = await constantRepository.SingleOrDefaultAsync(rootQuery, ct)
            ?? throw new InvalidOperationException($"تنظیمات ریشه '{RootConstantCode}' در جدول tblConstant یافت نشد.");

        var childrenQuery = constantRepository.MultipleResultQuery()
            .AndFilter(c => !c.hidden && !c.Disabled && c.ParentId == root.Id);
        var children = await constantRepository.SearchAsync(childrenQuery, ct);

        var byKey = new Dictionary<string, Constant>(StringComparer.OrdinalIgnoreCase);
        foreach (var child in children)
        {
            var key = !string.IsNullOrWhiteSpace(child.desc) ? child.desc.Trim() : (child.title?.Trim() ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(key))
            {
                byKey[key] = child;
            }
        }

        var settings = new FuzzyRiskSettingsDTO
        {
            SlaWarning72hHours = GetDouble(byKey, "FUZZY_SLA_WARNING_72H_HOURS"),
            SlaAmaken240hHours = GetDouble(byKey, "FUZZY_SLA_AMAKEN_240H_HOURS"),
            SlaRampStartRatio = GetDouble(byKey, "FUZZY_SLA_RAMP_START_RATIO"),
            MaxSimbaComplaints = GetInt(byKey, "FUZZY_MAX_SIMBA_COMPLAINTS"),
            ThresholdLowMax = GetInt(byKey, "FUZZY_THRESHOLD_LOW_MAX"),
            ThresholdMediumMax = GetInt(byKey, "FUZZY_THRESHOLD_MEDIUM_MAX"),
            ThresholdHighMax = GetInt(byKey, "FUZZY_THRESHOLD_HIGH_MAX"),
            SynergyBonusPerRule = GetDouble(byKey, "FUZZY_SYNERGY_BONUS_PER_RULE"),
            SynergyMinWeight = GetDouble(byKey, "FUZZY_SYNERGY_MIN_WEIGHT"),
            Rule2ImmediateThreshold = GetDouble(byKey, "FUZZY_RULE2_IMMEDIATE_THRESHOLD"),
            Rule5MaxSimbaBonus = GetDouble(byKey, "FUZZY_RULE5_MAX_SIMBA_BONUS"),

            Rule1CenterNonCoop = GetDouble(byKey, "FUZZY_RULE1_CENTER_NON_COOP"),
            Rule2CenterExpired = GetDouble(byKey, "FUZZY_RULE2_CENTER_EXPIRED"),
            Rule3CenterCompound = GetDouble(byKey, "FUZZY_RULE3_CENTER_COMPOUND"),
            Rule4CenterUnlicensedSimba = GetDouble(byKey, "FUZZY_RULE4_CENTER_UNLICENSED_SIMBA"),
            Rule5BaseMultiSimba = GetDouble(byKey, "FUZZY_RULE5_BASE_MULTI_SIMBA"),
            Rule6CenterUnlicensedNoSign = GetDouble(byKey, "FUZZY_RULE6_CENTER_UNLICENSED_NOSIGN"),
            Rule7CenterMedium = GetDouble(byKey, "FUZZY_RULE7_CENTER_MEDIUM"),
            Rule8CenterLow = GetDouble(byKey, "FUZZY_RULE8_CENTER_LOW"),

            Rule1Title = GetJsonString(byKey, "FUZZY_RULE1_CENTER_NON_COOP", "title"),
            Rule2Title = GetJsonString(byKey, "FUZZY_RULE2_CENTER_EXPIRED", "title"),
            Rule3Title = GetJsonString(byKey, "FUZZY_RULE3_CENTER_COMPOUND", "title"),
            Rule4Title = GetJsonString(byKey, "FUZZY_RULE4_CENTER_UNLICENSED_SIMBA", "title"),
            Rule5Title = GetJsonString(byKey, "FUZZY_RULE5_BASE_MULTI_SIMBA", "title"),
            Rule6Title = GetJsonString(byKey, "FUZZY_RULE6_CENTER_UNLICENSED_NOSIGN", "title"),
            Rule7Title = GetJsonString(byKey, "FUZZY_RULE7_CENTER_MEDIUM", "title"),
            Rule8Title = GetJsonString(byKey, "FUZZY_RULE8_CENTER_LOW", "title"),

            ActionRule1 = GetString(byKey, "FUZZY_ACTION_RULE1"),
            ActionRule2 = GetString(byKey, "FUZZY_ACTION_RULE2"),
            ActionRule2Near = GetString(byKey, "FUZZY_ACTION_RULE2_NEAR"),
            ActionRule3 = GetString(byKey, "FUZZY_ACTION_RULE3"),
            ActionRule4 = GetString(byKey, "FUZZY_ACTION_RULE4"),
            ActionRule5 = GetString(byKey, "FUZZY_ACTION_RULE5"),
            ActionRule6 = GetString(byKey, "FUZZY_ACTION_RULE6"),
            ActionRule7 = GetString(byKey, "FUZZY_ACTION_RULE7"),
            ActionRule8 = GetString(byKey, "FUZZY_ACTION_RULE8"),

            NoSignKeywords = GetString(byKey, "FUZZY_NO_SIGN_KEYWORDS")
                .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList(),

            LevelLabelLow = GetString(byKey, "FUZZY_LEVEL_LABEL_LOW"),
            LevelLabelMedium = GetString(byKey, "FUZZY_LEVEL_LABEL_MEDIUM"),
            LevelLabelHigh = GetString(byKey, "FUZZY_LEVEL_LABEL_HIGH"),
            LevelLabelCritical = GetString(byKey, "FUZZY_LEVEL_LABEL_CRITICAL"),

            ClosedStatuses = GetJsonStringArray(byKey, "FUZZY_STATUS_GROUPS", "closed"),
            ImmediateCriticalStatuses = GetJsonStringArray(byKey, "FUZZY_STATUS_GROUPS", "immediateCritical"),
            Warning72hStatuses = GetJsonStringArray(byKey, "FUZZY_STATUS_GROUPS", "warning72h"),
            Amaken240hStatuses = GetJsonStringArray(byKey, "FUZZY_STATUS_GROUPS", "amaken240h")
        };

        try
        {
            await distributedCache.SetStringAsync(
                CacheKey,
                JsonSerializer.Serialize(settings),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = CacheDuration },
                ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Distributed cache write failed for {CacheKey}.", CacheKey);
        }
        return settings;
    }

    private static Constant GetRequired(IReadOnlyDictionary<string, Constant> map, string key)
    {
        if (!map.TryGetValue(key, out var constant))
        {
            throw new InvalidOperationException($"کلید پیکربندی '{key}' زیر ریشه '{RootConstantCode}' در جدول tblConstant یافت نشد.");
        }
        return constant;
    }

    private static string GetString(IReadOnlyDictionary<string, Constant> map, string key)
    {
        var value = GetRequired(map, key).ConstantValue;
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"مقدار کلید پیکربندی '{key}' در جدول tblConstant خالی است.");
        }
        return value.Trim();
    }

    private static double GetDouble(IReadOnlyDictionary<string, Constant> map, string key)
    {
        var raw = GetString(map, key);
        if (!double.TryParse(raw, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var parsed))
        {
            throw new InvalidOperationException($"مقدار عددی نامعتبر '{raw}' برای کلید '{key}' در tblConstant.");
        }
        return parsed;
    }

    private static int GetInt(IReadOnlyDictionary<string, Constant> map, string key)
    {
        var raw = GetString(map, key);
        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
        {
            throw new InvalidOperationException($"مقدار صحیح نامعتبر '{raw}' برای کلید '{key}' در tblConstant.");
        }
        return parsed;
    }

    private static string GetJsonString(IReadOnlyDictionary<string, Constant> map, string constantKey, string jsonProperty)
    {
        var item = GetRequired(map, constantKey);
        if (string.IsNullOrWhiteSpace(item.JsonData))
        {
            return item.title ?? constantKey;
        }

        using var doc = JsonDocument.Parse(item.JsonData);
        if (doc.RootElement.TryGetProperty(jsonProperty, out var prop) && prop.ValueKind == JsonValueKind.String)
        {
            var str = prop.GetString();
            if (!string.IsNullOrWhiteSpace(str))
            {
                return str.Trim();
            }
        }
        return item.title ?? constantKey;
    }

    private static List<string> GetJsonStringArray(IReadOnlyDictionary<string, Constant> map, string constantKey, string jsonProperty)
    {
        var item = GetRequired(map, constantKey);
        if (string.IsNullOrWhiteSpace(item.JsonData))
        {
            throw new InvalidOperationException($"فیلد JsonData برای '{constantKey}' در tblConstant خالی است.");
        }

        using var doc = JsonDocument.Parse(item.JsonData);
        if (!doc.RootElement.TryGetProperty(jsonProperty, out var prop) || prop.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException($"آرایه '{jsonProperty}' در JsonData کلید '{constantKey}' یافت نشد.");
        }

        var result = new List<string>();
        foreach (var el in prop.EnumerateArray())
        {
            var val = el.GetString()?.Trim();
            if (!string.IsNullOrWhiteSpace(val))
            {
                result.Add(val);
            }
        }
        return result;
    }
}
