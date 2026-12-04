<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useSessionStore } from 'src/stores/session';
import { roleLabels } from 'src/types/auth';
import {
  inspectorLocationState,
  optionalInspectorLocationSync,
} from 'src/services/optionalInspectorLocationSync';
import logoLight from 'src/assets/logo-light.png';
import logoDark from 'src/assets/logo-dark.png';
import {
  Sun,
  Moon,
  ArrowRight,
  LogOut,
  User,
  MapPin,
  MapPinOff,
} from 'lucide-vue-next';

defineProps<{
  title?: string;
}>();

const route = useRoute();
const router = useRouter();
const sessionStore = useSessionStore();

const canGoBack = computed(() => route.path !== '/dashboard');
const brandLogo = computed(() => (sessionStore.theme === 'dark' ? logoDark : logoLight));
const userDisplayName = computed(() => {
  return sessionStore.session?.name || sessionStore.session?.username || '';
});

const userRoleTitle = computed(() => {
  const role = sessionStore.session?.role;
  if (role && roleLabels[role]) {
    return roleLabels[role];
  }
  const title = sessionStore.session?.roleTitle;
  if (title && title.trim() !== userDisplayName.value.trim()) {
    return title;
  }
  return '';
});

// Dropdown state for inspector user info popover (opens on hover, navigates on click)
const isMenuOpen = ref(false);
const userPillContainerRef = ref<HTMLElement | null>(null);
let hoverTimer: ReturnType<typeof setTimeout> | null = null;

function handleMouseEnter(): void {
  if (hoverTimer) {
    clearTimeout(hoverTimer);
    hoverTimer = null;
  }
  isMenuOpen.value = true;
}

function handleMouseLeave(): void {
  if (hoverTimer) {
    clearTimeout(hoverTimer);
  }
  hoverTimer = setTimeout(() => {
    isMenuOpen.value = false;
    hoverTimer = null;
  }, 150);
}

function navigateToProfile(): void {
  if (hoverTimer) {
    clearTimeout(hoverTimer);
    hoverTimer = null;
  }
  isMenuOpen.value = false;
  void router.push('/profile');
}

function handleClickOutside(e: MouseEvent): void {
  if (userPillContainerRef.value && !userPillContainerRef.value.contains(e.target as Node)) {
    isMenuOpen.value = false;
  }
}

function handleKeydown(e: KeyboardEvent): void {
  if (e.key === 'Escape') {
    isMenuOpen.value = false;
  }
}

watch(() => route.fullPath, () => {
  isMenuOpen.value = false;
});

onMounted(() => {
  window.addEventListener('click', handleClickOutside);
  window.addEventListener('keydown', handleKeydown);
});

onUnmounted(() => {
  if (hoverTimer) {
    clearTimeout(hoverTimer);
    hoverTimer = null;
  }
  window.removeEventListener('click', handleClickOutside);
  window.removeEventListener('keydown', handleKeydown);
});

