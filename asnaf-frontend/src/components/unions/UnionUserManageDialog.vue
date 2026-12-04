<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import type { QForm } from 'quasar';
import { useQuasar } from 'quasar';
import { Save, Trash2, UserCog, UserPlus, X } from 'lucide-vue-next';
import BaseButton from 'src/components/common/BaseButton.vue';
import BaseInput from 'src/components/common/BaseInput.vue';
import BaseSelect from 'src/components/common/BaseSelect.vue';
import type { SelectOption } from 'src/components/common/BaseSelect.vue';
import { useUnionsStore } from 'src/stores/unions';
import type { UnionUserAccount, UpdateUserUnionPayload } from 'src/types/asnaf';
import {
  cleanPersianText,
  minLengthRule,
  mobileRule,
  nationalCodeRule,
  normalizeDigits,
  normalizeIranianMobile,
  normalizeUsername,
  requiredRule,
  usernameRule,
  type ValidationRule,
} from 'src/utils/sharedValidators';

interface Props {
  readonly modelValue: boolean;
  readonly unionId: string | null;
  readonly unionName?: string | undefined;
  readonly editingUser: UnionUserAccount | null;
}

const props = defineProps<Props>();

const emit = defineEmits<{
  (e: 'update:modelValue', value: boolean): void;
  (e: 'saved', user: UnionUserAccount): void;
  (e: 'deleted', userId: string): void;
}>();

const $q = useQuasar();
const unionsStore = useUnionsStore();

const formRef = ref<QForm | null>(null);
const isSaving = ref(false);
const isDeleting = ref(false);
const confirmDeleteMode = ref(false);
const errorMessage = ref<string | null>(null);

const firstName = ref('');
const lastName = ref('');
const nationalCode = ref('');
const phoneNumber = ref('');
const username = ref('');
const password = ref('');
const roleKey = ref<string | null>(null);
const isActive = ref(true);

const isEditMode = computed(() => props.editingUser !== null);

const systemRoleOptions: readonly SelectOption[] = [
  { label: 'مدیر سامانه', value: 'admin' },
  { label: 'مدیر اتاق اصناف', value: 'bossRoom' },
  { label: 'کاربر اتاق اصناف', value: 'room' },
  { label: 'بازرس اتاق اصناف', value: 'roomInspector' },
  { label: 'کاربر اتحادیه', value: 'union' },
  { label: 'بازرسان افتخاری', value: 'inspector' },
];

const roleKeyOptions = computed<SelectOption[]>(() => {
  if (isEditMode.value) {
    return [...systemRoleOptions];
  }
  return systemRoleOptions.filter((r) => r.value === 'union' || r.value === 'inspector');
});

const passwordRules = computed<ValidationRule[]>(() =>
  isEditMode.value
    ? [minLengthRule(6, 'کلمه عبور')]
    : [requiredRule('کلمه عبور'), minLengthRule(6, 'کلمه عبور')]
);

function requiredRoleRule(val: string | null): boolean | string {
  return val && val.trim().length > 0 ? true : 'انتخاب نوع کاربر (کاربر اتحادیه یا بازرس) الزامی است.';
}

function resolveDefaultRoleKey(): string | null {
  return roleKeyOptions.value[0]?.value ?? null;
}

function normalizeSystemRoleKey(rawKey?: string | null, rawTitle?: string | null): string {
  const k = (rawKey || '').trim().toLowerCase();
  if (k === 'bossroom') return 'bossRoom';
  if (k === 'roominspector' || k === 'inspectorroom') return 'roomInspector';
  if (k === 'admin') return 'admin';
  if (k === 'room') return 'room';
  if (k === 'inspector') return 'inspector';
  if (k === 'union') return 'union';

  const t = (rawTitle || '').trim();
  if (t.includes('اتاق') && t.includes('مدیر')) return 'bossRoom';
  if (t.includes('اتاق') && t.includes('بازرس')) return 'roomInspector';
  if (t.includes('اتاق')) return 'room';
  if (t.includes('سامانه') && t.includes('مدیر')) return 'admin';
  if (t.includes('افتخاری') || t.includes('بازرس')) return 'inspector';
  if (t.includes('اتحادیه')) return 'union';

  return 'union';
}

