<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import type { QForm } from 'quasar';
import { useQuasar } from 'quasar';
import BaseButton from 'src/components/common/BaseButton.vue';
import BaseInput from 'src/components/common/BaseInput.vue';
import { useSessionStore } from 'src/stores/session';
import { roleLabels, type UserProfileDTO } from 'src/types/auth';
import {
  cleanPersianText,
  mobileRule,
  nationalCodeRule,
  normalizeDigits,
  normalizeIranianMobile,
  requiredRule,
} from 'src/utils/sharedValidators';
import {
  User,
  Phone,
  CreditCard,
  Building2,
  Save,
  CheckCircle2,
  AlertCircle,
  Hash,
  RefreshCw,
} from 'lucide-vue-next';

const $q = useQuasar();
const sessionStore = useSessionStore();

const formRef = ref<QForm | null>(null);
const profileData = ref<UserProfileDTO | null>(null);
const isLoading = ref(false);
const isSaving = ref(false);
const loadError = ref<string | null>(null);

const formName = ref('');
const formNationalCode = ref('');
const formMobile = ref('');
const formUsername = ref('');

const isAdmin = computed(() => sessionStore.session?.role === 'admin');

const userRoleAndOrg = computed(() => {
  if (profileData.value) {
    return profileData.value.organizationName
      ? `${profileData.value.roleTitle} — ${profileData.value.organizationName}`
      : profileData.value.roleTitle;
  }
  const roleTitle =
    sessionStore.session?.roleTitle ||
    (sessionStore.session?.role ? roleLabels[sessionStore.session.role] : '');
  const org = sessionStore.session?.org;
  if (roleTitle && org) return `${roleTitle} — ${org}`;
  return roleTitle || org || '—';
});

const accountStatusLabel = computed(() => {
  const active = profileData.value?.isActive ?? sessionStore.session?.isActive;
  if (active === undefined) return '—';
  return active ? 'فعال' : 'غیرفعال';
});

function fullNameRule(val: string): boolean | string {
  const cleaned = cleanPersianText(normalizeDigits(val));
  const parts = cleaned.split(/\s+/).filter(Boolean);
  return parts.length >= 2
    ? true
    : 'لطفاً نام و نام خانوادگی را به‌صورت کامل (با فاصله بین نام و نام خانوادگی) وارد کنید.';
}

function syncFormFromProfile(profile: UserProfileDTO): void {
  profileData.value = profile;
  formName.value = profile.fullName || `${profile.firstName} ${profile.lastName}`.trim();
  formNationalCode.value = profile.nationalCode || '';
  formMobile.value = profile.phoneNumber || '';
  formUsername.value = profile.username || '';
}

function syncFormFromSession(): void {
  const sess = sessionStore.session;
  if (!sess) return;
  formName.value = sess.name || '';
  formNationalCode.value = sess.nationalCode || '';
  formMobile.value = sess.mobile || '';
  formUsername.value = sess.username || '';
}

async function loadProfile(force = true): Promise<void> {
  isLoading.value = true;
  loadError.value = null;

  const profile = await sessionStore.fetchMyProfile(force);
  if (profile) {
    syncFormFromProfile(profile);
  } else {
    loadError.value = sessionStore.profileError || 'خطا در دریافت اطلاعات پروفایل کاربری از پایگاه داده.';
  }

  isLoading.value = false;
}

onMounted(() => {
  syncFormFromSession();
  void loadProfile(true);
});

watch(
  () => [
    sessionStore.session?.name,
    sessionStore.session?.nationalCode,
    sessionStore.session?.mobile,
    sessionStore.session?.username,
  ],
  () => {
    if (!isSaving.value && !profileData.value && sessionStore.session) {
      syncFormFromSession();
    }
  }
);