function handleBack(): void {
  const currentPath = route.path;

  // ۱. در صورتی که داخل زیرپنل جزئیات واحد در همان مرحله هستیم (?unit=...)
  if (route.query.unit) {
    const nextQuery = { ...route.query };
    delete nextQuery.unit;
    void router.push({ path: currentPath, query: nextQuery });
    return;
  }

  // ۲. بازگشت از پرونده‌های منع پیگیری (۱ یا ۲ ماهه) به هاب کارت‌های منع پیگیری
  if (currentPath === '/missions/inspections/dismissed/cases') {
    void router.push('/missions/inspections/dismissed');
    return;
  }

  // ۳. بازگشت از زیرصفحات مراحل بازرسی به هاب بازرسی (/missions/inspections)
  if (
    currentPath.startsWith('/missions/inspections/') &&
    currentPath !== '/missions/inspections'
  ) {
    void router.push('/missions/inspections');
    return;
  }

  // ۴. بازگشت از زیرصفحات تخصیص به هاب تخصیص (/missions/assignments)
  if (
    currentPath.startsWith('/missions/assignments/') &&
    currentPath !== '/missions/assignments'
  ) {
    void router.push('/missions/assignments');
    return;
  }

  // ۵. بازگشت از هاب‌های ماموریت (GIS، تخصیص، بازرسی) به کارت مادر ماموریت‌ها
  if (
    currentPath === '/missions/gis' ||
    currentPath === '/missions/assignments' ||
    currentPath === '/missions/inspections'
  ) {
    void router.push('/missions');
    return;
  }

  // ۶. بازگشت از کارتابل کاربران، ماتریس نقش‌ها به هاب کاربران و نقش‌ها
  if (currentPath === '/settings/users' || currentPath === '/settings/roles') {
    void router.push('/settings/users-roles');
    return;
  }

  // ۷. بازگشت از زیربخش‌های تنظیمات (کاربران-نقش‌ها و ثوابت) به هاب تنظیمات (/settings)
  if (currentPath === '/settings/users-roles' || currentPath === '/settings/constants') {
    void router.push('/settings');
    return;
  }

  // ۸. بازگشت پیش‌فرض از کارت‌های مادر (ماموریت‌ها، اتحادیه‌ها، تنظیمات، پروفایل) به داشبورد
  void router.push('/dashboard');
}

const isInspectorRole = computed(() => {
  const role = sessionStore.session?.role;
  return role === 'inspector' || role === 'roomInspector';
});

async function handleGpsStatusClick(): Promise<void> {
  if (inspectorLocationState.status === 'active') return;
  const res = await optionalInspectorLocationSync.requestOrRecoverPermission();
  if (res !== 'granted') {
    optionalInspectorLocationSync.openGuideModal();
  }
}

async function handleLogout(): Promise<void> {
  if (isInspectorRole.value) {
    await optionalInspectorLocationSync.notifyOfflineAndStop();
  }
  sessionStore.logout();
  void router.replace('/');
}
</script>

