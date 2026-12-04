<script setup lang="ts">
import { ref, watch, computed, nextTick } from 'vue';
import { useQuasar } from 'quasar';
import { useUnitsStore } from 'src/stores/units';
import { useUnionsStore } from 'src/stores/unions';
import { statusLabels, type CaseStatus, type Unit } from 'src/types/asnaf';
import AutoCompleteSelect from 'src/components/common/AutoCompleteSelect.vue';
import { normalizeDigits } from 'src/utils/sharedValidators';
import { Building2, UserCheck, MapPin, Save, X, AlertCircle } from 'lucide-vue-next';

const props = defineProps<{
  readonly modelValue: boolean;
  readonly unit: Unit | null;
}>();

const emit = defineEmits<{
  (e: 'update:modelValue', value: boolean): void;
  (e: 'saved'): void;
}>();

const $q = useQuasar();
const unitsStore = useUnitsStore();
const unionsStore = useUnionsStore();

const formRef = ref<HTMLFormElement | null>(null);
const saving = ref(false);

const form = ref({
  businessUnitName: '',
  unionId: '',
  operatorFirstName: '',
  operatorLastName: '',
  operatorNationalCode: '',
  operatorPhoneNumber: '',
  businessUnitAddress: '',
  currentStatus: 'new_inspection',
  hasLicense: false,
  licenseNumber: '',
});

const touched = ref<Record<string, boolean>>({});
const submitted = ref(false);

watch(
  () => [props.modelValue, props.unit] as const,
  ([open, u]) => {
    if (open && u) {
      const parts = (u.operator || '').trim().split(/\s+/);
      const fallbackFirst = parts.length > 1 ? parts.slice(0, -1).join(' ') : parts[0] || '';
      const fallbackLast = parts.length > 1 ? parts[parts.length - 1] || '-' : '-';
      form.value = {
        businessUnitName: u.name || '',
        unionId: u.unionId || '',
        operatorFirstName: u.operatorFirstName || fallbackFirst,
        operatorLastName: u.operatorLastName || fallbackLast,
        operatorNationalCode: u.nationalId || '',
        operatorPhoneNumber: u.mobile || '',
        businessUnitAddress: u.address || '',
        currentStatus: u.status || 'new_inspection',
        hasLicense: Boolean(u.hasLicense),
        licenseNumber: u.licenseNumber || '',
      };
      touched.value = {};
      submitted.value = false;
    }
  },
  { immediate: true },
);

const unionOptions = computed(() =>
  unionsStore.unions.map((un) => ({ label: un.name, value: un.id })),
);

const statusOptions = computed(() =>
  Object.entries(statusLabels).map(([value, label]) => ({
    value,
    label,
  })),
);

const errors = computed(() => {
  const out: Record<string, string> = {};
  if (!form.value.businessUnitName.trim()) {
    out.businessUnitName = 'نام واحد صنفی را وارد کنید.';
  }
  const nid = normalizeDigits(form.value.operatorNationalCode.trim());
  if (nid && !/^\d{10}$/.test(nid)) {
    out.operatorNationalCode = 'کد ملی باید دقیقاً ۱۰ رقم عددی باشد.';
  }
  const phone = normalizeDigits(form.value.operatorPhoneNumber.trim());
  if (phone && !/^09\d{9}$/.test(phone)) {
    out.operatorPhoneNumber = 'شماره همراه باید ۱۱ رقم و با ۰۹ شروع شود.';
  }
  if (form.value.hasLicense && !form.value.licenseNumber.trim()) {
    out.licenseNumber = 'در صورت داشتن پروانه، شماره پروانه کسب را وارد کنید.';
  }
  return out;
});

function showError(field: string): string | undefined {
  if (!touched.value[field] && !submitted.value) return undefined;
  return errors.value[field];
}

function markTouched(field: string): void {
  touched.value[field] = true;
}

