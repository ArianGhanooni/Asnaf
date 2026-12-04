<script setup lang="ts">
import { ref, watch } from 'vue';
import { useUnitsStore } from 'src/stores/units';
import { useSessionStore } from 'src/stores/session';
import type { Mission } from 'src/types/asnaf';
import { fa } from 'src/utils/fa';
import { useQuasar } from 'quasar';
import {
  AlertTriangle,
  X,
  FileX2,
  Building2,
  UserCheck,
  ShieldAlert,
} from 'lucide-vue-next';

interface Props {
  readonly modelValue: boolean;
  readonly mission: Mission | null;
}

const props = defineProps<Props>();

const emit = defineEmits<{
  (e: 'update:modelValue', value: boolean): void;
  (e: 'error-marked', missionId: string | number): void;
}>();

const $q = useQuasar();
const unitsStore = useUnitsStore();
const sessionStore = useSessionStore();

const reason = ref('');
const loading = ref(false);
const errorMsg = ref('');

watch(
  () => props.modelValue,
  (val) => {
    if (val) {
      reason.value = '';
      errorMsg.value = '';
      loading.value = false;
    }
  },
);

async function handleConfirm(): Promise<void> {
  if (!props.mission) return;

  const trimmedReason = reason.value.trim();
  if (!trimmedReason) {
    errorMsg.value = 'لطفاً علت ابطال / توضیح خطای انسانی را وارد کنید.';
    return;
  }

  loading.value = true;
  errorMsg.value = '';

  try {
    const user = sessionStore.session?.name ?? 'کاربر سیستم';
    const targetId = String(props.mission.backendId || props.mission.id);

    await unitsStore.markMissionAsErrorAsync(targetId, trimmedReason, user);

    $q.notify({
      type: 'positive',
      message: `ماموریت کد ${fa(props.mission.id)} با موفقیت ابطال و به عنوان خطای انسانی ثبت گردید.`,
      position: 'top',
    });

    emit('error-marked', targetId);
    emit('update:modelValue', false);
  } catch (err) {
    const msg = err instanceof Error ? err.message : 'خطا در ثبت ابطال ماموریت';
    errorMsg.value = msg;
    $q.notify({
      type: 'negative',
      message: msg,
      position: 'top',
    });
  } finally {
    loading.value = false;
  }
}

function handleClose(): void {
  if (loading.value) return;
  emit('update:modelValue', false);
}
</script>