<template>
  <header class="panel-header">
    <!-- Back Button for All Roles in Sub-pages (Hierarchical back) -->
    <button
      v-if="canGoBack"
      class="action-btn back-btn"
      @click="handleBack"
      aria-label="بازگشت به مرحله قبل"
      title="بازگشت به مرحله قبل"
      data-testid="header-back-btn"
    >
      <ArrowRight class="header-icon" />
    </button>
    
    <!-- Official Emblem Banner for All Roles -->
    <div
      class="inspector-brand-hero"
      data-testid="header-inspector-brand"
    >
      <img
        :src="brandLogo"
        alt="لوگوی اتاق اصناف"
        class="brand-logo-img"
      />
      <div class="brand-title-text">
        <span class="brand-title-main">سامانه جامع نظارت اصناف</span>
        <span class="brand-title-sub">شهرستان اهواز</span>
      </div>
    </div>

    <div class="header-actions">
      <!-- Live GPS Status Pill for Inspectors -->
      <button
        v-if="isInspectorRole && inspectorLocationState.status !== 'idle'"
        type="button"
        class="header-gps-pill"
        :class="inspectorLocationState.status === 'active' ? 'is-gps-active' : 'is-gps-blocked'"
        data-testid="header-inspector-gps-pill"
        :title="
          inspectorLocationState.status === 'active'
            ? 'موقعیت‌یاب (GPS) فعال است'
            : 'کلیک جهت فعال‌سازی یا رفع مسدودیت موقعیت مکانی (GPS)'
        "
        @click="handleGpsStatusClick"
      >
        <MapPin v-if="inspectorLocationState.status === 'active'" class="gps-pill-icon" />
        <MapPinOff v-else class="gps-pill-icon" />
        <span class="gps-pill-text">
          {{ inspectorLocationState.status === 'active' ? 'GPS فعال' : 'فعال‌سازی GPS' }}
        </span>
      </button>

      <!-- User Identity Tag beside Notification Bell (Interactive Dropdown on Hover, Navigate to /profile on Click) -->
      <div
        v-if="sessionStore.session"
        ref="userPillContainerRef"
        class="inspector-user-pill-container"
        @mouseenter="handleMouseEnter"
        @mouseleave="handleMouseLeave"
      >
        <button
          type="button"
          class="inspector-user-pill"
          :class="{ 'is-active': isMenuOpen }"
          data-testid="header-inspector-user-pill"
          aria-label="اطلاعات کاربر"
          :aria-expanded="isMenuOpen"
          @click="navigateToProfile"
        >
          <div class="user-pill-avatar">
            <User class="user-pill-icon" />
          </div>
          <div class="user-pill-details">
            <span class="user-pill-name">{{ userDisplayName }}</span>
            <span class="user-pill-union">{{ userRoleTitle }}</span>
          </div>
        </button>

        <!-- Submenu / Popover opening explicitly to the LEFT -->
        <transition name="popover-fade">
          <div
            v-if="isMenuOpen"
            class="user-popover-card"
            data-testid="header-inspector-dropdown"
          >
            <div class="user-popover-header">
              <div class="user-popover-avatar">
                <User class="user-popover-icon" />
              </div>
              <div class="user-popover-meta">
                <span class="user-popover-name">{{ userDisplayName }}</span>
                <span class="user-popover-role">{{ userRoleTitle }}</span>
              </div>
            </div>

            <div class="user-popover-divider" />

            <div class="user-popover-info-row">
              <span class="info-label">وضعیت حساب:</span>
              <span class="status-badge">
                <span class="status-dot" />
                {{ (sessionStore.session.isActive ?? true) ? 'فعال' : 'غیرفعال' }}
              </span>
            </div>

            <div class="user-popover-info-row">
              <span class="info-label">نام کاربری:</span>
              <span class="info-value font-mono" dir="ltr">{{ sessionStore.session.username || '—' }}</span>
            </div>

            <div class="user-popover-info-row">
              <span class="info-label">شماره همراه:</span>
              <span class="info-value font-mono" dir="ltr">{{ sessionStore.session.mobile || '—' }}</span>
            </div>
          </div>
        </transition>
      </div>

      <button class="action-btn" @click="sessionStore.toggleTheme" aria-label="تغییر تم" title="تغییر تم">
        <Sun v-if="sessionStore.theme === 'dark'" class="header-icon" />
        <Moon v-else class="header-icon" />
      </button>

      <button
        class="action-btn logout-btn"
        @click="handleLogout"
        aria-label="خروج از سامانه"
        title="خروج از سامانه"
        data-testid="header-logout-btn"
      >
        <LogOut class="header-icon" />
      </button>
    </div>
  </header>
</template>

<style scoped lang="scss">
.panel-header {
  position: sticky;
  top: 0;
  z-index: 20;
  display: flex;
  height: var(--header-height, 4.5rem);
  box-sizing: border-box;
  align-items: center;
  gap: 0.75rem;
  border-bottom: 1px solid var(--border);
  background-color: var(--card);
  padding-inline: 1rem;

  @media (min-width: 768px) {
    padding-inline: 2rem;
  }
}

.menu-btn {
  display: flex;
  align-items: center;
  justify-content: center;
  background: none;
  border: none;
  color: var(--foreground);
  cursor: pointer;
  padding: 0.5rem;
  border-radius: var(--radius-md);
  transition: background-color 0.2s ease;

  &:hover {
    background-color: var(--muted);
  }
}

.current-section-title {
  font-size: 1rem;
  font-weight: 700;
  color: var(--foreground);
  margin: 0;
}

