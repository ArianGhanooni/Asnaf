<script setup lang="ts">
import { ref, computed, watch } from 'vue';
import { useQuasar } from 'quasar';
import { useConstantsStore } from 'src/stores/constants';
import type { ConstantDTO, ConstantFormPayload } from 'src/types/constants';
import { Layers, Save, X, Info } from 'lucide-vue-next';

const props = defineProps<{
  modelValue: boolean;
  mode: 'create-root' | 'create-child' | 'edit';
  parentNode?: ConstantDTO | null;
  editNode?: ConstantDTO | null;
}>();

const emit = defineEmits<{
  (e: 'update:modelValue', value: boolean): void;
  (e: 'saved', node: ConstantDTO): void;
}>();

const $q = useQuasar();
const constantsStore = useConstantsStore();

const form = ref<ConstantFormPayload>({
  id: undefined,
  parentId: null,
  title: '',
  constantValue: '',
  desc: '',
  priority: undefined,
  color: '',
  icon: '',
  disabled: false,
});

const isSubmitting = ref(false);

const modalTitle = computed(() => {
  if (props.mode === 'create-root') return 'تعریف سرفصل و ریشه جدید ثوابت';
  if (props.mode === 'create-child') return `افزودن زیرمجموعه به «${props.parentNode?.title || 'شاخه والد'}»`;
  return `ویرایش تعریف پایه: «${props.editNode?.title || ''}»`;
});

watch(
  () => props.modelValue,
  (val) => {
    if (!val) return;
    if (props.mode === 'edit' && props.editNode) {
      form.value = {
        id: props.editNode.id,
        parentId: props.editNode.parentId,
        title: props.editNode.title || '',
        constantValue: props.editNode.constantValue || '',
        desc: props.editNode.desc || '',
        priority: props.editNode.priority ?? undefined,
        color: props.editNode.color || '',
        icon: props.editNode.icon || '',
        disabled: !!props.editNode.disabled,
      };
    } else if (props.mode === 'create-child') {
      form.value = {
        id: undefined,
        parentId: props.parentNode?.id || null,
        title: '',
        constantValue: '',
        desc: '',
        priority: undefined,
        color: props.parentNode?.color || '',
        icon: '',
        disabled: false,
      };
    } else {
      // create-root
      form.value = {
        id: undefined,
        parentId: null,
        title: '',
        constantValue: '',
        desc: '',
        priority: undefined,
        color: '',
        icon: '',
        disabled: false,
      };
    }
  },
  { immediate: true },
);

function closeModal(): void {
  emit('update:modelValue', false);
}

async function handleSubmit(): Promise<void> {
  const cleanTitle = form.value.title.trim();
  if (!cleanTitle) {
    $q.notify({ type: 'warning', message: 'لطفاً عنوان ثابت را وارد نمایید.' });
    return;
  }

  isSubmitting.value = true;
  try {
    let result: ConstantDTO | null = null;
    if (props.mode === 'edit') {
      result = await constantsStore.updateConstant(form.value);
      $q.notify({ type: 'positive', message: 'اطلاعات ثابت با موفقیت به‌روزرسانی شد.' });
    } else {
      result = await constantsStore.createConstant(form.value);
      $q.notify({ type: 'positive', message: 'تعریف پایه جدید با موفقیت در پایگاه داده ثبت شد.' });
    }

    if (result) emit('saved', result);
    closeModal();
  } catch (err) {
    const msg = err instanceof Error ? err.message : 'خطا در ثبت اطلاعات';
    $q.notify({ type: 'negative', message: msg });
  } finally {
    isSubmitting.value = false;
  }
}
</script>

