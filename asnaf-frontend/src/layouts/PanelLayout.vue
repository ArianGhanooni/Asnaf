<script setup lang="ts">
import { computed, watch, onMounted, onBeforeUnmount } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useSessionStore } from 'src/stores/session';
import { isRouteAllowedForRole, type Section } from 'src/types/auth';
import PanelHeader from 'src/components/layout/PanelHeader.vue';
import InspectorLocationBanner from 'src/components/layout/InspectorLocationBanner.vue';
import AccessDenied from 'src/components/layout/AccessDenied.vue';
import { optionalInspectorLocationSync } from 'src/services/optionalInspectorLocationSync';

const route = useRoute();
const router = useRouter();
const sessionStore = useSessionStore();
const appVersion = (import.meta.env.VITE_APP_VERSION || 'dev').trim();

const navMap: Record<string, { label: string; section: Section }> = {
  '/dashboard': { label: 'داشبورد مرکزی', section: 'dashboard' },
  '/missions/navigation': { label: 'مسیریابی درون نرم‌افزاری', section: 'missions' },
  '/missions/gis': { label: 'پایش زنده و نقشه GIS ماموریت‌ها', section: 'missions' },
  '/missions/assignments/regional': { label: 'تخصیص سرکشی منطقه‌ای', section: 'missions' },
  '/missions/assignments/followup': { label: 'تخصیص پرونده‌های پیگیری', section: 'missions' },
  '/missions/assignments': { label: 'تخصیص ماموریت‌های بازرسی', section: 'missions' },
  '/missions/inspections/warnings': { label: 'اخطارهای ۷۲ ساعته بازرسی', section: 'missions' },
  '/missions/inspections/seal': { label: 'اقدام به پلمپ واحدهای صنفی', section: 'missions' },
  '/missions/inspections/dismissed': { label: 'منع پیگیری و مصالحه', section: 'missions' },
  '/missions/inspections/dismissed/cases': { label: 'پرونده‌های منع پیگیری', section: 'missions' },
  '/missions/inspections/unseal': { label: 'فک پلمپ واحدهای صنفی', section: 'missions' },
  '/missions/inspections/license': { label: 'دریافت پروانه کسب', section: 'missions' },
  '/missions/inspections/new': { label: 'ثبت سرکشی و بازرسی جدید', section: 'missions' },
  '/missions/inspections/field-register': { label: 'ثبت سرکشی و بازرسی جدید', section: 'missions' },
  '/missions/inspections': { label: 'گردش پرونده‌های بازرسی و نظارت میدانی', section: 'missions' },
  '/missions': { label: 'ماموریت‌های بازرسی', section: 'missions' },
  '/unions': { label: 'مدیریت اتحادیه‌های صنفی', section: 'unions' },
  '/reports': { label: 'گزارش‌گیری و تحلیل نظارتی', section: 'reports' },
  '/settings/users-roles': { label: 'مدیریت کاربران و نقش‌های سامانه', section: 'settings' },
  '/settings/users': { label: 'کاربران سامانه', section: 'settings' },
  '/settings/roles': { label: 'ماتریس نقش‌ها و سطوح دسترسی', section: 'settings' },
  '/settings/constants': { label: 'مدیریت ثوابت و تعاریف پایه', section: 'settings' },
  '/settings/zones': { label: 'مدیریت حریم منطقه', section: 'settings' },
  '/settings': { label: 'تنظیمات و پیکربندی سیستم', section: 'settings' },
  '/profile': { label: 'پروفایل و تنظیمات کاربری', section: 'profile' },
};

onMounted(() => {
  sessionStore.initSession();
  if (sessionStore.ready && !sessionStore.isAuthenticated) {
    void router.push('/');
  }
});

watch(
  () => [sessionStore.ready, sessionStore.isAuthenticated],
  ([ready, isAuth]) => {
    if (ready && !isAuth) {
      void router.push('/');
    }
  }
);