.inspector-brand-hero {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  flex-shrink: 0;

  .brand-logo-img {
    width: 3rem;
    height: 3rem;
    object-fit: contain;
    flex-shrink: 0;
    transition: filter 0.25s ease, transform 0.2s ease;

    @media (min-width: 640px) {
      width: 3.5rem;
      height: 3.5rem;
    }
  }

  .brand-title-text {
    display: none; // در ابعاد موبایل پنهان است تا با مشخصات کاربر و ابزارهای هدر همپوشانی نکند

    @media (min-width: 768px) {
      display: flex;
      flex-direction: column;
      justify-content: center;
      line-height: 1.25;
    }

    .brand-title-main {
      font-size: 0.875rem;
      font-weight: 800;
      color: var(--foreground);
      white-space: nowrap;
      letter-spacing: -0.015em;

      @media (min-width: 1024px) {
        font-size: 0.9375rem;
      }
    }

    .brand-title-sub {
      font-size: 0.75rem;
      font-weight: 500;
      color: var(--muted-foreground);
      white-space: nowrap;
      margin-top: 0.05rem;
    }
  }
}

.header-actions {
  margin-inline-start: auto;
  display: flex;
  align-items: center;
  gap: 0.35rem;
  flex-shrink: 0;
}

.inspector-user-pill-container {
  position: relative;
  display: flex;
  align-items: center;
}

.inspector-user-pill {
  position: relative;
  display: flex;
  align-items: center;
  gap: 0.5rem;
  padding-inline: 0.75rem;
  padding-block: 0.25rem;
  border-radius: var(--radius-lg);
  background-color: var(--muted);
  border: 1px solid var(--border);
  margin-inline-end: 0.25rem;
  flex-shrink: 0;
  cursor: pointer;
  color: inherit;
  font: inherit;
  text-align: start;
  transition: all 0.2s ease;

  &:hover,
  &.is-active {
    background-color: oklch(from var(--muted) l c h / 75%);
    border-color: var(--primary);
  }

  .user-pill-avatar {
    display: flex;
    align-items: center;
    justify-content: center;
    width: 1.75rem;
    height: 1.75rem;
    border-radius: 9999px;
    background-color: oklch(from var(--primary) l c h / 12%);
    color: var(--primary);
    flex-shrink: 0;
    transition: all 0.2s ease;
  }

  .user-pill-icon {
    width: 1rem;
    height: 1rem;
  }

  .user-pill-details {
    display: flex;
    flex-direction: column;
    line-height: 1.3;
  }

  .user-pill-name {
    font-size: 0.8125rem;
    font-weight: 700;
    color: var(--foreground);
    white-space: nowrap;
  }

  .user-pill-union {
    font-size: 0.6875rem;
    color: var(--muted-foreground);
    white-space: nowrap;
  }

  // در اندازه موبایل: فقط آیکون شخص نمایش داده می‌شود و با کلیک روی آن زیرمنو باز می‌شود
  @media (max-width: 768px) {
    width: 2.25rem;
    height: 2.25rem;
    padding: 0;
    justify-content: center;
    border-radius: var(--radius-md);
    background-color: transparent;
    border: none;
    margin-inline-end: 0;

    .user-pill-avatar {
      width: 2.25rem;
      height: 2.25rem;
      border-radius: var(--radius-md);
      background-color: var(--muted);
      border: 1px solid var(--border);
      color: var(--foreground);
    }

    .user-pill-icon {
      width: 1.125rem;
      height: 1.125rem;
    }

    &:hover .user-pill-avatar,
    &:focus-visible .user-pill-avatar,
    &.is-active .user-pill-avatar {
      background-color: oklch(from var(--primary) l c h / 12%);
      color: var(--primary);
      border-color: var(--primary);
    }

    .user-pill-details {
      display: none !important;
    }
  }
}

