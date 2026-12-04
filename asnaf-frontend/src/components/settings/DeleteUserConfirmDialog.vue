<script setup lang="ts">
import { ref, computed, watch } from 'vue';
import { AlertTriangle, Trash2, X, User } from 'lucide-vue-next';
import type { UnifiedUserItem } from 'src/pages/settings/UsersManagementPage.vue';

const props = withDefaults(
  defineProps<{
    modelValue: boolean;
    user: UnifiedUserItem | null;
    loading?: boolean;
  }>(),
  {
    loading: false,
  }
);

const emit = defineEmits<{
  (e: 'update:modelValue', value: boolean): void;
  (e: 'confirm', user: UnifiedUserItem): void;
  (e: 'hide'): void;
}>();

const localLoading = ref(false);
const isDeleting = computed(() => props.loading || localLoading.value);

function resetLoading(): void {
  localLoading.value = false;
}

watch(
  () => props.modelValue,
  (isOpen) => {
    if (!isOpen) {
      localLoading.value = false;
    }
  }
);

watch(
  () => props.user?.id,
  () => {
    localLoading.value = false;
  }
);

function onBeforeShow(): void {
  localLoading.value = false;
}

function onHide(): void {
  localLoading.value = false;
  emit('update:modelValue', false);
  emit('hide');
}

function handleCancel(): void {
  if (isDeleting.value) return;
  localLoading.value = false;
  emit('update:modelValue', false);
}

function handleConfirm(): void {
  if (!props.user || isDeleting.value) return;
  localLoading.value = true;
  emit('confirm', props.user);
}

defineExpose({
  resetLoading,
});
</script>

<template>
  <q-dialog
    :model-value="modelValue"
    persistent
    transition-show="scale"
    transition-hide="scale"
    @before-show="onBeforeShow"
    @hide="onHide"
    @update:model-value="emit('update:modelValue', $event)"
  >
    <q-card class="delete-dialog-card" dir="rtl" data-testid="delete-user-confirm-dialog">
      <q-card-section class="dialog-header">
        <div class="header-badge">
          <AlertTriangle class="w-5 h-5 text-negative" />
        </div>
        <div class="header-titles">
          <h3 class="header-title">حذف دائمی حساب کاربری</h3>
          <p class="header-subtitle">اقدام امنیتی غیرقابل بازگشت</p>
        </div>
        <button type="button" class="btn-close" :disabled="isDeleting" @click="handleCancel">
          <X class="w-4 h-4" />
        </button>
      </q-card-section>

      <q-separator />

      <q-card-section class="dialog-body">
        <p class="dialog-message">
          آیا از حذف حساب کاربری زیر اطمینان دارید؟ با تایید این عملیات، کاربر به طور کامل از سامانه و سرویس احراز هویت (FusionAuth) حذف گردیده و دسترسی وی قطع خواهد شد.
        </p>

        <div v-if="user" class="user-summary-card">
          <div class="summary-avatar">
            <User class="w-5 h-5 text-primary" />
          </div>
          <div class="summary-info">
            <div class="summary-name-row">
              <span class="user-name font-bold">{{ user.fullName || user.username }}</span>
              <span class="role-badge">{{ user.roleTitle }}</span>
            </div>
            <div class="summary-meta-row">
              <span class="meta-item font-mono ltr-inline">{{ user.username }}</span>
              <span class="meta-dot">·</span>
              <span class="meta-item font-mono ltr-inline">کدملی: {{ user.nationalId }}</span>
              <span v-if="user.mobile" class="meta-dot">·</span>
              <span v-if="user.mobile" class="meta-item font-mono ltr-inline">{{ user.mobile }}</span>
            </div>
          </div>
        </div>
      </q-card-section>

      <q-separator />

      <q-card-section class="dialog-footer">
        <button type="button" class="btn-cancel" :disabled="isDeleting" @click="handleCancel">
          انصراف
        </button>
        <button
          type="button"
          class="btn-delete"
          :disabled="isDeleting"
          data-testid="btn-confirm-delete-user"
          @click="handleConfirm"
        >
          <q-spinner v-if="isDeleting" size="18px" class="ml-1" />
          <Trash2 v-else class="w-4 h-4 ml-1" />
          <span>{{ isDeleting ? 'در حال حذف...' : 'حذف قطعی کاربر' }}</span>
        </button>
      </q-card-section>
    </q-card>
  </q-dialog>
</template>