async function handleSubmit(): Promise<void> {
  submitted.value = true;
  const u = props.unit;
  if (!u) return;

  if (Object.keys(errors.value).length > 0) {
    await nextTick();
    const firstInvalid = formRef.value?.querySelector<HTMLElement>('[aria-invalid="true"]');
    firstInvalid?.focus();
    return;
  }

  const targetUnionId = form.value.unionId || u.unionId;
  if (!u.backendId || !targetUnionId) {
    $q.notify({
      type: 'warning',
      message: 'شناسه سرور یا اتحادیه واحد صنفی موجود نیست.',
      position: 'top',
    });
    return;
  }

  saving.value = true;
  try {
    await unitsStore.updateShopAsync(u.backendId, {
      id: u.backendId,
      unionId: targetUnionId,
      missionId: u.missionId || undefined,
      businessUnitName: form.value.businessUnitName.trim(),
      operatorFirstName: form.value.operatorFirstName.trim() || '-',
      operatorLastName: form.value.operatorLastName.trim() || '-',
      operatorNationalCode: normalizeDigits(form.value.operatorNationalCode.trim()) || undefined,
      operatorPhoneNumber: normalizeDigits(form.value.operatorPhoneNumber.trim()) || undefined,
      businessUnitAddress: form.value.businessUnitAddress.trim() || undefined,
      latitude: u.latitude ?? u.x ?? 31.3183,
      longitude: u.longitude ?? u.y ?? 48.6706,
      neighborhoodConstantId: u.neighborhoodConstantId || undefined,
      municipalDistrictConstantId: u.municipalDistrictConstantId || undefined,
      inspectionReasonConstantId: u.inspectionReasonConstantId || undefined,
      currentStatus: (form.value.currentStatus as CaseStatus) || undefined,
      hasLicense: form.value.hasLicense,
      licenseNumber: form.value.hasLicense ? form.value.licenseNumber.trim() || undefined : undefined,
    });
    emit('update:modelValue', false);
    emit('saved');
    $q.notify({
      type: 'positive',
      message: 'اطلاعات واحد صنفی با موفقیت ویرایش شد.',
      position: 'top',
    });
  } catch (err: unknown) {
    const msg = err instanceof Error ? err.message : 'خطا در ویرایش واحد صنفی';
    $q.notify({ type: 'negative', message: msg, position: 'top' });
  } finally {
    saving.value = false;
  }
}
</script>