function populateForm(): void {
  errorMessage.value = null;
  confirmDeleteMode.value = false;

  if (props.editingUser) {
    firstName.value = props.editingUser.firstName;
    lastName.value = props.editingUser.lastName;
    nationalCode.value = props.editingUser.nationalCode;
    phoneNumber.value = props.editingUser.phoneNumber;
    username.value = props.editingUser.username;
    password.value = '';
    roleKey.value = normalizeSystemRoleKey(
      props.editingUser.roleKey,
      props.editingUser.roleTitle
    );
    isActive.value = props.editingUser.isActive;
  } else {
    firstName.value = '';
    lastName.value = '';
    nationalCode.value = '';
    phoneNumber.value = '';
    username.value = '';
    password.value = '';
    roleKey.value = resolveDefaultRoleKey();
    isActive.value = true;
  }
  formRef.value?.resetValidation();
}

watch(
  () => [props.modelValue, props.editingUser?.id, props.unionId],
  ([open]) => {
    if (!open) return;
    if (unionsStore.roleTitleLookups.length === 0 && !unionsStore.loadingLookups) {
      void unionsStore.fetchLookups();
    }
    populateForm();
  },
  { immediate: true }
);

watch(
  () => unionsStore.roleTitleLookups,
  () => {
    if (props.modelValue && !props.editingUser && !roleKey.value) {
      roleKey.value = resolveDefaultRoleKey();
    }
  }
);

function closeDialog(): void {
  if (isSaving.value || isDeleting.value) return;
  emit('update:modelValue', false);
}

