<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted } from 'vue';
import type { Unit } from 'src/types/asnaf';
import { useUnitsStore } from 'src/stores/units';
import { evaluateFuzzyRisk } from 'src/utils/fuzzyRiskEngine';
import { fa } from 'src/utils/fa';
import RiskPill from 'src/components/gov/RiskPill.vue';
import {
  ShieldAlert,
  X,
  CheckCircle2,
  AlertTriangle,
  Scale,
  Calculator,
  Sparkles,
} from 'lucide-vue-next';

const props = defineProps<{
  readonly modelValue: boolean;
  readonly unit: Unit | null;
}>();

const emit = defineEmits<{
  (e: 'update:modelValue', value: boolean): void;
}>();

const unitsStore = useUnitsStore();

function close(): void {
  emit('update:modelValue', false);
}

function onKeyDown(e: KeyboardEvent): void {
  if (e.key === 'Escape' && props.modelValue) {
    close();
  }
}

onMounted(() => window.addEventListener('keydown', onKeyDown));
onBeforeUnmount(() => window.removeEventListener('keydown', onKeyDown));

const DEFAULT_SETTINGS = {
  thresholdLowMax: 25,
  thresholdMediumMax: 50,
  thresholdHighMax: 75,
  rule1Title: 'عدم همکاری یا ممانعت از بازرسی',
  rule1CenterNonCoop: 92,
  rule2Title: 'انقضای مهلت اخطار ۷۲ ساعته',
  rule2CenterExpired: 95,
};

const settings = computed(() => unitsStore.fuzzyRiskSettings);

const localEvaluation = computed(() => {
  if (!props.unit || !settings.value) return null;
  const r = props.unit.risk || {
    noLicense: false,
    complaints: 0,
    nonCooperation: false,
    noSign: false,
    warningExpired: false,
  };
  return evaluateFuzzyRisk(
    {
      noLicense: Boolean(r.noLicense || props.unit.hasLicense === false),
      hasNonCooperation: Boolean(r.nonCooperation),
      hasNoSignboard: Boolean(r.noSign),
      isWarningExpired: Boolean(r.warningExpired),
    },
    settings.value,
  );
});

const effectiveScore = computed(() =>
  props.unit?.riskScore !== undefined
    ? Number(props.unit.riskScore)
    : (localEvaluation.value?.score ?? 0),
);

const effectiveLevel = computed(
  () => props.unit?.riskLevel || localEvaluation.value?.level || 'low',
);

const effectiveTitle = computed(
  () => props.unit?.riskLevelTitlePersian || localEvaluation.value?.levelTitlePersian,
);

const effectiveRules = computed(() => {
  if (props.unit?.riskTriggeredRules && props.unit.riskTriggeredRules.length > 0) {
    return props.unit.riskTriggeredRules;
  }
  return localEvaluation.value?.triggeredRules ?? [];
});

const effectiveRecommendation = computed(
  () => props.unit?.riskActionRecommendation || localEvaluation.value?.recommendedAction || '',
);

const effectiveThresholds = computed(() => ({
  lowMax: settings.value?.thresholdLowMax ?? DEFAULT_SETTINGS.thresholdLowMax,
  mediumMax: settings.value?.thresholdMediumMax ?? DEFAULT_SETTINGS.thresholdMediumMax,
  highMax: settings.value?.thresholdHighMax ?? DEFAULT_SETTINGS.thresholdHighMax,
  rule1Title: settings.value?.rule1Title ?? DEFAULT_SETTINGS.rule1Title,
  rule1CenterNonCoop: settings.value?.rule1CenterNonCoop ?? DEFAULT_SETTINGS.rule1CenterNonCoop,
  rule2Title: settings.value?.rule2Title ?? DEFAULT_SETTINGS.rule2Title,
  rule2CenterExpired: settings.value?.rule2CenterExpired ?? DEFAULT_SETTINGS.rule2CenterExpired,
}));