async function handleSaveProfile(): Promise<void> {
  if (!isAdmin.value || isSaving.value) return;

  const isValid = await formRef.value?.validate();
  if (!isValid) return;

  const cleanName = cleanPersianText(normalizeDigits(formName.value));
  const cleanNationalCode = normalizeDigits(formNationalCode.value).trim().padStart(10, '0');
  const cleanMobile = normalizeIranianMobile(formMobile.value);

  isSaving.value = true;
  loadError.value = null;

  try {
    const updated = await sessionStore.updateMyProfile({
      fullName: cleanName,
      nationalCode: cleanNationalCode,
      phoneNumber: cleanMobile,
    });
    syncFormFromProfile(updated);
    formRef.value?.resetValidation();

    $q.notify({
      type: 'positive',
      message: 'اطلاعات پروفایل کاربری در پایگاه داده با موفقیت به‌روزرسانی شد.',
      position: 'top',
    });
  } catch (err) {
    const msg = err instanceof Error ? err.message : 'خطا در ذخیره‌سازی اطلاعات پروفایل.';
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
  <div class="profile-card profile-info-card" data-testid="profile-info-card">
    <div class="card-header">
      <div class="header-icon-wrap">
        <User class="header-icon" />
      </div>
      <div class="header-titles">
        <h3 class="card-title">مشخصات هویتی و پرسنلی</h3>
      </div>
    </div>

    <!-- Database Loading State -->
    <div v-if="isLoading && !profileData && !formMobile && !formNationalCode" class="profile-state-box">
      <q-spinner color="primary" size="24px" />
      <span>در حال دریافت اطلاعات از پایگاه داده...</span>
    </div>

    <!-- Error Banner -->
    <div v-if="loadError" class="error-banner" data-testid="profile-load-error">
      <div class="error-banner-content">
        <AlertCircle class="error-icon" />
        <span>{{ loadError }}</span>
      </div>
      <BaseButton
        variant="ghost"
        size="sm"
        label="تلاش مجدد"
        :icon="RefreshCw"
        :loading="isLoading"
        @click="loadProfile(true)"
      />
    </div>

    <!-- Security Note Banner for Non-Admin Roles -->
    <div v-if="!isAdmin" class="read-only-banner" data-testid="profile-readonly-banner">
      <div class="banner-icon-box">
        <AlertCircle class="banner-icon" />
      </div>
      <div class="banner-text">
        <span class="banner-title">کنترل سطح دسترسی مشخصات فردی</span>
        <p class="banner-desc">
          اطلاعات هویتی و پرسنلی ثبت‌شده در این بخش صرفاً از طریق مدیریت ارشد سامانه قابل ویرایش می‌باشد. در صورت نیاز به تغییر اطلاعات، با مدیر سیستم تماس بگیرید.
        </p>
      </div>
    </div>

    <!-- Read-only Summary Grid for Non-Admin Roles -->
    <div v-if="!isAdmin" class="info-summary-grid" data-testid="profile-info-summary">
      <div class="summary-item">
        <span class="item-label">
          <User class="item-icon" />
          نام و نام خانوادگی
        </span>
        <strong class="item-value">{{ profileData?.fullName || sessionStore.session?.name || '—' }}</strong>
      </div>

      <div class="summary-item">
        <span class="item-label">
          <CreditCard class="item-icon" />
          کد ملی
        </span>
        <strong class="item-value font-mono" dir="ltr">
          {{ profileData?.nationalCode || sessionStore.session?.nationalCode || '—' }}
        </strong>
      </div>

      <div class="summary-item">
        <span class="item-label">
          <Phone class="item-icon" />
          شماره تلفن همراه ورود
        </span>
        <strong class="item-value font-mono" dir="ltr">
          {{ profileData?.phoneNumber || sessionStore.session?.mobile || '—' }}
        </strong>
      </div>

      <div class="summary-item">
        <span class="item-label">
          <Hash class="item-icon" />
          نام کاربری
        </span>
        <strong class="item-value font-mono" dir="ltr">
          {{ profileData?.username || sessionStore.session?.username || '—' }}
        </strong>
      </div>

      <div class="summary-item">
        <span class="item-label">
          <Building2 class="item-icon" />
          نقش و واحد سازمانی
        </span>
        <strong class="item-value">{{ userRoleAndOrg }}</strong>
      </div>

      <div class="summary-item">
        <span class="item-label">
          <CheckCircle2 class="item-icon" />
          وضعیت حساب کاربری
        </span>
        <strong class="item-value">{{ accountStatusLabel }}</strong>
      </div>
    </div>

    <!-- Editable Form for Admin -->
    <q-form
      v-else
      ref="formRef"
      class="profile-form-grid"
      data-testid="profile-edit-form"
      @submit.prevent="handleSaveProfile"
    >
      <BaseInput
        v-model="formName"
        label="نام و نام خانوادگی"
        dir="rtl"
        normalize-mode="persian"
        :maxlength="200"
        required
        :prefix-icon="User"
        :rules="[requiredRule('نام و نام خانوادگی'), fullNameRule]"
        test-id="profile-input-name"
      />

      <BaseInput
        v-model="formNationalCode"
        label="کد ملی"
        dir="ltr"
        normalize-mode="digits"
        :maxlength="10"
        required
        :prefix-icon="CreditCard"
        :rules="[requiredRule('کد ملی'), nationalCodeRule()]"
        test-id="profile-input-national"
      />

      <BaseInput
        v-model="formMobile"
        label="شماره تلفن همراه"
        type="tel"
        dir="ltr"
        normalize-mode="mobile"
        :maxlength="11"
        required
        :prefix-icon="Phone"
        :rules="[requiredRule('شماره تلفن همراه'), mobileRule()]"
        test-id="profile-input-mobile"
      />

      <BaseInput
        v-model="formUsername"
        label="نام کاربری"
        dir="ltr"
        disable
        :prefix-icon="Hash"
        test-id="profile-input-username"
      />

      <div class="form-actions full-width">
        <BaseButton
          type="submit"
          variant="primary"
          size="md"
          label="ذخیره تغییرات مشخصات"
          :icon="Save"
          :loading="isSaving"
          :disable="isLoading"
          test-id="profile-save-info-btn"
        />
      </div>
    </q-form>
  </div>
</template>

<style scoped lang="scss">
.profile-card {
  display: flex;
  flex-direction: column;
  gap: 1.25rem;
  padding: 1.5rem;
  border-radius: var(--radius-xl, 1rem);
  background-color: var(--card);
  border: 1px solid var(--border);
  box-shadow: 0 4px 20px -2px rgba(0, 0, 0, 0.04);
}

.card-header {
  display: flex;
  align-items: center;
  gap: 0.875rem;
  flex-wrap: wrap;
}

.header-icon-wrap {
  display: grid;
  place-items: center;
  width: 2.75rem;
  height: 2.75rem;
  border-radius: 0.75rem;
  background-color: oklch(from var(--primary) l c h / 12%);
  color: var(--primary);
  flex-shrink: 0;
}

.header-icon {
  width: 1.35rem;
  height: 1.35rem;
}

.header-titles {
  flex: 1;
}

.card-title {
  font-size: 1.1rem;
  font-weight: 800;
  color: var(--foreground);
  margin: 0;
}

.profile-state-box {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  padding: 1rem;
  border-radius: var(--radius-md, 0.5rem);
  background-color: var(--muted);
  color: var(--muted-foreground);
  font-size: 0.85rem;
}

.error-banner {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  flex-wrap: wrap;
  padding: 0.85rem 1rem;
  border-radius: var(--radius-md, 0.5rem);
  background-color: oklch(from var(--destructive) l c h / 10%);
  border: 1px solid oklch(from var(--destructive) l c h / 25%);
  color: var(--destructive);
  font-size: 0.825rem;
}

.error-banner-content {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.error-icon {
  width: 1.1rem;
  height: 1.1rem;
  flex-shrink: 0;
}

/* Security Note Banner */
.read-only-banner {
  display: flex;
  align-items: flex-start;
  gap: 0.75rem;
  padding: 1rem 1.15rem;
  border-radius: var(--radius-lg, 0.75rem);
  background-color: oklch(from #2563eb l c h / 7%);
  border: 1px solid oklch(from #2563eb l c h / 20%);
}

.banner-icon-box {
  display: grid;
  place-items: center;
  width: 2rem;
  height: 2rem;
  border-radius: 0.5rem;
  background-color: oklch(from #2563eb l c h / 14%);
  color: #2563eb;
  flex-shrink: 0;
}

.banner-icon {
  width: 1.15rem;
  height: 1.15rem;
}

.banner-text {
  flex: 1;
}

.banner-title {
  display: block;
  font-size: 0.85rem;
  font-weight: 700;
  color: var(--foreground);
}

.banner-desc {
  font-size: 0.785rem;
  color: var(--muted-foreground);
  margin: 0.25rem 0 0;
  line-height: 1.6;
}

/* Summary Grid */
.info-summary-grid {
  display: grid;
  grid-template-columns: repeat(1, 1fr);
  gap: 1rem;

  @media (min-width: 640px) {
    grid-template-columns: repeat(2, 1fr);
  }

  @media (min-width: 1024px) {
    grid-template-columns: repeat(3, 1fr);
  }
}

.summary-item {
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
  padding: 0.875rem 1rem;
  border-radius: var(--radius-md, 0.5rem);
  background-color: var(--muted);
  border: 1px solid var(--border);
}

.item-label {
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  font-size: 0.75rem;
  color: var(--muted-foreground);
}

.item-icon {
  width: 0.9rem;
  height: 0.9rem;
  color: var(--muted-foreground);
}

.item-value {
  font-size: 0.95rem;
  font-weight: 700;
  color: var(--foreground);
}

/* Form Grid */
.profile-form-grid {
  display: grid;
  grid-template-columns: repeat(1, 1fr);
  gap: 1.25rem;

  @media (min-width: 640px) {
    grid-template-columns: repeat(2, 1fr);
  }
}

.full-width {
  grid-column: 1 / -1;
}

.form-actions {
  display: flex;
  justify-content: flex-end;
  margin-top: 0.25rem;
}
</style>