watch(
  () => [sessionStore.isAuthenticated, sessionStore.session?.role] as const,
  ([isAuth, role]) => {
    if (isAuth && (role === 'inspector' || role === 'roomInspector')) {
      void optionalInspectorLocationSync.startRealtime();
    } else {
      optionalInspectorLocationSync.stop();
    }
  },
  { immediate: true },
);

onBeforeUnmount(() => {
  optionalInspectorLocationSync.stop();
});

const currentNav = computed(() => {
  if (route.path === '/missions/inspections/dismissed') {
    return { label: 'منع پیگیری و مصالحه', section: 'missions' as Section };
  }
  if (route.path === '/missions/inspections/dismissed/cases') {
    const duration = route.query.duration as string;
    if (duration === '1m') return { label: 'منع پیگیری (مهلت ۱ ماهه)', section: 'missions' as Section };
    if (duration === '2m' || duration === '3m') return { label: 'منع پیگیری (مهلت ۲ ماهه)', section: 'missions' as Section };
    return { label: 'پرونده‌های منع پیگیری', section: 'missions' as Section };
  }
  const match = Object.entries(navMap).find(([path]) => route.path === path || route.path.startsWith(path + '/'));
  if (match) {
    return match[1];
  }
  return { label: 'پنل', section: 'dashboard' as Section };
});

const isAllowed = computed(() => {
  if (!sessionStore.session) return false;
  return isRouteAllowedForRole(sessionStore.session.role, route.path);
});
</script>

<template>
  <div v-if="sessionStore.isAuthenticated" class="panel-layout" dir="rtl">
    <!-- Main Content Area: 100% card-centric full-width without sidebar -->
    <div class="main-wrapper">
      <PanelHeader :title="currentNav.label" />
      <InspectorLocationBanner />

      <main class="page-content">
        <router-view v-if="isAllowed" />
        <AccessDenied v-else />
      </main>

      <footer class="app-version-footer" data-testid="app-version-footer" role="status" aria-label="نوار وضعیت سامانه">
        <span class="status-bar-left">سامانه هوشمند مدیریت و بازرسی اصناف</span>
        <span class="status-bar-version">
          <span>نسخه وب:</span>
          <code dir="ltr" class="app-version-code">{{ appVersion }}</code>
        </span>
      </footer>
    </div>
  </div>
  <div v-else class="loading-screen" />
</template>

<style scoped lang="scss">
.panel-layout {
  display: flex;
  min-height: 100vh;
  min-height: 100dvh;
  width: 100%;
  max-width: 100vw;
  background-color: var(--background);
  direction: rtl;
  position: relative;
}

.main-wrapper {
  display: flex;
  min-width: 0;
  width: 100%;
  max-width: 100%;
  margin-right: 0;
  margin-left: 0;
  flex: 1;
  flex-direction: column;
  min-height: 100vh;
  min-height: 100dvh;
}

.page-content {
  flex: 1;
  min-width: 0;
  max-width: 100%;
  padding: 1rem;

  @media (min-width: 768px) {
    padding: 2rem;
  }
}

.loading-screen {
  min-height: 100vh;
  background-color: var(--background);
}

.app-version-footer {
  position: sticky;
  bottom: 0;
  z-index: 30;
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 0.5rem;
  padding: 0.45rem 1rem calc(0.45rem + env(safe-area-inset-bottom, 0px));
  border-top: 1px solid var(--border);
  background: color-mix(in srgb, var(--card) 92%, transparent);
  backdrop-filter: blur(8px);
  color: var(--muted-foreground);
  font-size: 0.74rem;
}

.status-bar-version {
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
}

.app-version-code {
  font-family: ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, monospace;
  font-size: 0.74rem;
  font-weight: 700;
  color: var(--foreground);
  background: var(--muted);
  padding: 0.1rem 0.45rem;
  border-radius: 0.35rem;
}
</style>
