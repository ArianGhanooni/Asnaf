<script setup lang="ts">
import { computed } from 'vue';
import type { RiskLevel } from 'src/types/asnaf';
import { useUnitsStore } from 'src/stores/units';
import { resolveRiskLevelLabel } from 'src/utils/fuzzyRiskEngine';
import { fa } from 'src/utils/fa';

const props = defineProps<{
  level: RiskLevel;
  score?: number | undefined;
  label?: string | undefined;
}>();

const unitsStore = useUnitsStore();

const displayLabel = computed(
  () => props.label || resolveRiskLevelLabel(props.level, unitsStore.fuzzyRiskSettings),
);
</script>

<template>
  <span :class="['risk-pill', `risk-${level}`]" :data-testid="`risk-pill-${level}`">
    {{ displayLabel }}
    <template v-if="score !== undefined"> · {{ fa(score) }}</template>
  </span>
</template>

<style scoped lang="scss">
.risk-pill {
  display: inline-flex;
  align-items: center;
  border-radius: 9999px;
  padding: 0.125rem 0.625rem;
  font-size: 0.75rem;
  font-weight: 600;
  white-space: nowrap;
}

.risk-low {
  background-color: oklch(from var(--success) l c h / 15%);
  color: var(--success);
}
.risk-medium {
  background-color: var(--accent);
  color: var(--accent-foreground);
}
.risk-high {
  background-color: oklch(from var(--warning) l c h / 25%);
  color: var(--warning-foreground);
}
.risk-critical {
  background-color: oklch(from var(--destructive) l c h / 12%);
  color: var(--destructive);
}
</style>
