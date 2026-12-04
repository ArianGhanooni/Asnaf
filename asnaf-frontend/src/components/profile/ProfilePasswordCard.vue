<script setup lang="ts">
import { ref } from 'vue';
import { useQuasar } from 'quasar';
import { useSessionStore } from 'src/stores/session';
import {
  Lock,
  Eye,
  EyeOff,
  ShieldCheck,
  KeyRound,
  Check,
} from 'lucide-vue-next';

const $q = useQuasar();
const sessionStore = useSessionStore();

const curPass = ref('');
const newPass = ref('');
const confirmPass = ref('');

const showCur = ref(false);
const showNew = ref(false);
const showConfirm = ref(false);

const isSubmitting = ref(false);

function handleChangePassword(): void {
  if (!curPass.value.trim()) {
    $q.notify({
      type: 'negative',
      message: 'وارد کردن رمز عبور فعلی جهت تایید هویت الزامی است.',
      position: 'top',
    });
    return;
  }

  if (newPass.value.length < 6) {
    $q.notify({
      type: 'negative',
      message: 'کلمه عبور جدید باید حداقل حاوی ۶ کاراکتر باشد.',
      position: 'top',
    });
    return;
  }

  if (newPass.value !== confirmPass.value) {
    $q.notify({
      type: 'negative',
      message: 'تکرار کلمه عبور جدید با رمز عبور وارد شده مطابقت ندارد.',
      position: 'top',
    });
    return;
  }

  if (newPass.value === curPass.value) {
    $q.notify({
      type: 'warning',
      message: 'رمز عبور جدید نمی‌تواند همانند رمز عبور فعلی باشد.',
      position: 'top',
    });
    return;
  }

  isSubmitting.value = true;
  setTimeout(() => {
    isSubmitting.value = false;
    curPass.value = '';
    newPass.value = '';
    confirmPass.value = '';

    $q.notify({
      type: 'positive',
      message: 'کلمه عبور حساب کاربری شما با موفقیت تغییر یافت.',
      caption: `کاربر: ${sessionStore.session?.name ?? ''}`,
      position: 'top',
    });
  }, 500);
}
</script>

<template>
  <div class="profile-card profile-password-card" data-testid="profile-password-card">
    <div class="card-header">
      <div class="header-icon-wrap">
        <KeyRound class="header-icon" />
      </div>
      <div class="header-titles">
        <h3 class="card-title">تغییر کلمه عبور و امنیت ورود</h3>
      </div>
    </div>

    <form @submit.prevent="handleChangePassword" class="password-form-grid" data-testid="profile-password-form">
      <div class="form-field full-width">
        <label for="prof-cur-pass" class="field-label">رمز عبور فعلی حساب:</label>
        <div class="input-wrap">
          <input
            id="prof-cur-pass"
            v-model="curPass"
            :type="showCur ? 'text' : 'password'"
            dir="rtl"
            class="profile-input"
            data-testid="profile-current-password-input"
            placeholder="کلمه عبور فعلی خود را وارد کنید..."
            autocomplete="current-password"
          />
          <button
            type="button"
            class="toggle-eye-btn"
            aria-label="نمایش رمز فعلی"
            @click="showCur = !showCur"
          >
            <EyeOff v-if="showCur" class="icon-sm" />
            <Eye v-else class="icon-sm" />
          </button>
        </div>
      </div>

      <div class="form-field">
        <label for="prof-new-pass" class="field-label">رمز عبور جدید:</label>
        <div class="input-wrap">
          <input
            id="prof-new-pass"
            v-model="newPass"
            :type="showNew ? 'text' : 'password'"
            dir="rtl"
            class="profile-input"
            data-testid="profile-new-password-input"
            placeholder="حداقل ۶ کاراکتر لاتین..."
            autocomplete="new-password"
          />
          <button
            type="button"
            class="toggle-eye-btn"
            aria-label="نمایش رمز جدید"
            @click="showNew = !showNew"
          >
            <EyeOff v-if="showNew" class="icon-sm" />
            <Eye v-else class="icon-sm" />
          </button>
        </div>
      </div>

      <div class="form-field">
        <label for="prof-confirm-pass" class="field-label">تکرار رمز عبور جدید:</label>
        <div class="input-wrap">
          <input
            id="prof-confirm-pass"
            v-model="confirmPass"
            :type="showConfirm ? 'text' : 'password'"
            dir="rtl"
            class="profile-input"
            data-testid="profile-confirm-password-input"
            placeholder="تکرار رمز عبور جدید..."
            autocomplete="new-password"
          />
          <button
            type="button"
            class="toggle-eye-btn"
            aria-label="نمایش تکرار رمز"
            @click="showConfirm = !showConfirm"
          >
            <EyeOff v-if="showConfirm" class="icon-sm" />
            <Eye v-else class="icon-sm" />
          </button>
        </div>
      </div>

      <!-- Password Security Guidelines -->
      <div class="password-guidelines-box full-width" data-testid="password-guidelines">
        <h5 class="guidelines-title">
          <ShieldCheck class="icon-sm text-primary" />
          <span>معیارهای استاندارد امنیت کلمه عبور:</span>
        </h5>
        <ul class="guidelines-list">
          <li>حداقل ۶ کاراکتر و ترکیبی از حروف و ارقام انگلیسی</li>
          <li>عدم استفاده از اطلاعات قابل حدس (کد ملی، شماره موبایل یا ۱۲۳۴۵۶)</li>
          <li>توصیه به به‌روزرسانی منظم گذرواژه هر ۹۰ روز یک‌بار</li>
        </ul>
      </div>

      <div class="form-actions full-width">
        <button
          type="submit"
          class="btn-submit-password"
          :disabled="isSubmitting"
          data-testid="profile-change-password-btn"
        >
          <Lock class="btn-icon" />
          <span>{{ isSubmitting ? 'در حال ثبت...' : 'به‌روزرسانی رمز عبور' }}</span>
        </button>
      </div>
    </form>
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
}