<template>
  <q-dialog :model-value="modelValue" persistent @update:model-value="emit('update:modelValue', $event)">
    <q-card class="modal-card">
      <!-- Modal Header -->
      <div class="modal-header">
        <div class="header-icon-box">
          <Layers class="icon-header" />
        </div>
        <div class="header-text">
          <h3 class="modal-title">{{ modalTitle }}</h3>
        </div>
        <button class="close-btn" type="button" @click="closeModal">
          <X class="w-5 h-5" />
        </button>
      </div>

      <!-- Modal Body Form -->
      <form class="modal-form" @submit.prevent="handleSubmit">
        <!-- Parent Breadcrumb (for child creation) -->
        <div v-if="mode === 'create-child' && parentNode" class="parent-info-pill">
          <Info class="w-4 h-4 text-primary shrink-0" />
          <span class="text-xs">سرشاخه والد: <strong>{{ parentNode.title }}</strong> (کد: {{ parentNode.constantValue || parentNode.id.substring(0, 8) }})</span>
        </div>

        <div class="form-row">
          <div class="form-group flex-1">
            <label class="form-label">
              عنوان ثابت <span class="text-rose-500">*</span>
            </label>
            <input
              v-model="form.title"
              type="text"
              class="form-input"
              required
              data-testid="constant-input-title"
            />
          </div>

          <div class="form-group flex-1">
            <label class="form-label">
              مقدار / شناسه سیستمی
            </label>
            <input
              v-model="form.constantValue"
              type="text"
              class="form-input font-mono dir-ltr"
              data-testid="constant-input-value"
            />
          </div>
        </div>

        <div class="form-row">
          <div class="form-group w-36 priority-group">
            <label class="form-label">ترتیب نمایش (اولویت)</label>
            <input
              v-model.number="form.priority"
              type="number"
              class="form-input"
              data-testid="constant-input-priority"
            />
          </div>

          <div class="form-group flex-1">
            <label class="form-label">رنگ نشانگر (کد رنگی یا نام)</label>
            <input
              v-model="form.color"
              type="text"
              class="form-input font-mono dir-ltr"
            />
          </div>
        </div>

        <div class="form-group">
          <label class="form-label">توضیحات تکمیلی</label>
          <textarea
            v-model="form.desc"
            rows="2"
            class="form-textarea"
          />
        </div>

        <div class="toggle-card">
          <div class="toggle-info">
            <span class="toggle-title">غیرفعال‌سازی این آیتم</span>
            <span class="toggle-subtitle">آیتم‌های غیرفعال در لیست‌های کشویی فرم‌ها نشان داده نمی‌شوند.</span>
          </div>
          <q-toggle v-model="form.disabled" color="negative" dense />
        </div>

        <!-- Footer Actions (Sticky at bottom of scrollable area) -->
        <div class="modal-footer">
          <button type="button" class="btn-cancel" @click="closeModal">انصراف</button>
          <button type="submit" class="btn-submit" :disabled="isSubmitting" data-testid="constant-submit-btn">
            <Save v-if="!isSubmitting" class="w-4 h-4 ml-1.5" />
            <q-spinner v-else size="18px" class="ml-1.5" />
            <span>{{ mode === 'edit' ? 'ذخیره تغییرات' : 'ثبت در سامانه' }}</span>
          </button>
        </div>
      </form>
    </q-card>
  </q-dialog>
</template>

<style scoped>
.modal-card {
  width: 100%;
  max-width: 580px;
  max-height: calc(100dvh - 2rem);
  display: flex;
  flex-direction: column;
  background-color: var(--card);
  color: var(--foreground);
  border-radius: var(--radius-xl, 1rem);
  border: 1px solid var(--border);
  box-shadow: 0 20px 25px -5px rgba(0, 0, 0, 0.35);
  overflow: hidden;
}

.modal-header {
  display: flex;
  align-items: center;
  gap: 0.875rem;
  padding: 1rem 1.25rem;
  border-bottom: 1px solid var(--border);
  background-color: var(--card);
  color: var(--foreground);
  flex-shrink: 0;
}

.header-icon-box {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 2.5rem;
  height: 2.5rem;
  border-radius: var(--radius-md, 0.5rem);
  background-color: oklch(from var(--primary) l c h / 12%);
  color: var(--primary);
  flex-shrink: 0;
}

.icon-header {
  width: 1.25rem;
  height: 1.25rem;
}

.header-text {
  flex: 1;
}

.modal-title {
  margin: 0;
  font-size: 1rem;
  font-weight: 700;
  color: var(--foreground);
}