const factorRows = computed(() => {
  const u = props.unit;
  if (!u) return [];
  const r = u.risk || {
    noLicense: false,
    nonCooperation: false,
    noSign: false,
    warningExpired: false,
  };
  const noLicense = Boolean(r.noLicense);
  const nonCoop = Boolean(r.nonCooperation);
  const noSign = Boolean(r.noSign);
  const warningExpired = Boolean(r.warningExpired);

  return [
    {
      key: 'license',
      label: 'وضعیت پروانه کسب',
      valueText: noLicense ? 'فاقد پروانه کسب معتبر' : 'دارای پروانه کسب',
      isRiskActive: noLicense,
      impactHint: noLicense
        ? 'در صورت همراهی با نبود تابلو یا عدم همکاری، امتیاز ریسک را افزایش می‌دهد.'
        : 'کاهش وزن قوانین مربوط به فعالیت فاقد مجوز.',
    },
    {
      key: 'nonCoop',
      label: 'همکاری با بازرس',
      valueText: nonCoop ? 'عدم همکاری / ممانعت' : 'همکاری عادی',
      isRiskActive: nonCoop,
      impactHint: nonCoop
        ? `فعال‌سازی مستقیم «${effectiveThresholds.value.rule1Title}» با مرکز ریسک ${fa(effectiveThresholds.value.rule1CenterNonCoop)}.`
        : 'قانون عدم همکاری فعال نشده است.',
    },
    {
      key: 'noSign',
      label: 'تابلو و هویت صنفی',
      valueText: noSign ? 'فاقد تابلو / مخدوش' : 'دارای تابلو مشخص',
      isRiskActive: noSign,
      impactHint: noSign
        ? 'همراه با فقدان پروانه، قانون فعالیت غیرمجاز پنهان را فعال می‌کند.'
        : 'تأثیر افزایشی بر ریسک ندارد.',
    },
    {
      key: 'warningExpired',
      label: 'مهلت اخطار ۷۲ ساعته',
      valueText: warningExpired ? 'منقضی شده' : 'منقضی نشده / بدون اخطار',
      isRiskActive: warningExpired,
      impactHint: warningExpired
        ? `فعال‌سازی «${effectiveThresholds.value.rule2Title}» با مرکز ریسک ${fa(effectiveThresholds.value.rule2CenterExpired)}.`
        : 'جریمه انقضای مهلت اعمال نشده است.',
    },
  ];
});

const scoreBarClass = computed(() => `bar-${effectiveLevel.value}`);
</script>