.header-icon-wrap {
  display: grid;
  place-items: center;
  width: 2.75rem;
  height: 2.75rem;
  border-radius: 0.75rem;
  background-color: oklch(from #d97706 l c h / 12%);
  color: #d97706;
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

.password-form-grid {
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

.form-field {
  display: flex;
  flex-direction: column;
  gap: 0.45rem;
}

.field-label {
  font-size: 0.825rem;
  font-weight: 700;
  color: var(--foreground);
}

.input-wrap {
  position: relative;
  display: flex;
  align-items: center;
  width: 100%;
}

.profile-input {
  width: 100%;
  height: 2.85rem;
  border-radius: var(--radius-md, 0.5rem);
  border: 1px solid var(--border);
  background-color: var(--background);
  color: var(--foreground);
  direction: rtl;
  text-align: right;
  padding-inline-start: 1rem;
  padding-inline-end: 2.75rem;
  font-size: 0.9rem;
  outline: none;
  transition: all 0.15s ease;

  &::placeholder {
    color: var(--muted-foreground);
    opacity: 0.75;
  }

  &:focus {
    border-color: var(--primary);
    box-shadow: 0 0 0 3px oklch(from var(--primary) l c h / 15%);
  }
}

.toggle-eye-btn {
  position: absolute;
  inset-inline-end: 0.75rem;
  background: none;
  border: none;
  color: var(--muted-foreground);
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 0.35rem;
  border-radius: var(--radius-sm, 0.25rem);
  transition: color 0.15s ease;

  &:hover {
    color: var(--foreground);
  }
}

.icon-sm {
  width: 1rem;
  height: 1rem;
}

/* Guidelines Box */
.password-guidelines-box {
  display: flex;
  flex-direction: column;
  gap: 0.65rem;
  padding: 1rem 1.25rem;
  border-radius: var(--radius-lg, 0.75rem);
  background-color: var(--muted);
  border: 1px solid var(--border);
}

.guidelines-title {
  display: flex;
  align-items: center;
  gap: 0.45rem;
  font-size: 0.825rem;
  font-weight: 700;
  color: var(--foreground);
  margin: 0;
}

.guidelines-list {
  margin: 0;
  padding-inline-start: 1.25rem;
  font-size: 0.775rem;
  color: var(--muted-foreground);
  line-height: 1.7;
}

.form-actions {
  display: flex;
  justify-content: flex-end;
  margin-top: 0.5rem;
}

.btn-submit-password {
  display: inline-flex;
  align-items: center;
  gap: 0.45rem;
  padding: 0.65rem 1.75rem;
  border-radius: var(--radius-md, 0.5rem);
  border: none;
  background-color: var(--primary);
  color: #ffffff;
  font-size: 0.875rem;
  font-weight: 700;
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover:not(:disabled) {
    opacity: 0.92;
    transform: translateY(-1px);
    box-shadow: 0 4px 12px oklch(from var(--primary) l c h / 25%);
  }

  &:disabled {
    opacity: 0.6;
    cursor: not-allowed;
  }
}

.btn-icon {
  width: 1rem;
  height: 1rem;
}
</style>

