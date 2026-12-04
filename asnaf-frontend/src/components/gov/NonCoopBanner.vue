<script setup lang="ts">
import { computed } from 'vue';
import { useUnitsStore } from 'src/stores/units';

const props = defineProps<{
  text?: string | undefined;
}>();

const unitsStore = useUnitsStore();

const displayText = computed(
  () =>
    props.text ||
    unitsStore.fuzzyRiskSettings?.actionRule1 ||
    'این واحد همکاری نداشته است، نسبت به صدور دعوتنامه اقدام شود.',
);
</script>

<template>
  <div class="noncoop-banner">
    {{ displayText }}
  </div>
</template>

<style scoped lang="scss">
.noncoop-banner {
  border-radius: var(--radius-sm);
  background-color: var(--warning);
  color: var(--warning-foreground);
  padding: 0.5rem 0.75rem;
  font-size: 0.75rem;
  font-weight: 500;
}
</style>
