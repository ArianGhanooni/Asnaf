<script setup lang="ts">
import { ref, watch, computed, nextTick } from 'vue';
import type { Unit, OperatorFiveFields } from 'src/types/asnaf';
import { useUnitsStore } from 'src/stores/units';
import { useSessionStore } from 'src/stores/session';
import { useQuasar } from 'quasar';
import { UserCheck, Save, X, Store, Building2, MapPin, AlertCircle } from 'lucide-vue-next';

const props = defineProps<{
  modelValue: boolean;
  unit: Unit | null;
}>();

const emit = defineEmits<{
  (e: 'update:modelValue', value: boolean): void;
  (e: 'saved', unit: Unit): void;
}>();

const $q = useQuasar();
const unitsStore = useUnitsStore();
const sessionStore = useSessionStore();

const dialogRef = ref<HTMLDialogElement | null>(null);
const firstNameInputRef = ref<HTMLInputElement | null>(null);
const lastNameInputRef = ref<HTMLInputElement | null>(null);
const nationalIdInputRef = ref<HTMLInputElement | null>(null);
const mobileInputRef = ref<HTMLInputElement | null>(null);

const form = ref<OperatorFiveFields>({
  firstName: '',
  lastName: '',
  nationalId: '',
  birthDate: '',
  mobile: '',
});

const touched = ref({
  firstName: false,
  lastName: false,
  nationalId: false,
  mobile: false,
});

const errors = ref({
  firstName: '',
  lastName: '',
  nationalId: '',
  mobile: '',
});

const isSubmitting = ref(false);

function resetValidation(): void {
  touched.value = { firstName: false, lastName: false, nationalId: false, mobile: false };
  errors.value = { firstName: '', lastName: '', nationalId: '', mobile: '' };
}

watch(
  () => props.unit,
  (u) => {
    if (u) {
      const parts = u.operator.trim().split(' ').filter(Boolean);
      const fName = parts.length > 1 ? parts.slice(0, -1).join(' ') : parts[0] ?? '';
      const lName = parts.length > 1 ? parts[parts.length - 1] ?? '' : '';

      form.value = {
        firstName: fName,
        lastName: lName,
        nationalId: u.nationalId || '',
        birthDate: u.birthDate || '',
        mobile: u.mobile || '',
      };
      resetValidation();
    }
  },
  { immediate: true },
);

watch(
  () => props.modelValue,
  async (open) => {
    await nextTick();
    const dlg = dialogRef.value;
    if (!dlg) return;
    if (open) {
      if (!dlg.open) {
        dlg.showModal();
      }
      resetValidation();
    } else if (dlg.open) {
      dlg.close();
    }
  },
  { immediate: true },
);

function handleDialogClose(): void {
  if (props.modelValue) {
    emit('update:modelValue', false);
  }
}

function validateField(field: keyof typeof errors.value): string {
  if (field === 'firstName') {
    return form.value.firstName.trim() ? '' : 'وارد کردن نام متصدی الزامی است.';
  }
  if (field === 'lastName') {
    return form.value.lastName.trim() ? '' : 'وارد کردن نام خانوادگی متصدی الزامی است.';
  }
  if (field === 'nationalId') {
    const trimmed = form.value.nationalId.trim();
    if (!trimmed) return '';
    return /^\d{10}$/.test(trimmed) ? '' : 'کد ملی در صورت ورود باید دقیقاً ۱۰ رقم عددی باشد.';
  }
  if (field === 'mobile') {
    const trimmed = form.value.mobile.trim();
    if (!trimmed) return 'شماره تلفن همراه الزامی است.';
    return /^09\d{9}$/.test(trimmed) ? '' : 'شماره همراه باید ۱۱ رقم و با ۰۹ آغاز شود.';
  }
  return '';
}

function handleBlur(field: keyof typeof errors.value): void {
  touched.value[field] = true;
  errors.value[field] = validateField(field);
}

function handleInput(field: keyof typeof errors.value): void {
  if (errors.value[field]) {
    errors.value[field] = validateField(field);
  }
}

const hasChanged = computed(() => {
  if (!props.unit) return false;
  const currentFull = `${form.value.firstName.trim()} ${form.value.lastName.trim()}`.trim();
  return (
    currentFull !== props.unit.operator ||
    form.value.nationalId !== props.unit.nationalId ||
    form.value.mobile !== props.unit.mobile ||
    form.value.birthDate !== (props.unit.birthDate || '')
  );
});

function closeModal(): void {
  emit('update:modelValue', false);
}

