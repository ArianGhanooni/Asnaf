<script setup lang="ts">
import type { Component } from 'vue';

export type ButtonVariant =
  | 'primary'
  | 'secondary'
  | 'danger'
  | 'ghost'
  | 'soft-primary'
  | 'soft-danger'
  | 'success-pill'
  | 'neutral-pill';

interface Props {
  readonly label?: string | undefined;
  readonly type?: 'button' | 'submit' | undefined;
  readonly variant?: ButtonVariant | undefined;
  readonly size?: 'xs' | 'sm' | 'md' | undefined;
  readonly loading?: boolean | undefined;
  readonly disable?: boolean | undefined;
  readonly icon?: Component | undefined;
  readonly title?: string | undefined;
  readonly testId?: string | undefined;
}

withDefaults(defineProps<Props>(), {
  type: 'button',
  variant: 'primary',
  size: 'md',
  loading: false,
  disable: false,
});

const emit = defineEmits<{
  (e: 'click', event: Event): void;
}>();
</script>

<template>
  <q-btn
    :type="type"
    :loading="loading"
    :disable="disable || loading"
    :title="title"
    unelevated
    no-caps
    :class="['shared-btn', `variant-${variant}`, `size-${size}`]"
    :data-testid="testId"
    @click="emit('click', $event)"
  >
    <span class="shared-btn-content">
      <component :is="icon" v-if="icon" class="shared-btn-icon" />
      <span v-if="label" class="shared-btn-label">{{ label }}</span>
      <slot />
    </span>
  </q-btn>
</template>

<style scoped lang="scss">
.shared-btn {
  border-radius: var(--radius-md);
  font-weight: 600;
  transition: all 0.15s ease;
  text-transform: none;
  min-height: unset;

  &.size-xs {
    padding: 0.25rem 0.55rem;
    font-size: 0.72rem;
    .shared-btn-icon {
      width: 0.85rem;
      height: 0.85rem;
    }
  }

  &.size-sm {
    padding: 0.42rem 0.75rem;
    font-size: 0.78rem;
    .shared-btn-icon {
      width: 0.95rem;
      height: 0.95rem;
    }
  }

  &.size-md {
    padding: 0.5rem 1.05rem;
    font-size: 0.84rem;
    .shared-btn-icon {
      width: 1rem;
      height: 1rem;
    }
  }

  &.variant-primary {
    background-color: var(--primary);
    color: var(--primary-foreground);
  }

  &.variant-secondary {
    background-color: var(--card);
    color: var(--foreground);
    border: 1px solid var(--border);
  }

  &.variant-danger {
    background-color: var(--destructive);
    color: #ffffff;
  }

  &.variant-ghost {
    background-color: transparent;
    color: var(--muted-foreground);
  }

  &.variant-soft-primary {
    background-color: oklch(from var(--primary) l c h / 10%);
    color: var(--primary);
    border: 1px solid oklch(from var(--primary) l c h / 22%);
  }

  &.variant-soft-danger {
    background-color: oklch(from var(--destructive) l c h / 8%);
    color: var(--destructive);
    border: 1px solid oklch(from var(--destructive) l c h / 25%);
  }

  &.variant-success-pill {
    border-radius: 9999px;
    background-color: var(--success-bg);
    color: var(--success-foreground);
    border: 1px solid oklch(from var(--success) l c h / 35%);
  }

  &.variant-neutral-pill {
    border-radius: 9999px;
    background-color: var(--muted);
    color: var(--muted-foreground);
    border: 1px solid var(--border);
  }
}

.shared-btn-content {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 0.35rem;
  white-space: nowrap;
}
</style>

