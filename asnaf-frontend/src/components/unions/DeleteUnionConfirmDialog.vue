<script setup lang="ts">
import { ref, watch } from 'vue';
import { useQuasar } from 'quasar';
import { AlertTriangle, Trash2, X } from 'lucide-vue-next';
import BaseButton from 'src/components/common/BaseButton.vue';
import { useUnionsStore } from 'src/stores/unions';
import type { UnionRegistryItem } from 'src/types/asnaf';

interface Props {
  readonly modelValue: boolean;
  readonly union: UnionRegistryItem | null;
}

const props = defineProps<Props>();

const emit = defineEmits<{
  (e: 'update:modelValue', value: boolean): void;
  (e: 'deleted', unionId: string): void;
}>();

const $q = useQuasar();
const unionsStore = useUnionsStore();

const isDeleting = ref(false);
const errorMessage = ref<string | null>(null);

watch(
  () => [props.modelValue, props.union?.id],
  () => {
    errorMessage.value = null;
  }
);

function closeDialog(): void {
  if (isDeleting.value) return;
  emit('update:modelValue', false);
}

async function handleConfirmDelete(): Promise<void> {
  if (!props.union || isDeleting.value) return;

  isDeleting.value = true;
  errorMessage.value = null;

  try {
    const deletedId = props.union.id;
    const deletedName = props.union.name;
    await unionsStore.deleteUnion(deletedId);

    $q.notify({
      type: 'positive',
      message: `اتحادیه «${deletedName}» با موفقیت حذف شد.`,
      position: 'top',
    });

    emit('deleted', deletedId);
    emit('update:modelValue', false);
  } catch (err) {
    const msg =
      err instanceof Error ? err.message : 'امکان حذف اتحادیه به دلیل اطلاعات وابسته وجود ندارد.';
    errorMessage.value = msg;
    $q.notify({
      type: 'negative',
      message: msg,
      position: 'top',
      timeout: 5000,
    });
  } finally {
    isDeleting.value = false;
  }
}
</script>

<template>
  <q-dialog
    :model-value="modelValue"
    persistent
    @update:model-value="emit('update:modelValue', $event)"
  >
    <div v-if="union" class="delete-union-modal" data-testid="delete-union-dialog">
      <div class="dialog-header">
        <div class="header-identity">
          <div class="danger-icon-wrap">
            <AlertTriangle class="danger-icon" />
          </div>
          <div>
            <h3 class="header-title">تایید حذف اتحادیه صنفی</h3>
          </div>
        </div>

        <BaseButton
          variant="ghost"
          size="xs"
          :icon="X"
          :disable="isDeleting"
          test-id="btn-close-delete-union-dialog"
          @click="closeDialog"
        />
      </div>

      <div class="dialog-body">
        <p class="confirm-message">
          آیا از حذف اتحادیه
          <span class="highlight-union-name">«{{ union.name }}»</span>
          اطمینان دارید؟
        </p>

        <div class="union-summary-box">
          <div class="summary-row">
            <span class="label">رسته صنفی:</span>
            <span class="value">{{ union.categoryTitle || 'ثبت نشده' }}</span>
          </div>
          <div class="summary-row">
            <span class="label">رئیس اتحادیه:</span>
            <span class="value">{{ union.presidentName || 'ثبت نشده' }}</span>
          </div>
          <div class="summary-row">
            <span class="label">کاربران متصل:</span>
            <span class="value">{{ union.usersCount }} کاربر</span>
          </div>
          <div class="summary-row">
            <span class="label">واحدهای صنفی:</span>
            <span class="value">{{ union.activeMembersCount }} واحد</span>
          </div>
        </div>

        <div class="alert-box-danger">
          <AlertTriangle class="alert-icon" />
          <span>
            با حذف اتحادیه، حساب‌های کاربری متصل به این اتحادیه نیز غیرفعال می‌شوند. در صورت وجود
            واحد صنفی، پرونده مأموریت یا بازرس ثبت‌شده، سرور اجازه حذف نخواهد داد.
          </span>
        </div>

        <div v-if="errorMessage" class="backend-error-box" data-testid="delete-union-error-box">
          {{ errorMessage }}
        </div>
      </div>

      <div class="dialog-footer">
        <BaseButton
          variant="secondary"
          label="انصراف"
          :disable="isDeleting"
          test-id="btn-cancel-delete-union"
          @click="closeDialog"
        />
        <BaseButton
          variant="danger"
          :icon="Trash2"
          label="تایید و حذف اتحادیه"
          :loading="isDeleting"
          test-id="btn-confirm-delete-union"
          @click="handleConfirmDelete"
        />
      </div>
    </div>
  </q-dialog>