function handleSave(): void {
  if (!props.unit || isSubmitting.value) return;

  const order: Array<{ key: keyof typeof errors.value; el: HTMLInputElement | null }> = [
    { key: 'firstName', el: firstNameInputRef.value },
    { key: 'lastName', el: lastNameInputRef.value },
    { key: 'nationalId', el: nationalIdInputRef.value },
    { key: 'mobile', el: mobileInputRef.value },
  ];

  let firstInvalidEl: HTMLInputElement | null = null;
  for (const item of order) {
    touched.value[item.key] = true;
    const msg = validateField(item.key);
    errors.value[item.key] = msg;
    if (msg && !firstInvalidEl) {
      firstInvalidEl = item.el;
    }
  }

  if (firstInvalidEl) {
    firstInvalidEl.focus();
    return;
  }

  isSubmitting.value = true;
  try {
    const user = sessionStore.session?.name ?? 'کارشناس بازرسی اماکن';
    const auditResult = unitsStore.editOperatorWithAudit(props.unit.id, form.value, user);

    $q.notify({
      type: 'positive',
      message: 'مشخصات متصدی با موفقیت به‌روزرسانی شد.',
      caption: auditResult.diffText.replace(/\n/g, ' · '),
      position: 'top',
    });

    emit('saved', props.unit);
    emit('update:modelValue', false);
  } catch (err: unknown) {
    const errorMsg = err instanceof Error ? err.message : 'خطا در ثبت تغییرات';
    $q.notify({ type: 'negative', message: errorMsg, position: 'top' });
  } finally {
    isSubmitting.value = false;
  }
}
</script>

<template>
  <dialog
    ref="dialogRef"
    class="edit-operator-dialog"
    dir="rtl"
    closedby="closerequest"
    aria-labelledby="edit-operator-title"
    data-testid="edit-operator-modal"
    @close="handleDialogClose"
  >
    <div class="dialog-shell">
      <header class="modal-header">
        <div class="header-content">
          <div class="header-icon-wrap" aria-hidden="true">
            <UserCheck class="header-icon" />
          </div>
          <h1 id="edit-operator-title" class="header-title">ویرایش مشخصات متصدی</h1>
        </div>
        <button
          type="button"
          class="btn-close"
          aria-label="بستن"
          @click="closeModal"
        >
          <X class="icon-sm" />
        </button>
      </header>

      <div class="modal-body">
        <section v-if="unit" class="locked-info-box" aria-label="اطلاعات واحد صنفی">
          <div class="locked-item">
            <span class="locked-label">
              <Store class="locked-icon" aria-hidden="true" />
              نام تابلو:
            </span>
            <span class="locked-val">{{ unit.name }}</span>
          </div>
          <div class="locked-item">
            <span class="locked-label">
              <Building2 class="locked-icon" aria-hidden="true" />
              اتحادیه:
            </span>
            <span class="locked-val">{{ unit.union }}</span>
          </div>
          <div class="locked-item">
            <span class="locked-label">
              <MapPin class="locked-icon" aria-hidden="true" />
              نشانی:
            </span>
            <span class="locked-val">{{ unit.address }}</span>
          </div>
        </section>

        <form class="operator-form" novalidate @submit.prevent="handleSave">
          <div class="form-group">
            <label class="form-label" for="op-fname">
              نام متصدی <span class="req-mark" aria-hidden="true">*</span>
            </label>
            <input
              id="op-fname"
              ref="firstNameInputRef"
              v-model="form.firstName"
              name="firstName"
              type="text"
              autocomplete="given-name"
              enterkeyhint="next"
              autofocus
              required
              class="form-input"
              :aria-invalid="errors.firstName ? 'true' : undefined"
              :aria-describedby="errors.firstName ? 'op-fname-err' : undefined"
              data-testid="input-operator-firstname"
              @blur="handleBlur('firstName')"
              @input="handleInput('firstName')"
            />
            <p v-if="errors.firstName" id="op-fname-err" class="field-error" role="alert">
              <AlertCircle class="err-icon" aria-hidden="true" />
              <span>{{ errors.firstName }}</span>
            </p>
          </div>

          <div class="form-group">
            <label class="form-label" for="op-lname">
              نام خانوادگی <span class="req-mark" aria-hidden="true">*</span>
            </label>
            <input
              id="op-lname"
              ref="lastNameInputRef"
              v-model="form.lastName"
              name="lastName"
              type="text"
              autocomplete="family-name"
              enterkeyhint="next"
              required
              class="form-input"
              :aria-invalid="errors.lastName ? 'true' : undefined"
              :aria-describedby="errors.lastName ? 'op-lname-err' : undefined"
              data-testid="input-operator-lastname"
              @blur="handleBlur('lastName')"
              @input="handleInput('lastName')"
            />
            <p v-if="errors.lastName" id="op-lname-err" class="field-error" role="alert">
              <AlertCircle class="err-icon" aria-hidden="true" />
              <span>{{ errors.lastName }}</span>
            </p>
          </div>

          <div class="form-group">
            <label class="form-label" for="op-national">کد ملی</label>
            <input
              id="op-national"
              ref="nationalIdInputRef"
              v-model="form.nationalId"
              name="nationalId"
              type="text"
              inputmode="numeric"
              pattern="\d{10}"
              maxlength="10"
              autocorrect="off"
              autocapitalize="none"
              spellcheck="false"
              enterkeyhint="next"
              class="form-input ltr-input"
              :aria-invalid="errors.nationalId ? 'true' : undefined"
              aria-describedby="op-national-help"
              data-testid="input-operator-nationalid"
              @blur="handleBlur('nationalId')"
              @input="handleInput('nationalId')"
            />
            <p
              id="op-national-help"
              :class="errors.nationalId ? 'field-error' : 'field-hint'"
              :role="errors.nationalId ? 'alert' : undefined"
            >
              <AlertCircle v-if="errors.nationalId" class="err-icon" aria-hidden="true" />
              <span>{{ errors.nationalId || 'اختیاری — در صورت ورود دقیقاً ۱۰ رقم عددی باشد.' }}</span>
            </p>
          </div>

          <div class="form-group">
            <label class="form-label" for="op-mobile">
              شماره تلفن همراه <span class="req-mark" aria-hidden="true">*</span>
            </label>
            <input
              id="op-mobile"
              ref="mobileInputRef"
              v-model="form.mobile"
              name="mobile"
              type="tel"
              inputmode="numeric"
              autocomplete="tel"
              pattern="09\d{9}"
              maxlength="11"
              autocorrect="off"
              autocapitalize="none"
              spellcheck="false"
              enterkeyhint="done"
              required
              class="form-input ltr-input"
              :aria-invalid="errors.mobile ? 'true' : undefined"
              aria-describedby="op-mobile-help"
              data-testid="input-operator-mobile"
              @blur="handleBlur('mobile')"
              @input="handleInput('mobile')"
            />
            <p
              id="op-mobile-help"
              :class="errors.mobile ? 'field-error' : 'field-hint'"
              :role="errors.mobile ? 'alert' : undefined"
            >
              <AlertCircle v-if="errors.mobile" class="err-icon" aria-hidden="true" />
              <span>{{ errors.mobile || '۱۱ رقم با ۰۹ (پیامک ابلاغ به این شماره ارسال می‌شود).' }}</span>
            </p>
          </div>

          <footer class="modal-footer">
            <button
              type="button"
              class="btn-cancel"
              @click="closeModal"
            >
              انصراف
            </button>
            <button
              type="submit"
              class="btn-save"
              :disabled="isSubmitting"
              data-testid="btn-save-operator-mutation"
            >
              <Save class="icon-sm" aria-hidden="true" />
              <span>{{ isSubmitting ? 'در حال ثبت...' : hasChanged ? 'ذخیره تغییرات' : 'تأیید و ذخیره' }}</span>
            </button>
          </footer>
        </form>
      </div>
    </div>
  </dialog>