<template>
  <Teleport to="body">
    <div
      v-if="modelValue && unit"
      class="risk-modal-backdrop"
      data-testid="shop-risk-detail-dialog"
      @click.self="close"
    >
      <div
        class="risk-modal-card"
        role="dialog"
        aria-modal="true"
        aria-labelledby="risk-detail-dialog-title"
      >
        <!-- Header -->
        <header class="risk-modal-header">
          <div class="risk-modal-title-wrap">
            <div class="risk-modal-icon">
              <ShieldAlert class="icon-sm" aria-hidden="true" />
            </div>
            <div class="risk-modal-titles">
              <h2 id="risk-detail-dialog-title" class="risk-modal-title">
                جزئیات و علت سطح ریسک واحد صنفی
              </h2>
              <p class="risk-modal-subtitle">
                {{ unit.name }} — {{ unit.union || 'بدون اتحادیه' }}
              </p>
            </div>
          </div>
          <button
            type="button"
            class="risk-close-btn"
            aria-label="بستن پنجره جزئیات ریسک"
            @click="close"
          >
            <X class="icon-sm" aria-hidden="true" />
          </button>
        </header>

        <!-- Body -->
        <div class="risk-modal-body">
          <!-- Score Summary Card -->
          <section class="risk-summary-box">
            <div class="risk-summary-top">
              <div class="risk-score-block">
                <span class="risk-score-label">امتیاز نهایی ریسک فازی:</span>
                <strong class="risk-score-value">{{ fa(effectiveScore) }}</strong>
                <span class="risk-score-max">از ۱۰۰</span>
              </div>
              <RiskPill
                :level="effectiveLevel"
                :score="effectiveScore"
                :label="effectiveTitle"
              />
            </div>
            <div class="risk-progress-track" aria-hidden="true">
              <div
                class="risk-progress-fill"
                :class="scoreBarClass"
                :style="{ width: `${Math.min(100, Math.max(0, effectiveScore))}%` }"
              />
            </div>
            <div class="risk-thresholds-legend">
              <span>کم: ۰ تا {{ fa(effectiveThresholds.lowMax) }}</span>
              <span>متوسط: تا {{ fa(effectiveThresholds.mediumMax) }}</span>
              <span>بالا: تا {{ fa(effectiveThresholds.highMax) }}</span>
              <span>بحرانی: بالای {{ fa(effectiveThresholds.highMax) }}</span>
            </div>
          </section>

          <!-- Triggered Rules -->
          <section class="risk-section">
            <h3 class="risk-section-title">
              <Scale class="icon-xs" aria-hidden="true" />
              <span>قوانین فعال‌شده (علت تعیین سطح ریسک)</span>
            </h3>
            <ul v-if="effectiveRules.length > 0" class="rules-list">
              <li v-for="(rule, idx) in effectiveRules" :key="idx" class="rule-item">
                <AlertTriangle class="icon-xs rule-icon" aria-hidden="true" />
                <span>{{ rule }}</span>
              </li>
            </ul>
            <p v-else class="empty-rules-text">
              هیچ قانون پرخطری برای این واحد صنفی فعال نشده است.
            </p>
          </section>

          <!-- Input Factors Breakdown -->
          <section class="risk-section">
            <h3 class="risk-section-title">
              <Calculator class="icon-xs" aria-hidden="true" />
              <span>عوامل ورودی مؤثر در محاسبه</span>
            </h3>
            <div class="factors-grid">
              <div
                v-for="factor in factorRows"
                :key="factor.key"
                :class="['factor-card', { 'is-active': factor.isRiskActive }]"
              >
                <div class="factor-card-head">
                  <span class="factor-label">{{ factor.label }}</span>
                  <span
                    :class="['factor-badge', factor.isRiskActive ? 'is-danger' : 'is-safe']"
                  >
                    <AlertTriangle v-if="factor.isRiskActive" class="icon-xxs" aria-hidden="true" />
                    <CheckCircle2 v-else class="icon-xxs" aria-hidden="true" />
                    {{ factor.valueText }}
                  </span>
                </div>
                <p class="factor-hint">{{ factor.impactHint }}</p>
              </div>
            </div>
          </section>

          <!-- Action Recommendation -->
          <section v-if="effectiveRecommendation" class="risk-recommendation-box">
            <h3 class="risk-section-title">
              <Sparkles class="icon-xs" aria-hidden="true" />
              <span>توصیه اقدام سامانه</span>
            </h3>
            <p class="recommendation-text">{{ effectiveRecommendation }}</p>
          </section>

          <!-- Methodology Note -->
          <section class="risk-formula-note">
            <strong>نحوه محاسبه:</strong>
            سامانه از موتور استنتاج فازی سوگنو (Sugeno) استفاده می‌کند؛ ابتدا هر یک از ۴ عامل بالا به درجه عضویت فازی تبدیل شده، سپس وزن قوانین فعال محاسبه و میانگین وزنی مراکز قوانین (`∑(wᵢ × cᵢ) ÷ ∑wᵢ`) امتیاز نهایی ۰ تا ۱۰۰ را مشخص می‌کند.
          </section>
        </div>

        <!-- Footer -->
        <footer class="risk-modal-footer">
          <button
            type="button"
            class="btn-close-footer"
            data-testid="close-risk-detail-btn"
            @click="close"
          >
            بستن
          </button>
        </footer>
      </div>
    </div>
  </Teleport>