<template>
  <q-dialog
    :model-value="modelValue"
    persistent
    transition-show="scale"
    transition-hide="scale"
    @update:model-value="handleClose"
  >
    <div
      v-if="mission"
      class="mission-error-dialog-card"
      dir="rtl"
      data-testid="mark-mission-error-dialog"
    >
      <!-- Header -->
      <div class="dialog-header">
        <div class="header-title-wrap">
          <div class="alert-icon-wrap">
            <AlertTriangle class="icon-sm text-destructive" />
          </div>
          <div>
            <h3 class="dialog-title">ثبت خطای انسانی و ابطال پرونده</h3>
            <p class="dialog-subtitle">ابطال ماموریت و بایگانی غیرمخرب با ثبت ردپای ممیزی</p>
          </div>
        </div>
        <button
          type="button"
          class="dialog-close-btn"
          @click="handleClose"
          :disabled="loading"
          title="بستن پنجره"
        >
          <X class="icon-sm" />
        </button>
      </div>

      <!-- Body -->
      <div class="dialog-body">
        <!-- Target Mission Summary -->
        <div class="mission-summary-box">
          <div class="summary-item">
            <span class="summary-label">شناسه پرونده:</span>
            <span class="mission-id-pill">{{ fa(mission.id) }}</span>
          </div>

          <div class="summary-item">
            <Building2 class="icon-xxs text-primary flex-shrink-0" />
            <span class="summary-label">واحد صنفی:</span>
            <strong class="summary-val">{{ mission.targetUnit || 'واحد صنفی' }}</strong>
          </div>

          <div v-if="mission.operatorName" class="summary-item">
            <span class="summary-label">متصدی:</span>
            <span class="summary-val">{{ mission.operatorName }}</span>
          </div>

          <div class="summary-item">
            <UserCheck class="icon-xxs text-primary flex-shrink-0" />
            <span class="summary-label">بازرس ثبت‌کننده:</span>
            <span class="summary-val">{{ mission.inspector }}</span>
          </div>
        </div>

        <!-- Warning Callout -->
        <div class="warning-callout">
          <ShieldAlert class="icon-sm text-destructive flex-shrink-0" />
          <div class="warning-text">
            <strong>توجه:</strong>
            این عملیات ماموریت را از چرخه فعال خارج کرده و وضعیت آن را به «ابطال سهوی» تغییر می‌دهد.
            سوابق ممیزی در سامانه جهت بازرسی حفظ شده و در صورت نبود ماموریت دیگر، پرونده واحد صنفی نیز مخفی می‌گردد.
          </div>
        </div>

        <!-- Reason Input -->
        <div class="field-item">
          <label class="field-label required">
            علت ابطال و شرح خطای انسانی
          </label>
          <textarea
            v-model="reason"
            class="reason-textarea"
            rows="3"
            placeholder="علت ابطال را شرح دهید (مثلاً: ثبت تکراری، درج آدرس اشتباه، اطلاعات اشتباه متصدی و ...)"
            :disabled="loading"
            data-testid="mission-error-reason-input"
          ></textarea>
        </div>

        <!-- Error Message -->
        <div v-if="errorMsg" class="error-banner">
          {{ errorMsg }}
        </div>
      </div>

      <!-- Footer Actions -->
      <div class="dialog-footer">
        <button
          type="button"
          class="btn-cancel"
          @click="handleClose"
          :disabled="loading"
          data-testid="mission-error-cancel-btn"
        >
          انصراف
        </button>

        <button
          type="button"
          class="btn-confirm-error"
          @click="handleConfirm"
          :disabled="loading"
          data-testid="mission-error-confirm-btn"
        >
          <q-spinner v-if="loading" size="1.1rem" color="white" />
          <FileX2 v-else class="icon-xs" />
          <span>{{ loading ? 'در حال ابطال...' : 'تایید ابطال و ثبت خطا' }}</span>
        </button>
      </div>
    </div>
  </q-dialog>
</template>

<style scoped lang="scss">
.mission-error-dialog-card {
  width: 100%;
  max-width: 32rem;
  background-color: var(--card);
  border-radius: var(--radius-xl);
  overflow: hidden;
  box-shadow: var(--shadow-xl);
  border: 1px solid var(--border);
  display: flex;
  flex-direction: column;
}

.dialog-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 1.125rem 1.25rem;
  border-bottom: 1px solid var(--border);
  background-color: oklch(from var(--card) l c h / 95%);
}

.header-title-wrap {
  display: flex;
  align-items: center;
  gap: 0.75rem;
}

.alert-icon-wrap {
  width: 2.25rem;
  height: 2.25rem;
  border-radius: var(--radius-md);
  background-color: rgba(239, 68, 68, 0.12);
  display: flex;
  align-items: center;
  justify-content: center;
}

.text-destructive {
  color: #dc2626;
}

.dialog-title {
  font-size: 1rem;
  font-weight: 700;
  margin: 0;
  color: var(--foreground);
}

.dialog-subtitle {
  font-size: 0.75rem;
  color: var(--muted-foreground);
  margin: 0.2rem 0 0 0;
}

.dialog-close-btn {
  background: transparent;
  border: none;
  color: var(--muted-foreground);
  cursor: pointer;
  padding: 0.35rem;
  border-radius: var(--radius-sm);
  display: flex;
  align-items: center;
  justify-content: center;
  transition: all 0.15s ease;

  &:hover:not(:disabled) {
    color: var(--foreground);
    background-color: oklch(from var(--foreground) l c h / 8%);
  }

  &:disabled {
    opacity: 0.5;
    cursor: not-allowed;
  }
}