<style scoped>
.delete-dialog-card {
  width: 100%;
  max-width: 32rem;
  border-radius: var(--radius-xl, 1rem);
  background-color: var(--card, #111827);
  color: var(--card-foreground, #f8fafc);
  border: 1px solid var(--border, #1e293b);
  box-shadow: 0 25px 50px -12px rgba(0, 0, 0, 0.5);
  overflow: hidden;
}

.dialog-header {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  padding: 1rem 1.25rem;
  background-color: var(--muted, #1e293b);
}

.header-badge {
  display: grid;
  place-items: center;
  width: 2.5rem;
  height: 2.5rem;
  border-radius: 0.625rem;
  background-color: rgba(239, 68, 68, 0.15);
  border: 1px solid rgba(239, 68, 68, 0.3);
  flex-shrink: 0;
}

.header-titles {
  flex: 1 1 auto;
}

.header-title {
  margin: 0;
  font-size: 1.05rem;
  font-weight: 700;
  color: var(--foreground, #f8fafc);
}

.header-subtitle {
  margin: 0.15rem 0 0;
  font-size: 0.75rem;
  color: var(--muted-foreground, #94a3b8);
}

.btn-close {
  background: none;
  border: none;
  padding: 0.35rem;
  color: var(--muted-foreground, #94a3b8);
  cursor: pointer;
  border-radius: 0.375rem;
}

.btn-close:hover:not(:disabled) {
  color: var(--foreground, #f8fafc);
}

.dialog-body {
  padding: 1.25rem;
  background-color: var(--card, #111827);
}

.dialog-message {
  margin: 0 0 1rem;
  font-size: 0.875rem;
  line-height: 1.6;
  color: var(--muted-foreground, #cbd5e1);
}

.user-summary-card {
  display: flex;
  align-items: center;
  gap: 0.875rem;
  padding: 0.875rem 1rem;
  border-radius: var(--radius-lg, 0.75rem);
  background-color: var(--background, #090d16);
  border: 1px solid var(--border, #1e293b);
}

.summary-avatar {
  display: grid;
  place-items: center;
  width: 2.5rem;
  height: 2.5rem;
  border-radius: 0.5rem;
  background-color: rgba(59, 130, 246, 0.12);
  flex-shrink: 0;
}

.summary-info {
  flex: 1 1 auto;
  min-width: 0;
}

.summary-name-row {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  flex-wrap: wrap;
}

.user-name {
  font-size: 0.9375rem;
  color: var(--foreground, #f8fafc);
}

.role-badge {
  font-size: 0.72rem;
  font-weight: 600;
  padding: 0.15rem 0.5rem;
  border-radius: 9999px;
  background-color: rgba(59, 130, 246, 0.15);
  color: var(--primary, #3b82f6);
  border: 1px solid rgba(59, 130, 246, 0.25);
}

.summary-meta-row {
  display: flex;
  align-items: center;
  gap: 0.4rem;
  margin-top: 0.25rem;
  font-size: 0.75rem;
  color: var(--muted-foreground, #94a3b8);
  flex-wrap: wrap;
}

.meta-item {
  color: var(--muted-foreground, #94a3b8);
}

.meta-dot {
  color: var(--border, #334155);
}

.dialog-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  padding: 0.875rem 1.25rem;
  background-color: var(--muted, #1e293b);
}

.btn-cancel {
  padding: 0.55rem 1.25rem;
  border-radius: var(--radius-md, 0.375rem);
  border: 1px solid var(--border, #1e293b);
  background: var(--card, #111827);
  color: var(--foreground, #f8fafc);
  font-size: 0.8125rem;
  font-weight: 500;
  cursor: pointer;
  transition: background-color 0.15s ease;
}

.btn-cancel:hover:not(:disabled) {
  background-color: var(--muted, #1e293b);
}

.btn-delete {
  display: inline-flex;
  align-items: center;
  gap: 0.375rem;
  padding: 0.55rem 1.35rem;
  border-radius: var(--radius-md, 0.375rem);
  border: none;
  background-color: var(--negative, #ef4444);
  color: #ffffff;
  font-size: 0.8125rem;
  font-weight: 600;
  cursor: pointer;
  box-shadow: 0 4px 12px rgba(239, 68, 68, 0.25);
  transition: opacity 0.15s ease;
}

.btn-delete:hover:not(:disabled) {
  opacity: 0.9;
}

.btn-delete:disabled,
.btn-cancel:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}
</style>