</template>

<style scoped lang="scss">
.edit-operator-dialog {
  padding: 0;
  border: 1px solid var(--border, #e2e8f0);
  border-radius: var(--radius-xl, 1rem);
  background-color: var(--card, #ffffff);
  color: var(--card-foreground, #0f172a);
  box-shadow: 0 24px 50px -12px rgba(15, 23, 42, 0.35);
  width: min(34rem, calc(100vw - 2rem));
  max-height: min(90dvh, 46rem);
  margin: auto;
  overflow: hidden;
}

.edit-operator-dialog[open] {
  display: flex;
  flex-direction: column;
}

.edit-operator-dialog:modal {
  overscroll-behavior: contain;
}

.edit-operator-dialog::backdrop {
  overflow: hidden;
  overscroll-behavior: contain;
  background-color: rgba(15, 23, 42, 0.58);
  backdrop-filter: blur(4px);
}

.dialog-shell {
  display: flex;
  flex-direction: column;
  max-height: min(90dvh, 46rem);
}

.modal-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  padding: 1rem 1.25rem;
  background-color: var(--secondary, #f8fafc);
  border-block-end: 1px solid var(--border, #e2e8f0);
}

.header-content {
  display: flex;
  align-items: center;
  gap: 0.75rem;
}

.header-icon-wrap {
  display: grid;
  place-items: center;
  width: 2.5rem;
  height: 2.5rem;
  border-radius: 0.625rem;
  background-color: rgba(37, 99, 235, 0.12);
  color: var(--primary, #2563eb);
  flex-shrink: 0;
}

.header-icon {
  width: 1.25rem;
  height: 1.25rem;
}

.header-title {
  margin: 0;
  font-size: 1.0625rem;
  line-height: 1.4;
  font-weight: 700;
  color: var(--foreground, #0f172a);
}

.btn-close {
  display: grid;
  place-items: center;
  min-width: 48px;
  min-height: 48px;
  margin: -0.5rem;
  background: transparent;
  border: none;
  border-radius: 0.5rem;
  color: var(--muted-foreground, #64748b);
  cursor: pointer;

  &:hover {
    background-color: rgba(15, 23, 42, 0.06);
    color: var(--foreground, #0f172a);
  }

  &:focus-visible {
    outline: 3px solid var(--primary, #2563eb);
    outline-offset: 2px;
  }
}

.modal-body {
  padding: 1.25rem;
  overflow-y: auto;
  display: flex;
  flex-direction: column;
  gap: 1.25rem;
}

.locked-info-box {
  background-color: var(--secondary, #f8fafc);
  border: 1px solid var(--border, #e2e8f0);
  border-radius: 0.75rem;
  padding: 0.875rem 1rem;
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
}

.locked-item {
  display: grid;
  grid-template-columns: auto 1fr;
  align-items: baseline;
  gap: 0.625rem;
  font-size: 0.875rem;
  line-height: 1.5;
}

.locked-label {
  display: inline-flex;
  align-items: center;
  gap: 0.375rem;
  color: var(--muted-foreground, #64748b);
  font-weight: 600;
  white-space: nowrap;
}

.locked-icon {
  width: 0.95rem;
  height: 0.95rem;
}

.locked-val {
  color: var(--foreground, #0f172a);
  font-weight: 600;
}

.operator-form {
  display: flex;
  flex-direction: column;
}

.form-group {
  display: flex;
  flex-direction: column;
  gap: 0.375rem;
  margin-block-end: 1.25rem;
}

.form-label {
  font-size: 0.9375rem;
  line-height: 1.4;
  font-weight: 600;
  color: var(--foreground, #1e293b);
  padding-block: 4px;
}

.req-mark {
  color: #dc2626;
}

.form-input {
  width: 100%;
  min-height: 48px;
  padding: 0.625rem 0.875rem;
  font: inherit;
  font-size: max(1rem, 1em);
  line-height: 1.5;
  color: var(--foreground, #0f172a);
  background-color: var(--card, #ffffff);
  border: 1.5px solid #767676;
  border-radius: 0.625rem;
  box-sizing: border-box;
  transition: border-color 0.15s ease, box-shadow 0.15s ease;

  &:focus-visible {
    outline: 3px solid var(--primary, #2563eb);
    outline-offset: 2px;
    border-color: var(--primary, #2563eb);
  }

  &[aria-invalid='true'],
  &:user-invalid {
    border-color: #dc2626;
  }
}

.ltr-input {
  direction: ltr;
  text-align: left;
  font-variant-numeric: tabular-nums;
}

.field-hint {
  margin: 0;
  font-size: 0.8125rem;
  line-height: 1.4;
  color: var(--muted-foreground, #64748b);
}

.field-error {
  margin: 0;
  display: flex;
  align-items: center;
  gap: 0.375rem;
  font-size: 0.8125rem;
  line-height: 1.4;
  font-weight: 600;
  color: #dc2626;
}

.err-icon {
  width: 0.95rem;
  height: 0.95rem;
  flex-shrink: 0;
}

.modal-footer {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: 0.75rem;
  padding-block-start: 0.75rem;
  border-block-start: 1px solid var(--border, #e2e8f0);
}

.btn-cancel,
.btn-save {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 0.5rem;
  min-height: 48px;
  padding: 0.625rem 1.25rem;
  border-radius: 0.625rem;
  font: inherit;
  font-size: 0.9375rem;
  font-weight: 600;
  cursor: pointer;

  &:focus-visible {
    outline: 3px solid var(--primary, #2563eb);
    outline-offset: 2px;
  }
}

.btn-cancel {
  background-color: var(--secondary, #f1f5f9);
  color: var(--foreground, #334155);
  border: 1px solid var(--border, #cbd5e1);

  &:hover {
    background-color: #e2e8f0;
  }
}

.btn-save {
  background-color: #16a34a;
  color: #ffffff;
  border: none;

  &:hover:not(:disabled) {
    background-color: #15803d;
  }

  &:disabled {
    opacity: 0.65;
    cursor: not-allowed;
  }
}

.icon-sm {
  width: 1.125rem;
  height: 1.125rem;
}

@media (pointer: coarse) {
  .form-input,
  .btn-cancel,
  .btn-save {
    min-height: 52px;
  }
}
</style>
