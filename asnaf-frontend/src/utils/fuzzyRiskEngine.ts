import type { ConstantDTO } from 'src/types/constants';
import type {
  FuzzyRiskEvaluation,
  FuzzyRiskInput,
  FuzzyRiskSettings,
  InspectionReasonMetadata,
  RiskLevel,
} from 'src/types/asnaf';

function clamp(value: number, min: number, max: number): number {
  return Math.min(max, Math.max(min, value));
}

function normalizePersianForMatch(text: string): string {
  return text
    .replaceAll('\u064a', '\u06cc')
    .replaceAll('\u0643', '\u06a9')
    .replace(/\u200c/g, ' ')
    .replace(/\s+/g, ' ')
    .trim()
    .toLowerCase();
}

export function resolveRiskLevelLabel(
  level: RiskLevel,
  settings?: FuzzyRiskSettings | null,
): string {
  if (settings) {
    switch (level) {
      case 'low':
        return settings.levelLabelLow;
      case 'medium':
        return settings.levelLabelMedium;
      case 'high':
        return settings.levelLabelHigh;
      case 'critical':
        return settings.levelLabelCritical;
    }
  }
  const fallbackMap: Record<RiskLevel, string> = {
    low: 'کم',
    medium: 'متوسط',
    high: 'بالا',
    critical: 'بحرانی',
  };
  return fallbackMap[level];
}

export function sortByRiskDesc<T extends { riskScore?: number | undefined }>(
  items: readonly T[],
): T[] {
  return [...items].sort((a, b) => (b.riskScore ?? 0) - (a.riskScore ?? 0));
}

function mapScoreToLevel(
  score: number,
  settings: FuzzyRiskSettings,
): { level: RiskLevel; title: string } {
  if (score <= settings.thresholdLowMax) {
    return { level: 'low', title: settings.levelLabelLow };
  }
  if (score <= settings.thresholdMediumMax) {
    return { level: 'medium', title: settings.levelLabelMedium };
  }
  if (score <= settings.thresholdHighMax) {
    return { level: 'high', title: settings.levelLabelHigh };
  }
  return { level: 'critical', title: settings.levelLabelCritical };
}

export function containsNoSignPhrase(
  text: string | null | undefined,
  settings?: FuzzyRiskSettings | null,
): boolean {
  if (!text || !settings || !Array.isArray(settings.noSignKeywords)) {
    return false;
  }
  const normalized = normalizePersianForMatch(text);
  if (!normalized) return false;
  return settings.noSignKeywords.some((kw) => {
    const cleanKw = normalizePersianForMatch(kw);
    return cleanKw.length > 0 && normalized.includes(cleanKw);
  });
}

export function parseInspectionReasonMetadata(constant: ConstantDTO): InspectionReasonMetadata {
  let shortTitle = constant.title;
  let defaultNoLicense = false;
  let defaultNonCooperation = false;
  let defaultNoSign = false;

  if (constant.jsonData && constant.jsonData.trim().length > 0) {
    try {
      const parsed = JSON.parse(constant.jsonData) as {
        shortTitle?: unknown;
        defaultNoLicense?: unknown;
        defaultNonCooperation?: unknown;
        defaultNoSign?: unknown;
      };
      if (typeof parsed.shortTitle === 'string' && parsed.shortTitle.trim().length > 0) {
        shortTitle = parsed.shortTitle.trim();
      }
      if (typeof parsed.defaultNoLicense === 'boolean') {
        defaultNoLicense = parsed.defaultNoLicense;
      }
      if (typeof parsed.defaultNonCooperation === 'boolean') {
        defaultNonCooperation = parsed.defaultNonCooperation;
      }
      if (typeof parsed.defaultNoSign === 'boolean') {
        defaultNoSign = parsed.defaultNoSign;
      }
    } catch {
      // Ignore invalid JsonData gracefully and keep constant title
    }
  }

  return {
    id: constant.id,
    title: constant.title,
    shortTitle,
    constantValue: constant.constantValue || '',
    defaultNoLicense,
    defaultNonCooperation,
    defaultNoSign,
  };
}