</template>

<style scoped lang="scss">
.delete-union-modal {
  width: min(500px, 94vw);
  background-color: var(--card);
  color: var(--card-foreground);
  border-radius: var(--radius-xl);
  border: 1px solid var(--border);
  box-shadow: 0 24px 60px rgba(0, 0, 0, 0.25);
  overflow: hidden;
  display: flex;
  flex-direction: column;
}

.dialog-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  padding: 1rem 1.25rem;
  border-block-end: 1px solid var(--border);

  .header-identity {
    display: flex;
    align-items: center;
    gap: 0.75rem;
  }

  .danger-icon-wrap {
    display: grid;
    place-items: center;
    width: 2.5rem;
    height: 2.5rem;
    border-radius: var(--radius-md);
    background-color: oklch(from var(--destructive) l c h / 12%);
    color: var(--destructive);
    flex-shrink: 0;
  }

  .danger-icon {
    width: 1.35rem;
    height: 1.35rem;
  }

  .header-title {
    margin: 0;
    font-size: 1rem;
    font-weight: 700;
    color: var(--foreground);
  }

  .header-sub {
    margin: 0.15rem 0 0;
    font-size: 0.75rem;
    color: var(--muted-foreground);
  }
}

.dialog-body {
  padding: 1.25rem;
  display: flex;
  flex-direction: column;
  gap: 0.875rem;
}

.confirm-message {
  margin: 0;
  font-size: 0.9375rem;
  line-height: 1.6;
  color: var(--foreground);

  .highlight-union-name {
    color: var(--destructive);
    font-weight: 800;
  }
}

.union-summary-box {
  display: grid;
  grid-template-columns: repeat(2, 1fr);
  gap: 0.5rem 1rem;
  padding: 0.75rem 1rem;
  border-radius: var(--radius-md);
  background-color: var(--muted);
  border: 1px solid var(--border);
  font-size: 0.8125rem;

  @media (max-width: 520px) {
    grid-template-columns: 1fr;
  }

  .summary-row {
    display: flex;
    align-items: center;
    gap: 0.35rem;

    .label {
      color: var(--muted-foreground);
    }

    .value {
      color: var(--foreground);
      font-weight: 600;
    }
  }
}

.alert-box-danger {
  display: flex;
  align-items: flex-start;
  gap: 0.5rem;
  padding: 0.7rem 0.85rem;
  border-radius: var(--radius-md);
  background-color: oklch(from var(--destructive) l c h / 8%);
  border: 1px solid oklch(from var(--destructive) l c h / 22%);
  color: var(--destructive);
  font-size: 0.76rem;
  line-height: 1.5;
  font-weight: 600;

  .alert-icon {
    width: 1rem;
    height: 1rem;
    flex-shrink: 0;
    margin-block-start: 0.1rem;
  }
}

.backend-error-box {
  padding: 0.65rem 0.85rem;
  border-radius: var(--radius-md);
  background-color: oklch(from var(--destructive) l c h / 12%);
  border: 1px solid var(--destructive);
  color: var(--destructive);
  font-size: 0.8rem;
  font-weight: 700;
  line-height: 1.5;
}

.dialog-footer {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 0.5rem;
  padding: 0.875rem 1.25rem;
  background-color: var(--muted);
  border-block-start: 1px solid var(--border);
}
</style>
