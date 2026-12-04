<script setup lang="ts">
import type { Component } from 'vue';
import { ref, computed, onMounted } from 'vue';
import { useRouter } from 'vue-router';
import { useSessionStore } from 'src/stores/session';
import type { Role } from 'src/types/auth';
import { api } from 'src/boot/axios';
import logoLight from 'src/assets/logo-light.png';
import logoDark from 'src/assets/logo-dark.png';
import {
  Eye,
  EyeOff,
  Moon,
  Shield,
  ShieldCheck,
  User,
  Sun,
  Building2,
  UserCheck,
  Landmark,
  RefreshCw,
} from 'lucide-vue-next';

const router = useRouter();
const sessionStore = useSessionStore();
const appVersion = (import.meta.env.VITE_APP_VERSION || 'dev').trim();

const role = ref<Role>('room');
const username = ref('');
const pass = ref('');
const show = ref(false);
const captcha = ref('');
const captchaToken = ref('');
const captchaImg = ref('');
const loadingCaptcha = ref(false);
const submitting = ref(false);
const err = ref('');

const isDark = computed(() => sessionStore.theme === 'dark');
const currentLogo = computed(() => (isDark.value ? logoDark : logoLight));

onMounted(() => {
  sessionStore.initSession();
  if (sessionStore.ready && sessionStore.isAuthenticated) {
    router.push('/dashboard');
    return;
  }
  const logoutReason = sessionStorage.getItem('logout_reason') || sessionStorage.getItem('asnaf-logout-reason');
  if (logoutReason) {
    err.value = logoutReason;
    sessionStorage.removeItem('logout_reason');
    sessionStorage.removeItem('asnaf-logout-reason');
  }
  void fetchCaptcha();
});

async function fetchCaptcha(): Promise<void> {
  loadingCaptcha.value = true;
  try {
    const res = await api.get('/Captcha/Generate');
    captchaToken.value = res.data.captchaToken;
    captchaImg.value = res.data.captchaImageBase64;
    captcha.value = '';
  } catch (e) {
    console.error('Failed to load captcha', e);
  } finally {
    loadingCaptcha.value = false;
  }
}

const visibleRoles: { key: Role; label: string; icon: Component }[] = [
  { key: 'admin', label: 'مدیر سامانه', icon: Shield },
  { key: 'room', label: 'اتاق اصناف', icon: Landmark },
  { key: 'union', label: 'اتحادیه', icon: Building2 },
  { key: 'inspector', label: 'بازرسان', icon: UserCheck },
];

function selectRole(r: Role): void {
  role.value = r;
  err.value = '';
}

async function submitLogin(): Promise<void> {
  err.value = '';

  if (!username.value.trim()) {
    err.value = 'لطفاً نام کاربری را وارد نمایید.';
    return;
  }
  if (!pass.value) {
    err.value = 'لطفاً رمز عبور را وارد نمایید.';
    return;
  }
  if (!captcha.value.trim()) {
    err.value = 'کد امنیتی را وارد نمایید.';
    return;
  }

  submitting.value = true;
  try {
    await sessionStore.login({
      username: username.value,
      pass: pass.value,
      selectedRole: role.value,
      captchaToken: captchaToken.value,
      captchaInput: captcha.value,
    });
    router.push('/dashboard');
  } catch (e: any) {
    const message = e?.response?.data?.message || e?.message || 'خطا در احراز هویت و برقراری ارتباط با سرور';
    err.value = message;
    await fetchCaptcha();
  } finally {
    submitting.value = false;
  }
}
</script>