<template>
  <q-dialog
    :model-value="modelValue"
    persistent
    @update:model-value="emit('update:modelValue', $event)"
  >
    <div class="shop-edit-modal" dir="rtl" role="region" aria-labelledby="shop-edit-title">
      <header class="shop-modal-header">
        <div class="header-title-wrap">
          <div class="header-icon-badge">
            <Building2 class="icon-sm" />
          </div>
          <div>
            <h2 id="shop-edit-title" class="modal-title">ویرایش اطلاعات واحد صنفی</h2>
            <p class="modal-subtitle">اصلاح مشخصات واحد، متصدی، وضعیت پرونده و پروانه کسب</p>
          </div>
        </div>
        <button
          type="button"
          class="modal-close-btn"
          aria-label="بستن پنجره ویرایش"
          :disabled="saving"
          @click="emit('update:modelValue', false)"
        >
          <X class="icon-sm" />
        </button>
      </header>

      <form ref="formRef" class="shop-modal-form" novalidate @submit.prevent="handleSubmit">
        <div class="shop-modal-body">
          <!-- بخش ۱: مشخصات واحد صنفی -->
          <fieldset class="form-fieldset">
            <legend class="fieldset-legend">
              <Building2 class="icon-xs" />
              <span>مشخصات واحد صنفی و وضعیت پرونده</span>
            </legend>

            <div class="field-group">
              <label for="edit-shop-name" class="field-label">
                نام واحد صنفی <span class="req-star" aria-hidden="true">*</span>
              </label>
              <input
                id="edit-shop-name"
                v-model="form.businessUnitName"
                name="businessUnitName"
                type="text"
                required
                autofocus
                enterkeyhint="next"
                autocomplete="organization"
                class="modern-input"
                :aria-invalid="Boolean(showError('businessUnitName'))"
                :aria-describedby="showError('businessUnitName') ? 'err-shop-name' : undefined"
                @blur="markTouched('businessUnitName')"
              />
              <p v-if="showError('businessUnitName')" id="err-shop-name" class="field-error">
                <AlertCircle class="icon-xxs" />
                <span>{{ showError('businessUnitName') }}</span>
              </p>
            </div>

            <div class="two-col-grid">
              <div class="field-group">
                <label class="field-label">اتحادیه صنفی</label>
                <AutoCompleteSelect
                  :model-value="form.unionId"
                  :options="unionOptions"
                  placeholder="جستجو و انتخاب اتحادیه..."
                  @update:model-value="(val) => { form.unionId = String(val || ''); }"
                />
              </div>

              <div class="field-group">
                <label class="field-label">وضعیت پرونده</label>
                <AutoCompleteSelect
                  :model-value="form.currentStatus"
                  :options="statusOptions"
                  placeholder="جستجو و انتخاب وضعیت..."
                  @update:model-value="(val) => { if (val) form.currentStatus = String(val); }"
                />
              </div>
            </div>

            <div class="license-row">
              <label for="edit-shop-has-license" class="checkbox-inline-label">
                <input
                  id="edit-shop-has-license"
                  v-model="form.hasLicense"
                  type="checkbox"
                  class="modern-checkbox"
                />
                <span>دارای پروانه کسب معتبر</span>
              </label>
            </div>

            <div v-if="form.hasLicense" class="field-group">
              <label for="edit-shop-license-no" class="field-label">
                شماره پروانه کسب <span class="req-star" aria-hidden="true">*</span>
              </label>
              <input
                id="edit-shop-license-no"
                v-model="form.licenseNumber"
                name="licenseNumber"
                type="text"
                dir="ltr"
                autocorrect="off"
                autocapitalize="none"
                spellcheck="false"
                enterkeyhint="next"
                class="modern-input"
                :aria-invalid="Boolean(showError('licenseNumber'))"
                :aria-describedby="showError('licenseNumber') ? 'err-license-no' : undefined"
                @blur="markTouched('licenseNumber')"
              />
              <p v-if="showError('licenseNumber')" id="err-license-no" class="field-error">
                <AlertCircle class="icon-xxs" />
                <span>{{ showError('licenseNumber') }}</span>
              </p>
            </div>
          </fieldset>

          <!-- بخش ۲: مشخصات متصدی -->
          <fieldset class="form-fieldset">
            <legend class="fieldset-legend">
              <UserCheck class="icon-xs" />
              <span>مشخصات متصدی</span>
            </legend>

            <div class="two-col-grid">
              <div class="field-group">
                <label for="edit-op-first" class="field-label">نام متصدی</label>
                <input
                  id="edit-op-first"
                  v-model="form.operatorFirstName"
                  name="operatorFirstName"
                  type="text"
                  autocomplete="given-name"
                  enterkeyhint="next"
                  class="modern-input"
                />
              </div>

              <div class="field-group">
                <label for="edit-op-last" class="field-label">نام خانوادگی متصدی</label>
                <input
                  id="edit-op-last"
                  v-model="form.operatorLastName"
                  name="operatorLastName"
                  type="text"
                  autocomplete="family-name"
                  enterkeyhint="next"
                  class="modern-input"
                />
              </div>
            </div>

            <div class="two-col-grid">
              <div class="field-group">
                <label for="edit-op-nid" class="field-label">کد ملی (۱۰ رقم)</label>
                <input
                  id="edit-op-nid"
                  v-model="form.operatorNationalCode"
                  name="operatorNationalCode"
                  type="text"
                  inputmode="numeric"
                  maxlength="10"
                  dir="ltr"
                  autocorrect="off"
                  spellcheck="false"
                  enterkeyhint="next"
                  class="modern-input"
                  :aria-invalid="Boolean(showError('operatorNationalCode'))"
                  :aria-describedby="showError('operatorNationalCode') ? 'err-op-nid' : undefined"
                  @blur="markTouched('operatorNationalCode')"
                />
                <p v-if="showError('operatorNationalCode')" id="err-op-nid" class="field-error">
                  <AlertCircle class="icon-xxs" />
                  <span>{{ showError('operatorNationalCode') }}</span>
                </p>
              </div>

              <div class="field-group">
                <label for="edit-op-phone" class="field-label">شماره همراه (۱۱ رقم)</label>
                <input
                  id="edit-op-phone"
                  v-model="form.operatorPhoneNumber"
                  name="operatorPhoneNumber"
                  type="tel"
                  inputmode="tel"
                  maxlength="11"
                  dir="ltr"
                  autocomplete="tel"
                  enterkeyhint="next"
                  class="modern-input"
                  :aria-invalid="Boolean(showError('operatorPhoneNumber'))"
                  :aria-describedby="showError('operatorPhoneNumber') ? 'err-op-phone' : undefined"
                  @blur="markTouched('operatorPhoneNumber')"
                />
                <p v-if="showError('operatorPhoneNumber')" id="err-op-phone" class="field-error">
                  <AlertCircle class="icon-xxs" />
                  <span>{{ showError('operatorPhoneNumber') }}</span>
                </p>
              </div>
            </div>
          </fieldset>

          <!-- بخش ۳: نشانی -->
          <fieldset class="form-fieldset">
            <legend class="fieldset-legend">
              <MapPin class="icon-xs" />
              <span>نشانی واحد صنفی</span>
            </legend>

            <div class="field-group">
              <label for="edit-shop-addr" class="field-label">نشانی کامل</label>
              <textarea
                id="edit-shop-addr"
                v-model="form.businessUnitAddress"
                name="businessUnitAddress"
                rows="2"
                autocomplete="street-address"
                enterkeyhint="done"
                class="modern-textarea"
              />
            </div>
          </fieldset>
        </div>

        <footer class="shop-modal-footer">
          <button
            type="button"
            class="btn-cancel"
            :disabled="saving"
            @click="emit('update:modelValue', false)"
          >
            انصراف
          </button>
          <button
            type="submit"
            class="btn-submit"
            :disabled="saving"
          >
            <Save class="icon-xs" />
            <span>{{ saving ? 'در حال ذخیره...' : 'ذخیره تغییرات' }}</span>
          </button>
        </footer>
      </form>
    </div>
  </q-dialog>