export function evaluateFuzzyRisk(
  input: FuzzyRiskInput,
  settings: FuzzyRiskSettings,
): FuzzyRiskEvaluation {
  const x1 = input.noLicense ? 1.0 : 0.0;
  const x2 = 0.0; // Simba complaints count removed from all calculations
  const x3 = input.hasNonCooperation ? 1.0 : 0.0;
  const x4 = input.hasNoSignboard ? 1.0 : 0.0;
  const x5 =
    typeof input.warningExpiryDegree === 'number'
      ? clamp(input.warningExpiryDegree, 0.0, 1.0)
      : input.isWarningExpired
        ? 1.0
        : 0.0;

  const muNone = Math.max(0.0, 1.0 - x2);
  const muAtLeastOne = Math.min(1.0, Math.max(0.0, x2));
  const muLow = Math.max(0.0, Math.min(x2, (3.0 - x2) / 2.0));
  const muHigh = clamp(x2 - 1.0, 0.0, 1.0);

  const w1 = x3;
  const w2 = x5;
  const w3 = Math.min(x1, Math.min(muAtLeastOne, Math.max(x3, x5)));
  const w4 = Math.min(x1, muAtLeastOne);
  const w5 = muHigh;
  const w6 = Math.min(x4, x1);

  const w7a = Math.min(x1, Math.min(muNone, Math.min(1.0 - x3, Math.min(1.0 - x4, 1.0 - x5))));
  const w7b = Math.min(1.0 - x1, muLow);
  const w7c = Math.min(1.0 - x1, x4);
  const w7 = Math.max(w7a, Math.max(w7b, w7c));

  const w8 = Math.min(1.0 - x1, Math.min(muNone, Math.min(1.0 - x3, Math.min(1.0 - x4, 1.0 - x5))));

  const rule2Action =
    w2 >= settings.rule2ImmediateThreshold ? settings.actionRule2 : settings.actionRule2Near;

  interface CandidateRule {
    code: string;
    title: string;
    tier: RiskLevel;
    weight: number;
    center: number;
    action: string;
  }

  const candidateRules: CandidateRule[] = [
    {
      code: 'RULE_1_NON_COOPERATION',
      title: settings.rule1Title,
      tier: 'critical',
      weight: w1,
      center: settings.rule1CenterNonCoop,
      action: settings.actionRule1,
    },
    {
      code: 'RULE_2_WARNING_EXPIRED',
      title: settings.rule2Title,
      tier: 'critical',
      weight: w2,
      center: settings.rule2CenterExpired,
      action: rule2Action,
    },
    {
      code: 'RULE_3_CRITICAL_COMPOUND',
      title: settings.rule3Title,
      tier: 'critical',
      weight: w3,
      center: settings.rule3CenterCompound,
      action: settings.actionRule3,
    },
    {
      code: 'RULE_4_UNLICENSED_WITH_SIMBA',
      title: settings.rule4Title,
      tier: 'high',
      weight: w4,
      center: settings.rule4CenterUnlicensedSimba,
      action: settings.actionRule4,
    },
    {
      code: 'RULE_5_MULTIPLE_SIMBA',
      title: settings.rule5Title,
      tier: 'high',
      weight: w5,
      center: settings.rule5BaseMultiSimba + Math.min(settings.rule5MaxSimbaBonus, x2),
      action: settings.actionRule5,
    },
    {
      code: 'RULE_6_UNLICENSED_NO_SIGN',
      title: settings.rule6Title,
      tier: 'high',
      weight: w6,
      center: settings.rule6CenterUnlicensedNoSign,
      action: settings.actionRule6,
    },
    {
      code: 'RULE_7_MEDIUM_BASE',
      title: settings.rule7Title,
      tier: 'medium',
      weight: w7,
      center: settings.rule7CenterMedium,
      action: settings.actionRule7,
    },
    {
      code: 'RULE_8_LOW_NORMAL',
      title: settings.rule8Title,
      tier: 'low',
      weight: w8,
      center: settings.rule8CenterLow,
      action: settings.actionRule8,
    },
  ];

  const activeRules = candidateRules
    .filter((r) => r.weight > 0.0)
    .sort((a, b) => {
      const prodDiff = b.weight * b.center - a.weight * a.center;
      if (prodDiff !== 0) return prodDiff;
      return b.center - a.center;
    });

  const dominant = activeRules[0];
  if (!dominant) {
    const defaultScore = clamp(Math.round(settings.rule8CenterLow), 0, 100);
    const mapped = mapScoreToLevel(defaultScore, settings);
    return {
      score: defaultScore,
      level: mapped.level,
      levelTitlePersian: mapped.title,
      triggeredRules: [settings.rule8Title],
      recommendedAction: settings.actionRule8,
      effectiveWarningExpiryDegree: x5,
    };
  }

  const baseScore = dominant.weight * dominant.center;

  let dominantTier: RiskLevel;
  let tierCeiling: number;
  if (baseScore <= settings.thresholdLowMax) {
    dominantTier = 'low';
    tierCeiling = settings.thresholdLowMax;
  } else if (baseScore <= settings.thresholdMediumMax) {
    dominantTier = 'medium';
    tierCeiling = settings.thresholdMediumMax;
  } else if (baseScore <= settings.thresholdHighMax) {
    dominantTier = 'high';
    tierCeiling = settings.thresholdHighMax;
  } else {
    dominantTier = 'critical';
    tierCeiling = 100.0;
  }

  const sameTierCount = activeRules.filter(
    (r) => r.weight >= settings.synergyMinWeight && r.tier === dominantTier,
  ).length;
  const finalRaw =
    sameTierCount > 1
      ? Math.min(tierCeiling, baseScore + (sameTierCount - 1) * settings.synergyBonusPerRule)
      : baseScore;

  const score = clamp(Math.round(finalRaw), 0, 100);
  const mapped = mapScoreToLevel(score, settings);

  return {
    score,
    level: mapped.level,
    levelTitlePersian: mapped.title,
    triggeredRules: activeRules.map((r) => r.title),
    recommendedAction: dominant.action,
    effectiveWarningExpiryDegree: x5,
  };
}
