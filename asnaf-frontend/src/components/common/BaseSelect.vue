<script setup lang="ts">
import { ref, watch } from 'vue';

export interface SelectOption {
  readonly label: string;
  readonly value: string;
}

type SelectRule = (val: string | null) => boolean | string;

interface Props {
  readonly modelValue: string | null;
  readonly options: readonly SelectOption[];
  readonly label?: string | undefined;
  readonly placeholder?: string | undefined;
  readonly loading?: boolean | undefined;
  readonly disable?: boolean | undefined;
  readonly required?: boolean | undefined;
  readonly clearable?: boolean | undefined;
  readonly rules?: SelectRule[] | undefined;
  readonly testId?: string | undefined;
}

const props = withDefaults(defineProps<Props>(), {
  loading: false,
  disable: false,
  required: false,
  clearable: false,
});

const emit = defineEmits<{
  (e: 'update:modelValue', value: string | null): void;
}>();

const filteredOptions = ref<readonly SelectOption[]>(props.options);

watch(
  () => props.options,
  (next) => {
    filteredOptions.value = next;
  },
  { immediate: true },
);

function normalizeSearch(val: string): string {
  return (val || '')
    .replace(/ي/g, 'ی')
    .replace(/ك/g, 'ک')
    .replace(/[۰-۹]/g, (d) => String('۰۱۲۳۴۵۶۷۸۹'.indexOf(d)))
    .replace(/[٠-٩]/g, (d) => String('٠١٢٣٤٥٦٧٨٩'.indexOf(d)))
    .trim()
    .toLowerCase();
}

function handleFilter(val: string, update: (fn: () => void) => void): void {
  update(() => {
    const q = normalizeSearch(val);
    filteredOptions.value = q
      ? props.options.filter((opt) => normalizeSearch(opt.label).includes(q))
      : props.options;
  });
}

function handleUpdate(val: string | null): void {
  emit('update:modelValue', val);
}
</script>

<template>
  <div class="shared-select-wrap">
    <label v-if="label" class="shared-select-label">
      <span>{{ label }}</span>
      <span v-if="required" class="required-mark">*</span>
    </label>

    <q-select
      :model-value="modelValue"
      :options="filteredOptions"
      :loading="loading"
      :disable="disable"
      :clearable="clearable"
      :rules="rules"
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
      lazy-rules="ondemand"
      class="shared-q-select"
      popup-content-class="shared-select-popup"
      :data-testid="testId"
      @filter="handleFilter"
      @update:model-value="handleUpdate"
    >
      <template #no-option>
        <q-item>
          <q-item-section class="text-grey-6">موردی یافت نشد</q-item-section>
        </q-item>
      </template>
    </q-select>
  </div>
</template>

<style scoped lang="scss">
.shared-select-wrap {
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
  width: 100%;
}

.shared-select-label {
  display: inline-flex;
  align-items: center;
  gap: 0.25rem;
  font-size: 0.8125rem;
  font-weight: 600;
  color: var(--foreground);
}

.required-mark {
  color: var(--destructive);
}

:deep(.shared-q-select) {
  .q-field__control {
    border-radius: var(--radius-md);
    background-color: var(--background);
    color: var(--foreground);
  }

  .q-field__native {
    color: var(--foreground);
    font-size: 0.85rem;
  }

  .q-field__bottom {
    padding-top: 0.25rem;
    padding-inline: 0.15rem;
    font-size: 0.72rem;
  }
}
</style>

