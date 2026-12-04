<script setup lang="ts">
import type { Component } from 'vue';
import { ref, computed } from 'vue';
import { Eye, EyeOff } from 'lucide-vue-next';
import {
  cleanPersianText,
  normalizeDigits,
  normalizeIranianMobile,
  normalizeIranianPhone,
  normalizeUsername,
  type ValidationRule,
} from 'src/utils/sharedValidators';

export type InputNormalizeMode = 'none' | 'digits' | 'persian' | 'phone' | 'mobile' | 'username';

interface Props {
  readonly modelValue: string;
  readonly label?: string | undefined;
  readonly placeholder?: string | undefined;
  readonly type?: 'text' | 'password' | 'tel' | 'textarea' | undefined;
  readonly rows?: number | undefined;
  readonly maxlength?: number | undefined;
  readonly dir?: 'rtl' | 'ltr' | undefined;
  readonly readonly?: boolean | undefined;
  readonly disable?: boolean | undefined;
  readonly required?: boolean | undefined;
  readonly normalizeMode?: InputNormalizeMode | undefined;
  readonly rules?: ValidationRule[] | undefined;
  readonly autocomplete?: string | undefined;
  readonly prefixIcon?: Component | undefined;
  readonly hint?: string | undefined;
  readonly testId?: string | undefined;
}

const props = withDefaults(defineProps<Props>(), {
  type: 'text',
  rows: 3,
  readonly: false,
  disable: false,
  required: false,
  normalizeMode: 'none',
});

const emit = defineEmits<{
  (e: 'update:modelValue', value: string): void;
  (e: 'submit'): void;
}>();

const showPassword = ref(false);

const effectiveType = computed<'text' | 'password' | 'tel' | 'textarea'>(() => {
  if (props.type === 'password') {
    return showPassword.value ? 'text' : 'password';
  }
  return props.type;
});

function handleUpdate(rawVal: string | number | null): void {
  let str = rawVal == null ? '' : String(rawVal);
  if (props.normalizeMode === 'digits' || props.normalizeMode === 'phone' || props.normalizeMode === 'mobile') {
    str = normalizeDigits(str);
  } else if (props.normalizeMode === 'username') {
    str = normalizeDigits(str);
  }
  emit('update:modelValue', str);
}

function handleBlur(): void {
  let current = props.modelValue ?? '';
  switch (props.normalizeMode) {
    case 'digits':
      current = normalizeDigits(current).trim();
      break;
    case 'persian':
      current = cleanPersianText(normalizeDigits(current));
      break;
    case 'phone':
      current = normalizeIranianPhone(current);
      break;
    case 'mobile':
      current = normalizeIranianMobile(current);
      break;
    case 'username':
      current = normalizeUsername(current);
      break;
    default:
      break;
  }
  if (current !== props.modelValue) {
    emit('update:modelValue', current);
  }
}

function handleKeydown(evt: KeyboardEvent): void {
  if (props.type === 'textarea' && evt.ctrlKey && evt.key === 'Enter') {
    evt.preventDefault();
    emit('submit');
  }
}
</script>

<template>
  <div class="shared-input-wrap">
    <label v-if="label" class="shared-input-label">
      <span>{{ label }}</span>
      <span v-if="required" class="required-mark">*</span>
    </label>

    <q-input
      :model-value="modelValue"
      :type="effectiveType"
      :rows="type === 'textarea' ? rows : undefined"
      :maxlength="maxlength"
      :placeholder="placeholder"
      :dir="dir"
      :readonly="readonly"
      :disable="disable"
      :rules="rules"
      :hint="hint"
      :autocomplete="autocomplete"
      outlined
      dense
      no-error-icon
      lazy-rules="ondemand"
      class="shared-q-input"
      :class="{ 'is-ltr-field': dir === 'ltr' }"
      :data-testid="testId"
      @update:model-value="handleUpdate"
      @blur="handleBlur"
      @keydown="handleKeydown"
    >
      <template v-if="prefixIcon" #prepend>
        <component :is="prefixIcon" class="shared-prefix-icon" />
      </template>

      <template v-if="type === 'password'" #append>
        <button
          type="button"
          class="shared-eye-btn"
          tabindex="-1"
          :title="showPassword ? 'مخفی‌سازی رمز' : 'نمایش رمز'"
          @click="showPassword = !showPassword"
        >
          <component :is="showPassword ? EyeOff : Eye" class="shared-eye-icon" />
        </button>
      </template>
    </q-input>
  </div>
</template>

<style scoped lang="scss">
.shared-input-wrap {
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
  width: 100%;
}

.shared-input-label {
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

.shared-prefix-icon {
  width: 1rem;
  height: 1rem;
  color: var(--muted-foreground);
}

.shared-eye-btn {
  display: grid;
  place-items: center;
  padding: 0.25rem;
  border: none;
  background: transparent;
  color: var(--muted-foreground);
  cursor: pointer;

  &:hover {
    color: var(--foreground);
  }
}

.shared-eye-icon {
  width: 1rem;
  height: 1rem;
}

:deep(.shared-q-input) {
  .q-field__control {
    border-radius: var(--radius-md);
    background-color: var(--background);
    color: var(--foreground);
  }

  .q-field__native,
  .q-field__input {
    color: var(--foreground);
    font-size: 0.85rem;
  }

  &.is-ltr-field .q-field__native {
    direction: ltr;
    text-align: left;
  }

  .q-field__bottom {
    padding-top: 0.25rem;
    padding-inline: 0.15rem;
    font-size: 0.72rem;
  }
}
</style>