<template>
  <div :class="['login-page-container', { 'is-dark': isDark }]" dir="rtl">
    <!-- Retro CRT TV Glitch Map Background (with ~30% Balanced Overlay) -->
    <div class="crt-map-viewport" aria-hidden="true">
      <div class="crt-map-base" />
      <div class="crt-map-glitch crt-map-glitch-1" />
      <div class="crt-map-glitch crt-map-glitch-2" />
      <div class="crt-map-overlay" />
      <div class="crt-scanlines" />
      <div class="crt-roll-bar" />
    </div>

    <!-- Top Navigation Bar (Logo on Start, Theme Toggle on End) -->
    <header class="page-top-bar">
      <div class="brand-group">
        <div class="emblem-wrapper">
          <img :src="currentLogo" alt="نشان اتاق اصناف" class="emblem-img" />
        </div>
        <div class="brand-text">
          <span class="brand-title">اتاق اصناف ایران</span>
          <span class="brand-subtitle">استان خوزستان</span>
        </div>
      </div>

      <button
        class="theme-toggle-btn"
        @click="sessionStore.toggleTheme"
        aria-label="تغییر تم"
        data-testid="theme-toggle-btn"
      >
        <Sun v-if="isDark" class="icon-md" />
        <Moon v-else class="icon-md" />
      </button>
    </header>

    <!-- Centered Login Card Area with Pronounced Elevation Shadow -->
    <main class="login-center-wrapper">
      <div class="login-card">
        <div class="card-header">
          <h1 class="card-title">ورود به سامانه</h1>
        </div>

        <form class="login-form" @submit.prevent="submitLogin">
          <!-- Role Selector (اتاق اصناف، اتحادیه، بازرسان) -->
          <div class="role-grid">
            <button
              v-for="item in visibleRoles"
              :key="item.key"
              type="button"
              :class="['role-btn', { 'is-active': role === item.key }]"
              @click="selectRole(item.key)"
              :data-testid="`role-btn-${item.key}`"
            >
              <component :is="item.icon" class="icon-md" />
              <span>{{ item.label }}</span>
            </button>
          </div>

          <!-- Username Input -->
          <div class="field-group">
            <label for="u" class="field-label">نام کاربری</label>
            <div class="input-wrap">
              <User class="input-icon" />
              <input
                id="u"
                v-model="username"
                type="text"
                dir="ltr"
                class="form-input text-left pr-9"
                placeholder=""
                data-testid="login-username-input"
              />
            </div>
          </div>

          <!-- Password Input -->
          <div class="field-group">
            <label for="p" class="field-label">رمز عبور</label>
            <div class="input-wrap">
              <input
                id="p"
                v-model="pass"
                :type="show ? 'text' : 'password'"
                dir="ltr"
                class="form-input text-left pl-10"
                data-testid="login-password-input"
              />
              <button
                type="button"
                class="password-toggle-btn"
                @click="show = !show"
                aria-label="نمایش رمز"
                data-testid="password-toggle-btn"
              >
                <EyeOff v-if="show" class="icon-sm" />
                <Eye v-else class="icon-sm" />
              </button>
            </div>
          </div>

          <!-- Captcha -->
          <div class="field-group">
            <label for="c" class="field-label">کد امنیتی</label>
            <div class="captcha-row">
              <input
                id="c"
                v-model="captcha"
                type="text"
                dir="ltr"
                class="form-input text-center font-mono"
                placeholder="کد تصویر"
                data-testid="login-captcha-input"
              />
              <div
                class="captcha-badge cursor-pointer"
                @click="fetchCaptcha"
                title="برای دریافت کد جدید کلیک کنید"
                data-testid="login-captcha-badge"
              >
                <img
                  v-if="captchaImg"
                  :src="captchaImg"
                  alt="کد امنیتی"
                  class="captcha-image"
                />
                <span v-else-if="loadingCaptcha" class="text-xs">در حال بارگذاری...</span>
                <span v-else class="text-xs">تلاش مجدد</span>
                <button
                  type="button"
                  class="captcha-refresh-btn"
                  @click.stop="fetchCaptcha"
                  aria-label="تغییر کد امنیتی"
                >
                  <RefreshCw :class="['icon-xs', { 'spin-animation': loadingCaptcha }]" />
                </button>
              </div>
            </div>
          </div>

          <p v-if="err" class="error-banner">{{ err }}</p>

          <button
            type="submit"
            class="submit-btn"
            :disabled="submitting"
            data-testid="login-submit-btn"
          >
            <ShieldCheck v-if="!submitting" class="icon-md" />
            <span v-if="!submitting">ورود امن</span>
            <span v-else>در حال بررسی و احراز هویت...</span>
          </button>

          <p class="login-version-note" data-testid="login-app-version">
            نسخه وب: <code dir="ltr">{{ appVersion }}</code>
          </p>
        </form>
      </div>
    </main>
  </div>
</template>


<style scoped lang="scss">
@use 'src/css/login-crt.scss';
@use 'src/css/login-ui.scss';

.login-version-note {
  margin: 0.75rem 0 0;
  text-align: center;
  font-size: 0.75rem;
  color: var(--muted-foreground, #64748b);

  code {
    font-family: ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, monospace;
    font-weight: 700;
  }
}
</style>