.user-popover-card {
  position: absolute;
  top: calc(100% + 8px);
  right: 0; // لبه راست منو دقیقاً با لبه راست دکمه تراز شده و کارت به سمت چپ باز می‌شود
  left: auto;
  z-index: 100;
  padding: 0.85rem 1rem;
  width: max-content;
  min-width: 13.5rem;
  max-width: min(18rem, calc(100vw - 1rem));
  direction: rtl;
  color: var(--foreground);
  background-color: var(--card);
  border-radius: 0.85rem;
  box-shadow: 0 10px 25px -5px rgba(0, 0, 0, 0.22), 0 8px 10px -6px rgba(0, 0, 0, 0.12);
  border: 1px solid var(--border);
  box-sizing: border-box;

  .user-popover-header {
    display: flex;
    align-items: center;
    gap: 0.65rem;

    .user-popover-avatar {
      display: flex;
      align-items: center;
      justify-content: center;
      width: 2.25rem;
      height: 2.25rem;
      border-radius: 9999px;
      background-color: oklch(from var(--primary) l c h / 12%);
      color: var(--primary);
      flex-shrink: 0;

      .user-popover-icon {
        width: 1.15rem;
        height: 1.15rem;
      }
    }

    .user-popover-meta {
      display: flex;
      flex-direction: column;
      gap: 0.15rem;

      .user-popover-name {
        font-size: 0.875rem;
        font-weight: 800;
        color: var(--foreground);
      }

      .user-popover-role {
        font-size: 0.725rem;
        color: var(--muted-foreground);
      }
    }
  }

  .user-popover-divider {
    height: 1px;
    background-color: var(--border);
    margin-block: 0.65rem;
  }

  .user-popover-info-row {
    display: flex;
    align-items: center;
    justify-content: space-between;
    font-size: 0.75rem;
    margin-block: 0.35rem;

    .info-label {
      color: var(--muted-foreground);
    }

    .info-value {
      font-weight: 600;
      color: var(--foreground);
      font-feature-settings: 'tnum';
    }

    .status-badge {
      display: inline-flex;
      align-items: center;
      gap: 0.35rem;
      font-weight: 700;
      color: #16a34a;

      .status-dot {
        width: 0.45rem;
        height: 0.45rem;
        border-radius: 9999px;
        background-color: #22c55e;
        box-shadow: 0 0 6px rgba(34, 197, 94, 0.6);
      }
    }
  }
}

.popover-fade-enter-active,
.popover-fade-leave-active {
  transition: opacity 0.18s cubic-bezier(0.16, 1, 0.3, 1), transform 0.18s cubic-bezier(0.16, 1, 0.3, 1);
}

.popover-fade-enter-from,
.popover-fade-leave-to {
  opacity: 0;
  transform: translateY(-6px) scale(0.97);
}

.action-btn {
  position: relative;
  display: flex;
  align-items: center;
  justify-content: center;
  background: none;
  border: none;
  color: var(--foreground);
  cursor: pointer;
  width: 2.25rem;
  height: 2.25rem;
  border-radius: var(--radius-md);
  transition: background-color 0.15s ease;

  &:hover {
    background-color: var(--muted);
  }
}

.logout-btn {
  color: var(--destructive);

  &:hover {
    background-color: var(--destructive-bg);
    color: var(--destructive);
  }
}

.header-icon {
  width: 1.125rem;
  height: 1.125rem;
}

.header-gps-pill {
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  padding: 0.3rem 0.65rem;
  border-radius: 9999px;
  font-size: 0.72rem;
  font-weight: 700;
  border: 1px solid transparent;
  cursor: pointer;
  transition: all 0.15s ease;
}

.header-gps-pill.is-gps-active {
  background: rgba(22, 163, 74, 0.12);
  color: #16a34a;
  border-color: rgba(22, 163, 74, 0.3);
  cursor: default;
}

.header-gps-pill.is-gps-blocked {
  background: rgba(220, 38, 38, 0.12);
  color: #dc2626;
  border-color: rgba(220, 38, 38, 0.35);
}

.header-gps-pill.is-gps-blocked:hover {
  background: rgba(220, 38, 38, 0.2);
}

.gps-pill-icon {
  width: 0.9rem;
  height: 0.9rem;
}

@media (max-width: 480px) {
  .gps-pill-text {
    display: none;
  }
}
</style>