</template>

<style scoped lang="scss">
.shop-edit-modal {
  width: 100%;
  max-width: 620px;
  max-height: 90dvh;
  display: flex;
  flex-direction: column;
  background: var(--card, #ffffff);
  color: var(--foreground, #0f172a);
  border-radius: 1rem;
  border: 1px solid var(--border, #e2e8f0);
  box-shadow: 0 24px 48px -12px rgba(15, 23, 42, 0.25);
  overflow: hidden;
  overscroll-behavior: contain;
}

.shop-modal-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  padding: 1rem 1.25rem;
  border-bottom: 1px solid var(--border, #e2e8f0);
  background: var(--muted, #f8fafc);
}

.header-title-wrap {
  display: flex;
  align-items: center;
  gap: 0.75rem;
}

.header-icon-badge {
  width: 2.5rem;
  height: 2.5rem;
  border-radius: 0.75rem;
  background: rgba(37, 99, 235, 0.12);
  color: #2563eb;
  display: flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
}

.modal-title {
  margin: 0;
  font-size: 1.05rem;
  font-weight: 800;
  line-height: 1.3;
}

.modal-subtitle {
  margin: 0.15rem 0 0;
  font-size: 0.78rem;
  color: var(--muted-foreground, #64748b);
}

.modal-close-btn {
  min-width: 44px;
  min-height: 44px;
  border: none;
  background: transparent;
  color: var(--muted-foreground, #64748b);
  border-radius: 0.5rem;
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  justify-content: center;

  &:hover:not(:disabled) {
    background: rgba(100, 116, 139, 0.12);
    color: var(--foreground, #0f172a);
  }
  &:focus-visible {
    outline: 3px solid #2563eb;
    outline-offset: 2px;
  }
}

.shop-modal-form {
  display: flex;
  flex-direction: column;
  min-height: 0;
  flex: 1;
}

.shop-modal-body {
  padding: 1.25rem;
  overflow-y: auto;
  overscroll-behavior: contain;
  display: flex;
  flex-direction: column;
  gap: 1.15rem;
}

.form-fieldset {
  border: 1px solid var(--border, #e2e8f0);
  border-radius: 0.75rem;
  padding: 1rem;
  margin: 0;
  display: flex;
  flex-direction: column;
  gap: 0.85rem;
}

.fieldset-legend {
  display: inline-flex;
  align-items: center;
  gap: 0.4rem;
  padding-inline: 0.5rem;
  font-size: 0.85rem;
  font-weight: 700;
  color: #1d4ed8;
}

.two-col-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 0.75rem;

  @media (max-width: 600px) {
    grid-template-columns: 1fr;
  }
}

.field-group {
  display: flex;
  flex-direction: column;
  gap: 0.3rem;
}

.field-label {
  font-size: 0.82rem;
  font-weight: 600;
  color: var(--foreground, #1e293b);
}

.req-star {
  color: #dc2626;
}

.modern-input,
.modern-textarea {
  font: inherit;
  font-size: max(1rem, 0.92rem);
  min-height: 44px;
  padding: 0.5rem 0.75rem;
  border-radius: 0.5rem;
  border: 1px solid #94a3b8;
  background: var(--background, #ffffff);
  color: var(--foreground, #0f172a);
  width: 100%;
  box-sizing: border-box;
  transition: border-color 0.15s ease, box-shadow 0.15s ease;

  &:focus-visible {
    outline: 3px solid rgba(37, 99, 235, 0.35);
    border-color: #2563eb;
  }

  &[aria-invalid='true'] {
    border-color: #dc2626;
    background: #fef2f2;
  }
}

.modern-textarea {
  min-height: 76px;
  resize: vertical;
}

.field-error {
  margin: 0;
  display: inline-flex;
  align-items: center;
  gap: 0.3rem;
  font-size: 0.78rem;
  font-weight: 600;
  color: #dc2626;
}

.license-row {
  padding-block: 0.25rem;
}

.checkbox-inline-label {
  display: inline-flex;
  align-items: center;
  gap: 0.5rem;
  font-size: 0.86rem;
  font-weight: 600;
  cursor: pointer;
  min-height: 44px;
}

.modern-checkbox {
  width: 1.15rem;
  height: 1.15rem;
  accent-color: #2563eb;
  cursor: pointer;
}

.shop-modal-footer {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 0.75rem;
  padding: 0.9rem 1.25rem;
  border-top: 1px solid var(--border, #e2e8f0);
  background: var(--muted, #f8fafc);
}

.btn-cancel,
.btn-submit {
  min-height: 44px;
  padding: 0.55rem 1.15rem;
  border-radius: 0.6rem;
  font-size: 0.88rem;
  font-weight: 700;
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  gap: 0.45rem;
  border: 1px solid transparent;

  &:focus-visible {
    outline: 3px solid #2563eb;
    outline-offset: 2px;
  }

  &:disabled {
    opacity: 0.6;
    cursor: not-allowed;
  }
}

.btn-cancel {
  background: transparent;
  border-color: var(--border, #cbd5e1);
  color: var(--foreground, #334155);
}

.btn-submit {
  background: #2563eb;
  color: #ffffff;

  &:hover:not(:disabled) {
    background: #1d4ed8;
  }
}

.icon-sm {
  width: 1.15rem;
  height: 1.15rem;
}
.icon-xs {
  width: 1rem;
  height: 1rem;
}
.icon-xxs {
  width: 0.9rem;
  height: 0.9rem;
}
</style>