.dialog-body {
  padding: 1.25rem;
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.mission-summary-box {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem;
  padding: 0.875rem;
  background-color: var(--secondary);
  border-radius: var(--radius-md);
  border: 1px solid var(--border);
}

.summary-item {
  display: flex;
  align-items: center;
  gap: 0.35rem;
  font-size: 0.8125rem;
}

.summary-label {
  color: var(--muted-foreground);
  font-size: 0.75rem;
}

.summary-val {
  color: var(--foreground);
}

.mission-id-pill {
  font-family: monospace;
  font-weight: 700;
  font-size: 0.75rem;
  color: var(--primary);
  background-color: oklch(from var(--primary) l c h / 12%);
  padding: 0.1rem 0.45rem;
  border-radius: var(--radius-sm);
}

.warning-callout {
  display: flex;
  gap: 0.75rem;
  padding: 0.875rem 1rem;
  background-color: rgba(239, 68, 68, 0.08);
  border: 1px solid rgba(239, 68, 68, 0.25);
  border-radius: var(--radius-md);
  align-items: flex-start;
}

.warning-text {
  font-size: 0.8125rem;
  line-height: 1.55;
  color: var(--foreground);

  strong {
    color: #dc2626;
    margin-inline-end: 0.25rem;
  }
}

.field-item {
  display: flex;
  flex-direction: column;
  gap: 0.4rem;
}

.field-label {
  font-size: 0.8125rem;
  font-weight: 600;
  color: var(--foreground);

  &.required::after {
    content: ' *';
    color: #dc2626;
  }
}

.reason-textarea {
  width: 100%;
  padding: 0.65rem 0.85rem;
  font-size: 0.8125rem;
  line-height: 1.5;
  border: 1px solid var(--border);
  border-radius: var(--radius-md);
  background-color: var(--card);
  color: var(--foreground);
  font-family: inherit;
  resize: vertical;
  box-sizing: border-box;

  &:focus {
    outline: none;
    border-color: var(--primary);
    box-shadow: 0 0 0 2px oklch(from var(--primary) l c h / 18%);
  }
}

.error-banner {
  padding: 0.5rem 0.75rem;
  background-color: rgba(239, 68, 68, 0.15);
  color: #dc2626;
  font-size: 0.8125rem;
  border-radius: var(--radius-md);
}

.dialog-footer {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 0.75rem;
  padding: 1rem 1.25rem;
  border-top: 1px solid var(--border);
  background-color: oklch(from var(--card) l c h / 95%);
}

.btn-cancel {
  padding: 0.55rem 1.15rem;
  border-radius: var(--radius-md);
  border: 1px solid var(--border);
  background-color: var(--secondary);
  color: var(--foreground);
  font-size: 0.8125rem;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover:not(:disabled) {
    background-color: oklch(from var(--foreground) l c h / 8%);
  }

  &:disabled {
    opacity: 0.5;
    cursor: not-allowed;
  }
}

.btn-confirm-error {
  display: inline-flex;
  align-items: center;
  gap: 0.4rem;
  padding: 0.55rem 1.25rem;
  border-radius: var(--radius-md);
  border: none;
  background-color: #dc2626;
  color: #ffffff;
  font-size: 0.8125rem;
  font-weight: 600;
  cursor: pointer;
  transition: opacity 0.15s ease;

  &:hover:not(:disabled) {
    opacity: 0.9;
  }

  &:disabled {
    opacity: 0.5;
    cursor: not-allowed;
  }
}

.icon-sm {
  width: 1.125rem;
  height: 1.125rem;
}
.icon-xs {
  width: 0.875rem;
  height: 0.875rem;
}
.icon-xxs {
  width: 0.75rem;
  height: 0.75rem;
}
</style>
