<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import type { QForm } from 'quasar';
import { useQuasar } from 'quasar';
import { Building2, Save, X } from 'lucide-vue-next';
import BaseButton from 'src/components/common/BaseButton.vue';
import BaseInput from 'src/components/common/BaseInput.vue';
import BaseSelect from 'src/components/common/BaseSelect.vue';
import type { SelectOption } from 'src/components/common/BaseSelect.vue';
import { useSessionStore } from 'src/stores/session';
import { useUnionsStore } from 'src/stores/unions';
import type { UnionRegistryItem } from 'src/types/asnaf';
import {
  cleanPersianText,
  normalizeIranianPhone,
  phoneRule,
  requiredRule,
} from 'src/utils/sharedValidators';

interface Props {
  readonly modelValue: boolean;
  readonly union: UnionRegistryItem | null;
}

const props = defineProps<Props>();

const emit = defineEmits<{
  (e: 'update:modelValue', value: boolean): void;
  (e: 'saved', union: UnionRegistryItem): void;
}>();

const $q = useQuasar();
const sessionStore = useSessionStore();
const unionsStore = useUnionsStore();

const currentRole = computed(() => sessionStore.session?.role);
const canEditUnionName = computed(
  () => !isEditMode.value || currentRole.value === 'admin' || currentRole.value === 'bossRoom'
);

const formRef = ref<QForm | null>(null);
const isSaving = ref(false);
const errorMessage = ref<string | null>(null);

const officialName = ref('');
const unionCategoryConstantId = ref<string | null>(null);
const presidentName = ref('');
const phoneNumber = ref('');
const address = ref('');

const isEditMode = computed(() => props.union !== null);

const categoryOptions = computed<SelectOption[]>(() =>
  unionsStore.categoryLookups.map((item) => ({
    label: item.title,
    value: item.id,
  }))
);

function requiredSelectRule(val: string | null): boolean | string {
  return val && val.trim().length > 0 ? true : 'انتخاب رسته صنفی اتحادیه الزامی است.';
}

function populateForm(): void {
  errorMessage.value = null;
  if (props.union) {
    officialName.value = props.union.officialName || props.union.name;
    unionCategoryConstantId.value = props.union.unionCategoryConstantId;
    presidentName.value = props.union.presidentName;
    phoneNumber.value = props.union.phone;
    address.value = props.union.address;
  } else {
    officialName.value = '';
    unionCategoryConstantId.value = unionsStore.categoryLookups[0]?.id ?? null;
    presidentName.value = '';
    phoneNumber.value = '';
    address.value = '';
  }
  formRef.value?.resetValidation();
}

watch(
  () => [props.modelValue, props.union?.id],
  ([open]) => {
    if (!open) return;
    if (unionsStore.categoryLookups.length === 0 && !unionsStore.loadingLookups) {
      void unionsStore.fetchLookups();
    }
    populateForm();
  },
  { immediate: true }
);

watch(
  () => unionsStore.categoryLookups,
  (list) => {
    if (props.modelValue && !props.union && !unionCategoryConstantId.value && list.length > 0) {
      unionCategoryConstantId.value = list[0]?.id ?? null;
    }
  }
);

function closeDialog(): void {
  if (isSaving.value) return;
  emit('update:modelValue', false);
}

async function handleSave(): Promise<void> {
  if (isSaving.value) return;

  const isValid = await formRef.value?.validate();
  if (!isValid || !unionCategoryConstantId.value) return;

  const cleanOfficialName = cleanPersianText(officialName.value);
  const cleanPresidentName = cleanPersianText(presidentName.value);
  const cleanPhone = normalizeIranianPhone(phoneNumber.value);
  const cleanAddress = cleanPersianText(address.value);

  isSaving.value = true;
  errorMessage.value = null;

  try {
    let savedUnion: UnionRegistryItem;

    if (props.union) {
      savedUnion = await unionsStore.updateUnion({
        id: props.union.id,
        officialName: cleanOfficialName,
        unionCategoryConstantId: unionCategoryConstantId.value,
        presidentName: cleanPresidentName,
        phoneNumber: cleanPhone,
        address: cleanAddress || undefined,
        disabled: props.union.disabled,
      });
      $q.notify({
        type: 'positive',
        message: `اطلاعات اتحادیه «${savedUnion.name}» با موفقیت ویرایش شد.`,
        position: 'top',
      });
    } else {
      savedUnion = await unionsStore.createUnion({
        officialName: cleanOfficialName,
        unionCategoryConstantId: unionCategoryConstantId.value,
        presidentName: cleanPresidentName,
        phoneNumber: cleanPhone,
        address: cleanAddress || undefined,
      });
      $q.notify({
        type: 'positive',
        message: `اتحادیه جدید «${savedUnion.name}» با موفقیت ثبت شد.`,
        position: 'top',
      });
    }

    emit('saved', savedUnion);
    emit('update:modelValue', false);
  } catch (err) {
    const msg = err instanceof Error ? err.message : 'خطا در ذخیره‌سازی اطلاعات اتحادیه';
    errorMessage.value = msg;
    $q.notify({
      type: 'negative',
      message: msg,
      position: 'top',
      timeout: 5000,
    });
  } finally {
    isSaving.value = false;
  }
}
</script>