.close-btn {
  background: transparent;
  border: none;
  cursor: pointer;
  color: var(--muted-foreground);
  padding: 0.375rem;
  border-radius: var(--radius-sm, 0.25rem);
  display: flex;
  align-items: center;
  justify-content: center;
  transition: all 0.15s;
}

.close-btn:hover {
  background-color: var(--muted);
  color: var(--destructive);
}

.modal-form {
  padding: 1.25rem;
  display: flex;
  flex-direction: column;
  gap: 0.875rem;
  overflow-y: auto;
  flex: 1;
  min-height: 0;
  background-color: var(--card);
  color: var(--foreground);
}

.parent-info-pill {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  padding: 0.5rem 0.75rem;
  border-radius: var(--radius-md, 0.5rem);
  background-color: oklch(from var(--primary) l c h / 8%);
  border: 1px solid oklch(from var(--primary) l c h / 20%);
  color: var(--primary);
  flex-shrink: 0;
}

.form-row {
  display: flex;
  gap: 0.875rem;
}

@media (max-width: 600px) {
  .form-row {
    flex-direction: column;
  }
  .priority-group {
    width: 100% !important;
  }
}

.form-group {
  display: flex;
  flex-direction: column;
  gap: 0.375rem;
}

.form-label {
  font-size: 0.8125rem;
  font-weight: 600;
  color: var(--foreground);
}

.form-input,
.form-textarea {
  width: 100%;
  padding: 0.5625rem 0.75rem;
  border-radius: var(--radius-md, 0.5rem);
  font-size: 0.875rem;
  border: 1px solid var(--border);
  background-color: var(--background);
  color: var(--foreground);
  outline: none;
  transition: border-color 0.15s;
}

.form-input:focus,
.form-textarea:focus {
  border-color: var(--primary);
  box-shadow: 0 0 0 3px oklch(from var(--primary) l c h / 15%);
}

.toggle-card {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0.625rem 0.875rem;
  border-radius: var(--radius-md, 0.5rem);
  border: 1px dashed var(--border);
  background-color: var(--muted);
  color: var(--foreground);
  flex-shrink: 0;
}

.toggle-info {
  display: flex;
  flex-direction: column;
}

.toggle-title {
  font-size: 0.8125rem;
  font-weight: 600;
  color: var(--foreground);
}

.toggle-subtitle {
  font-size: 0.75rem;
  color: var(--muted-foreground);
}

.modal-footer {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 0.75rem;
  margin-top: auto;
  padding-top: 0.75rem;
  border-top: 1px solid var(--border);
  background-color: var(--card);
  position: sticky;
  bottom: 0;
  z-index: 5;
  flex-shrink: 0;
}

.btn-cancel {
  padding: 0.5625rem 1.125rem;
  border-radius: var(--radius-md, 0.5rem);
  font-size: 0.875rem;
  font-weight: 500;
  border: 1px solid var(--border);
  background-color: var(--background);
  color: var(--muted-foreground);
  cursor: pointer;
  transition: all 0.15s;
}

.btn-cancel:hover {
  background-color: var(--muted);
  color: var(--foreground);
}

.btn-submit {
  display: flex;
  align-items: center;
  padding: 0.5625rem 1.375rem;
  border-radius: var(--radius-md, 0.5rem);
  font-size: 0.875rem;
  font-weight: 600;
  border: none;
  background-color: var(--primary);
  color: var(--primary-foreground);
  cursor: pointer;
  transition: opacity 0.15s;
}

.btn-submit:hover:not(:disabled) {
  opacity: 0.9;
}

.btn-submit:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.dir-ltr {
  direction: ltr;
  text-align: left;
}

@media (max-height: 650px) {
  .modal-card {
    max-height: 96vh;
  }
  .modal-header {
    padding: 0.625rem 1rem;
  }
  .modal-form {
    padding: 0.75rem 1rem;
    gap: 0.625rem;
  }
  .header-icon-box {
    width: 2rem;
    height: 2rem;
  }
  .icon-header {
    width: 1rem;
    height: 1rem;
  }
}
</style>