async function handleSave(): Promise<void> {
  if (isSaving.value || isDeleting.value) return;

  const isValid = await formRef.value?.validate();
  const targetUnionId = props.editingUser?.unionId ?? props.unionId;
  if (!isValid || !targetUnionId || !roleKey.value) return;

  const cleanFirst = cleanPersianText(normalizeDigits(firstName.value));
  const cleanLast = cleanPersianText(normalizeDigits(lastName.value));
  const cleanNational = normalizeDigits(nationalCode.value).trim().padStart(10, '0');
  const cleanPhone = normalizeIranianMobile(phoneNumber.value);
  const cleanUser = normalizeUsername(username.value);
  const cleanRoleKey = roleKey.value.trim().toLowerCase();
  const matchedOption = roleKeyOptions.value.find((o) => o.value === cleanRoleKey);
  const cleanRoleTitle =
    matchedOption?.label ?? (cleanRoleKey === 'inspector' ? 'بازرس' : 'کاربر اتحادیه');

  isSaving.value = true;
  errorMessage.value = null;

  try {
    let saved: UnionUserAccount;

    if (props.editingUser) {
      const existing = props.editingUser;
      const payload: UpdateUserUnionPayload = {
        id: existing.id,
        unionId: targetUnionId,
        firstName: cleanFirst,
        lastName: cleanLast,
        username: cleanUser,
        nationalCode: cleanNational,
        phoneNumber: cleanPhone,
        roleKey: existing.roleKey || cleanRoleKey,
        roleTitle: existing.roleTitle || cleanRoleTitle,
        isActive: isActive.value,
        ...(password.value.trim().length > 0 ? { password: password.value } : {}),
      };
      saved = await unionsStore.updateUnionUser(payload);
      $q.notify({
        type: 'positive',
        message: `اطلاعات کاربر «${saved.fullName}» با موفقیت به‌روزرسانی شد.`,
        position: 'top',
      });
    } else {
      saved = await unionsStore.createUnionUser({
        unionId: targetUnionId,
        firstName: cleanFirst,
        lastName: cleanLast,
        username: cleanUser,
        nationalCode: cleanNational,
        phoneNumber: cleanPhone,
        password: password.value,
        roleKey: cleanRoleKey,
        roleTitle: cleanRoleTitle,
        isActive: isActive.value,
      });
      $q.notify({
        type: 'positive',
        message: `کاربر جدید «${saved.fullName}» در اتحادیه ثبت و در سامانه احراز هویت فعال شد.`,
        position: 'top',
      });
    }

    emit('saved', saved);
    emit('update:modelValue', false);
  } catch (err) {
    const msg = err instanceof Error ? err.message : 'خطا در ذخیره‌سازی کاربر اتحادیه';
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

async function handleDeleteUser(): Promise<void> {
  if (!props.editingUser || isDeleting.value || isSaving.value) return;

  isDeleting.value = true;
  errorMessage.value = null;

  try {
    const userId = props.editingUser.id;
    const fullName = props.editingUser.fullName;
    await unionsStore.deleteUnionUser(userId);
    $q.notify({
      type: 'positive',
      message: `حساب کاربری «${fullName}» با موفقیت حذف شد.`,
      position: 'top',
    });
    emit('deleted', userId);
    emit('update:modelValue', false);
  } catch (err) {
    const msg = err instanceof Error ? err.message : 'خطا در حذف کاربر اتحادیه';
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
    <div class="user-union-modal" data-testid="union-user-manage-dialog">
      <div class="modal-header">
        <div class="header-identity">
          <div class="header-icon-wrap">
            <component :is="isEditMode ? UserCog : UserPlus" class="header-icon" />
          </div>
          <div>
            <h3 class="header-title">
              {{ isEditMode ? 'ویرایش مشخصات کاربر اتحادیه' : 'تعریف کاربر جدید اتحادیه' }}
            </h3>
          </div>
        </div>

        <BaseButton
          variant="ghost"
          size="xs"
          :icon="X"
          :disable="isSaving || isDeleting"
          test-id="btn-close-union-user-dialog"
          @click="closeDialog"
        />
      </div>

      <q-form ref="formRef" greedy class="modal-form" @submit.prevent="handleSave">
        <div class="modal-body">
          <div class="form-grid">
            <div class="form-field">
              <BaseInput
                v-model="firstName"
                label="نام"
                required
                normalize-mode="persian"
                :maxlength="100"
                :rules="[requiredRule('نام')]"
                test-id="input-union-user-first-name"
              />
            </div>

            <div class="form-field">
              <BaseInput
                v-model="lastName"
                label="نام خانوادگی"
                required
                normalize-mode="persian"
                :maxlength="100"
                :rules="[requiredRule('نام خانوادگی')]"
                test-id="input-union-user-last-name"
              />
            </div>

            <div class="form-field">
              <BaseSelect
                v-model="roleKey"
                label="نقش کاربری در سامانه"
                :options="roleKeyOptions"
                :disable="isEditMode"
                required
                :rules="[requiredRoleRule]"
                test-id="select-union-user-role"
              />
            </div>

            <div class="form-field">
              <BaseInput
                v-model="nationalCode"
                label="کد ملی"
                dir="ltr"
                required
                normalize-mode="digits"
                :maxlength="10"
                :rules="[requiredRule('کد ملی'), nationalCodeRule()]"
                test-id="input-union-user-national-code"
              />
            </div>

            <div class="form-field">
              <BaseInput
                v-model="phoneNumber"
                label="شماره همراه"
                type="tel"
                dir="ltr"
                required
                normalize-mode="mobile"
                :maxlength="11"
                :rules="[requiredRule('شماره همراه'), mobileRule()]"
                test-id="input-union-user-phone"
              />
            </div>

            <div class="form-field">
              <BaseInput
                v-model="username"
                label="نام کاربری (ورود به سامانه)"
                dir="ltr"
                required
                normalize-mode="username"
                :maxlength="50"
                autocomplete="username"
                :rules="[requiredRule('نام کاربری'), usernameRule()]"
                test-id="input-union-user-username"
              />
            </div>

            <div class="form-field full-width">
              <BaseInput
                v-model="password"
                :label="isEditMode ? 'کلمه عبور جدید (در صورت عدم تغییر خالی بگذارید)' : 'کلمه عبور ورود به سامانه'"
                type="password"
                dir="ltr"
                :required="!isEditMode"
                autocomplete="new-password"
                :rules="passwordRules"
                test-id="input-union-user-password"
                @submit="handleSave"
              />
            </div>

            <div class="form-field full-width status-toggle-row">
              <q-toggle
                v-model="isActive"
                color="primary"
                :label="isActive ? 'حساب کاربری فعال است (مجاز به ورود)' : 'حساب کاربری غیرفعال است'"
                data-testid="toggle-union-user-active"
              />
            </div>
          </div>

          <div v-if="errorMessage" class="backend-error-box" data-testid="union-user-error-box">
            {{ errorMessage }}
          </div>

          <div v-if="confirmDeleteMode && isEditMode" class="confirm-delete-strip" data-testid="confirm-delete-user-strip">
            <span>آیا از حذف دائمی این حساب کاربری اطمینان دارید؟</span>
            <div class="strip-actions">
              <BaseButton
                variant="secondary"
                size="xs"
                label="انصراف"
                :disable="isDeleting"
                test-id="btn-abort-delete-union-user"
                @click="confirmDeleteMode = false"
              />
              <BaseButton
                variant="danger"
                size="xs"
                :icon="Trash2"
                label="تایید حذف کاربر"
                :loading="isDeleting"
                test-id="btn-confirm-delete-union-user"
                @click="handleDeleteUser"
              />
            </div>
          </div>
        </div>

        <div class="modal-footer">
          <BaseButton
            v-if="isEditMode && !confirmDeleteMode"
            variant="soft-danger"
            size="sm"
            :icon="Trash2"
            label="حذف کاربر"
            :disable="isSaving || isDeleting"
            test-id="btn-request-delete-union-user"
            @click="confirmDeleteMode = true"
          />

          <div class="footer-end-actions">
            <BaseButton
              variant="secondary"
              label="انصراف"
              :disable="isSaving || isDeleting"
              test-id="btn-cancel-union-user"
              @click="closeDialog"
            />
            <BaseButton
              type="submit"
              variant="primary"
              :icon="Save"
              :label="isEditMode ? 'ذخیره تغییرات' : 'ایجاد کاربر اتحادیه'"
              :loading="isSaving"
              :disable="isDeleting"
              test-id="btn-save-union-user"
            />
          </div>
        </div>
      </q-form>
    </div>
  </q-dialog>
</template>

<style scoped lang="scss">
.user-union-modal {
  width: min(640px, 95vw);
  max-height: 92vh;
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

.status-toggle-row {
  padding: 0.5rem 0.75rem;
  border-radius: var(--radius-md);
  background-color: var(--muted);
  border: 1px solid var(--border);
  font-size: 0.82rem;
  font-weight: 600;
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

.confirm-delete-strip {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 0.75rem;
  padding: 0.75rem 0.9rem;
  border-radius: var(--radius-md);
  background-color: oklch(from var(--destructive) l c h / 10%);
  border: 1px solid oklch(from var(--destructive) l c h / 35%);
  color: var(--destructive);
  font-size: 0.8125rem;
  font-weight: 700;

  .strip-actions {
    display: flex;
    align-items: center;
    gap: 0.45rem;
  }
}

.modal-footer {
  flex-shrink: 0;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.5rem;
  padding: 0.875rem 1.25rem;
  background-color: var(--muted);
  border-block-start: 1px solid var(--border);

  .footer-end-actions {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    margin-inline-start: auto;
  }
}
</style>