</template>

<style scoped lang="scss">
.risk-modal-backdrop {
  position: fixed;
  inset: 0;
  z-index: 3200;
  background: rgba(15, 23, 42, 0.58);
  backdrop-filter: blur(3px);
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 0.75rem;
  overscroll-behavior: contain;
}

.risk-modal-card {
  width: min(680px, 100%);
  max-height: 90dvh;
  background: var(--card, #ffffff);
  color: var(--foreground, #0f172a);
  border: 1px solid var(--border, #e2e8f0);
  border-radius: 1rem;
  box-shadow: 0 24px 48px rgba(15, 23, 42, 0.24);
  display: flex;
  flex-direction: column;
  overflow: hidden;
  direction: rtl;
}

.risk-modal-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  padding: 1rem 1.25rem;
  border-bottom: 1px solid var(--border, #e2e8f0);
  background: var(--muted, #f8fafc);
}

.risk-modal-title-wrap {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  min-inline-size: 0;
}

.risk-modal-icon {
  width: 2.4rem;
  height: 2.4rem;
  flex-shrink: 0;
  border-radius: 0.75rem;
  background: rgba(234, 88, 12, 0.14);
  color: #c2410c;
  display: flex;
  align-items: center;
  justify-content: center;
}

.risk-modal-titles {
  min-inline-size: 0;
}

.risk-modal-title {
  margin: 0;
  font-size: clamp(0.95rem, 0.85rem + 0.5vw, 1.1rem);
  font-weight: 800;
  line-height: 1.35;
  text-wrap: balance;
}

.risk-modal-subtitle {
  margin: 0.15rem 0 0;
  font-size: 0.78rem;
  color: var(--muted-foreground, #64748b);
  overflow-wrap: break-word;
}

.risk-close-btn {
  min-width: 44px;
  min-height: 44px;
  border: 1px solid transparent;
  background: transparent;
  color: var(--muted-foreground, #64748b);
  border-radius: 0.6rem;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
  flex-shrink: 0;

  &:hover {
    background: rgba(148, 163, 184, 0.16);
    color: var(--foreground, #0f172a);
  }
}

.risk-modal-body {
  padding: 1rem 1.25rem;
  overflow-y: auto;
  display: flex;
  flex-direction: column;
  gap: 1rem;
  overscroll-behavior: contain;
}

.risk-summary-box {
  background: var(--muted, #f8fafc);
  border: 1px solid var(--border, #e2e8f0);
  border-radius: 0.85rem;
  padding: 0.9rem 1rem;
  display: flex;
  flex-direction: column;
  gap: 0.65rem;
}

.risk-summary-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 0.5rem;
}

.risk-score-block {
  display: flex;
  align-items: baseline;
  gap: 0.4rem;
  flex-wrap: wrap;
}

.risk-score-label {
  font-size: 0.82rem;
  color: var(--muted-foreground, #64748b);
  font-weight: 600;
}

.risk-score-value {
  font-size: 1.35rem;
  font-weight: 900;
  color: var(--foreground, #0f172a);
}

.risk-score-max {
  font-size: 0.75rem;
  color: var(--muted-foreground, #64748b);
}

.risk-progress-track {
  height: 0.55rem;
  border-radius: 9999px;
  background: rgba(148, 163, 184, 0.25);
  overflow: hidden;
}

.risk-progress-fill {
  height: 100%;
  border-radius: 9999px;
  transition: width 0.25s ease;

  &.bar-low {
    background: #16a34a;
  }
  &.bar-medium {
    background: #eab308;
  }
  &.bar-high {
    background: #ea580c;
  }
  &.bar-critical {
    background: #dc2626;
  }
}

.risk-thresholds-legend {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem 1rem;
  font-size: 0.72rem;
  color: var(--muted-foreground, #64748b);
  font-weight: 600;
}

.risk-section {
  display: flex;
  flex-direction: column;
  gap: 0.55rem;
}

.risk-section-title {
  margin: 0;
  display: flex;
  align-items: center;
  gap: 0.4rem;
  font-size: 0.88rem;
  font-weight: 800;
  color: var(--foreground, #0f172a);
}

.rules-list {
  margin: 0;
  padding: 0;
  list-style: none;
  display: flex;
  flex-direction: column;
  gap: 0.45rem;
}

.rule-item {
  display: flex;
  align-items: flex-start;
  gap: 0.45rem;
  padding: 0.55rem 0.75rem;
  border-radius: 0.65rem;
  background: rgba(234, 88, 12, 0.08);
  border: 1px solid rgba(234, 88, 12, 0.22);
  font-size: 0.82rem;
  font-weight: 600;
  line-height: 1.5;
  overflow-wrap: break-word;
}

.rule-icon {
  color: #ea580c;
  flex-shrink: 0;
  margin-top: 0.15rem;
}

.empty-rules-text {
  margin: 0;
  font-size: 0.8rem;
  color: var(--muted-foreground, #64748b);
}

.factors-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
  gap: 0.6rem;
}

.factor-card {
  border: 1px solid var(--border, #e2e8f0);
  border-radius: 0.75rem;
  padding: 0.65rem 0.8rem;
  background: var(--card, #ffffff);
  display: flex;
  flex-direction: column;
  gap: 0.35rem;

  &.is-active {
    border-color: rgba(220, 38, 38, 0.35);
    background: rgba(220, 38, 38, 0.04);
  }
}

.factor-card-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 0.35rem;
}

.factor-label {
  font-size: 0.78rem;
  font-weight: 700;
  color: var(--foreground, #0f172a);
}

.factor-badge {
  display: inline-flex;
  align-items: center;
  gap: 0.25rem;
  font-size: 0.72rem;
  font-weight: 700;
  padding: 0.15rem 0.5rem;
  border-radius: 9999px;

  &.is-danger {
    background: rgba(220, 38, 38, 0.12);
    color: #b91c1c;
  }

  &.is-safe {
    background: rgba(22, 163, 74, 0.12);
    color: #15803d;
  }
}

.factor-hint {
  margin: 0;
  font-size: 0.74rem;
  line-height: 1.45;
  color: var(--muted-foreground, #64748b);
  overflow-wrap: break-word;
}

.risk-recommendation-box {
  background: rgba(37, 99, 235, 0.07);
  border: 1px solid rgba(37, 99, 235, 0.22);
  border-radius: 0.75rem;
  padding: 0.75rem 0.9rem;
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
}

.recommendation-text {
  margin: 0;
  font-size: 0.82rem;
  font-weight: 600;
  line-height: 1.55;
  color: var(--foreground, #0f172a);
  text-wrap: pretty;
}

.risk-formula-note {
  font-size: 0.75rem;
  line-height: 1.55;
  color: var(--muted-foreground, #64748b);
  background: var(--muted, #f8fafc);
  border-radius: 0.65rem;
  padding: 0.65rem 0.8rem;
  text-wrap: pretty;
}

.risk-modal-footer {
  display: flex;
  justify-content: flex-end;
  padding: 0.8rem 1.25rem;
  border-top: 1px solid var(--border, #e2e8f0);
  background: var(--muted, #f8fafc);
}

.btn-close-footer {
  min-height: 44px;
  min-width: 100px;
  padding: 0.5rem 1.25rem;
  border-radius: 0.6rem;
  border: 1px solid var(--border, #cbd5e1);
  background: var(--card, #ffffff);
  color: var(--foreground, #0f172a);
  font-size: 0.86rem;
  font-weight: 700;
  cursor: pointer;

  &:hover {
    background: var(--muted, #f1f5f9);
  }
}

.icon-sm {
  width: 1.15rem;
  height: 1.15rem;
}
.icon-xs {
  width: 0.95rem;
  height: 0.95rem;
}
.icon-xxs {
  width: 0.8rem;
  height: 0.8rem;
}
</style>
