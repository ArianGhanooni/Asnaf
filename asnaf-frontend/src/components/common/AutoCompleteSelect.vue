<script setup lang="ts">
import { ref, computed, watch } from 'vue';

export interface AutoSelectOption {
  readonly label: string;
  readonly value: string | number;
}

const props = withDefaults(
  defineProps<{
    readonly modelValue: string | number | null | undefined;
    readonly options: readonly (string | AutoSelectOption)[];
    readonly placeholder?: string | undefined;
    readonly disable?: boolean | undefined;
    readonly clearable?: boolean | undefined;
    readonly emitValue?: boolean | undefined;
    readonly testId?: string | undefined;
  }>(),
  {
    disable: false,
    clearable: false,
    emitValue: true,
  },
);

const emit = defineEmits<{
  (e: 'update:modelValue', value: string | number | null): void;
  (e: 'change', value: string | number | null): void;
}>();

function normalizeSearch(val: string): string {
  return (val || '')
    .replace(/ي/g, 'ی')
    .replace(/ك/g, 'ک')
    .replace(/[۰-۹]/g, (d) => String('۰۱۲۳۴۵۶۷۸۹'.indexOf(d)))
    .replace(/[٠-٩]/g, (d) => String('٠١٢٣٤٥٦٧٨٩'.indexOf(d)))
    .trim()
    .toLowerCase();
}

const normalizedOptions = computed<AutoSelectOption[]>(() =>
  props.options.map((opt) =>
    typeof opt === 'string' ? { label: opt, value: opt } : opt,
  ),
);

const filteredOptions = ref<AutoSelectOption[]>(normalizedOptions.value);

watch(
  normalizedOptions,
  (next) => {
    filteredOptions.value = next;
  },
  { immediate: true },
);

function onFilter(val: string, update: (fn: () => void) => void): void {
  update(() => {
    const q = normalizeSearch(val);
    if (!q) {
      filteredOptions.value = normalizedOptions.value;
      return;
    }
    filteredOptions.value = normalizedOptions.value.filter((opt) =>
      normalizeSearch(opt.label).includes(q),
    );
  });
}

function handleUpdate(val: string | number | null): void {
  emit('update:modelValue', val);
  emit('change', val);
}
</script>

<template>
  <q-select
    :model-value="modelValue ?? null"
    :options="filteredOptions"
    :disable="disable"
    :clearable="clearable"
    :placeholder="placeholder"
    option-label="label"
    option-value="value"
    emit-value
    map-options
    use-input
    hide-selected
    fill-input
    input-debounce="0"
    outlined
    dense
    no-error-icon
    class="auto-complete-q-select"
    popup-content-class="auto-complete-popup"
    :data-testid="testId"
    @filter="onFilter"
    @update:model-value="handleUpdate"
  >
    <template #no-option>
      <q-item>
        <q-item-section class="text-grey-6">موردی یافت نشد</q-item-section>
      </q-item>
    </template>
  </q-select>
</template>

<style scoped lang="scss">
.auto-complete-q-select {
  min-width: 140px;
  max-inline-size: 100%;

  :deep(.q-field__control) {
    border-radius: var(--radius-md, 0.5rem);
    background-color: var(--background, #fff);
    min-height: 36px;
  }

  :deep(.q-field__native),
  :deep(input) {
    font-size: 0.85rem;
    color: var(--foreground, #0f172a);
  }
}

@media (pointer: coarse) {
  .auto-complete-q-select {
    :deep(.q-field__control) {
      min-height: 44px;
    }
  }
}
</style>