<template>
  <q-dialog
    :model-value="modelValue"
    persistent
    @update:model-value="emit('update:modelValue', $event)"
  >
    <div class="edit-union-modal" data-testid="edit-union-dialog">
      <div class="modal-header">
        <div class="header-identity">
          <div class="header-icon-wrap">
            <Building2 class="header-icon" />
          </div>
          <div>
            <h3 class="header-title">
              {{ isEditMode ? 'ویرایش مشخصات اتحادیه صنفی' : 'ثبت اتحادیه صنفی جدید' }}
            </h3>
          </div>
        </div>

        <BaseButton
          variant="ghost"
          size="xs"
          :icon="X"
          :disable="isSaving"
          test-id="btn-close-edit-union-dialog"
          @click="closeDialog"
        />
      </div>

      <q-form ref="formRef" greedy class="modal-form" @submit.prevent="handleSave">
        <div class="modal-body">
          <div class="form-grid">
            <div class="form-field full-width">
              <BaseInput
                v-model="officialName"
                :label="isEditMode && !canEditUnionName ? 'نام رسمی اتحادیه (تنها مدیر سامانه و مدیر اتاق اصناف مجاز به تغییر هستند)' : 'نام رسمی اتحادیه'"
                required
                normalize-mode="persian"
                :maxlength="200"
                :rules="[requiredRule('نام رسمی اتحادیه')]"
                :disable="isSaving || !canEditUnionName"
                :readonly="!canEditUnionName"
                test-id="input-union-official-name"
              />
            </div>

            <div class="form-field">
              <BaseSelect
                v-model="unionCategoryConstantId"
                label="رسته / گروه صنفی"
                :options="categoryOptions"
                :loading="unionsStore.loadingLookups"
                required
                :rules="[requiredSelectRule]"
                test-id="select-union-category"
              />
            </div>

            <div class="form-field">
              <BaseInput
                v-model="presidentName"
                label="نام رئیس اتحادیه"
                required
                normalize-mode="persian"
                :maxlength="150"
                :rules="[requiredRule('نام رئیس اتحادیه')]"
                test-id="input-union-president"
              />
            </div>

            <div class="form-field full-width">
              <BaseInput
                v-model="phoneNumber"
                label="شماره تماس اتحادیه"
                type="tel"
                dir="ltr"
                required
                normalize-mode="phone"
                :maxlength="15"
                :rules="[requiredRule('شماره تماس'), phoneRule()]"
                test-id="input-union-phone"
              />
            </div>

            <div class="form-field full-width">
              <BaseInput
                v-model="address"
                label="آدرس دبیرخانه / دفتر اتحادیه"
                type="textarea"
                :rows="3"
                normalize-mode="persian"
                :maxlength="500"
                test-id="input-union-address"
                @submit="handleSave"
              />
            </div>
          </div>

          <div v-if="errorMessage" class="backend-error-box" data-testid="edit-union-error-box">
            {{ errorMessage }}
          </div>
        </div>

        <div class="modal-footer">
          <BaseButton
            variant="secondary"
            label="انصراف"
            :disable="isSaving"
            test-id="btn-cancel-edit-union"
            @click="closeDialog"
          />
          <BaseButton
            type="submit"
            variant="primary"
            :icon="Save"
            :label="isEditMode ? 'ذخیره تغییرات' : 'ثبت اتحادیه'"
            :loading="isSaving"
            test-id="btn-save-edit-union"
          />
        </div>
      </q-form>
    </div>
  </q-dialog>
</template>

<style scoped lang="scss">
.edit-union-modal {
  width: min(620px, 95vw);
  max-height: 90vh;
  background-color: var(--card);
  color: var(--card-foreground);
  border-radius: var(--radius-xl);
  border: 1px solid var(--border);
  box-shadow: 0 24px 60px rgba(0, 0, 0, 0.25);
  overflow: hidden;
  display: flex;
  flex-direction: column;
}

.modal-header {
  flex-shrink: 0;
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

  .header-icon-wrap {
    display: grid;
    place-items: center;
    width: 2.5rem;
    height: 2.5rem;
    border-radius: var(--radius-md);
    background-color: oklch(from var(--primary) l c h / 12%);
    color: var(--primary);
    flex-shrink: 0;
  }

  .header-icon {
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

.modal-form {
  display: flex;
  flex-direction: column;
  flex: 1 1 auto;
  min-height: 0;
}

.modal-body {
  flex: 1 1 auto;
  overflow-y: auto;
  overscroll-behavior: contain;
  padding: 1.25rem;
  display: flex;
  flex-direction: column;
  gap: 0.875rem;
}

.form-grid {
  display: grid;
  grid-template-columns: repeat(2, 1fr);
  gap: 0.875rem;

  @media (max-width: 640px) {
    grid-template-columns: 1fr;
  }
}

.form-field {
  min-width: 0;

  &.full-width {
    grid-column: 1 / -1;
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

.modal-footer {
  flex-shrink: 0;
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 0.5rem;
  padding: 0.875rem 1.25rem;
  background-color: var(--muted);
  border-block-start: 1px solid var(--border);
}
</style>
