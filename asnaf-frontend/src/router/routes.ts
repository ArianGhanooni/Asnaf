import type { RouteRecordRaw } from 'vue-router';

const routes: RouteRecordRaw[] = [
  {
    path: '/',
    component: () => import('src/pages/LoginPage.vue'),
  },
  {
    path: '/',
    component: () => import('src/layouts/PanelLayout.vue'),
    children: [
      {
        path: 'dashboard',
        component: () => import('src/pages/DashboardPage.vue'),
      },
      // --- Missions Tree ---
      {
        path: 'missions',
        meta: { title: 'ماموریت‌های بازرسی' },
        component: () => import('src/pages/MissionsHubPage.vue'),
      },
      {
        path: 'missions/gis',
        meta: { title: 'پایش زنده و نقشه GIS ماموریت‌ها' },
        component: () => import('src/pages/MissionsPage.vue'),
      },
      {
        path: 'missions/navigation',
        meta: { title: 'مسیریابی درون نرم‌افزاری' },
        component: () => import('src/pages/InAppNavigationPage.vue'),
      },
      {
        path: 'missions/assignments',
        meta: { title: 'تخصیص ماموریت‌های بازرسی' },
        component: () => import('src/pages/assignments/AssignmentsHubPage.vue'),
      },
      {
        path: 'missions/assignments/regional',
        meta: { title: 'تخصیص سرکشی منطقه‌ای' },
        component: () => import('src/pages/assignments/RegionalAssignmentPage.vue'),
      },
      {
        path: 'missions/assignments/followup',
        meta: { title: 'تخصیص پرونده‌های پیگیری' },
        component: () => import('src/pages/assignments/FollowupAssignmentPage.vue'),
      },
      {
        path: 'missions/inspections',
        meta: { title: 'گردش پرونده‌های بازرسی و نظارت میدانی' },
        component: () => import('src/pages/UnitInspectionsPage.vue'),
      },
      {
        path: 'missions/inspections/warnings',
        meta: { title: 'اخطارهای ۷۲ ساعته بازرسی' },
        component: () => import('src/pages/inspections/InspectorWarningsPage.vue'),
      },
      {
        path: 'missions/inspections/seal',
        meta: { title: 'اقدام به پلمپ واحدهای صنفی' },
        component: () => import('src/pages/inspections/InspectorSealPage.vue'),
      },
      {
        path: 'missions/inspections/dismissed',
        meta: { title: 'منع پیگیری واحدهای صنفی' },
        component: () => import('src/pages/inspections/DismissedHubPage.vue'),
      },
      {
        path: 'missions/inspections/dismissed/cases',
        meta: { title: 'پرونده‌های منع پیگیری' },
        component: () => import('src/pages/inspections/InspectorDismissedPage.vue'),
      },
      {
        path: 'missions/inspections/unseal',
        meta: { title: 'فک پلمپ واحدهای صنفی' },
        component: () => import('src/pages/inspections/InspectorUnsealPage.vue'),
      },
      {
        path: 'missions/inspections/license',
        meta: { title: 'دریافت پروانه کسب' },
        component: () => import('src/pages/inspections/InspectorLicensePage.vue'),
      },
      {
        path: 'missions/inspections/new',
        alias: 'missions/inspections/field-register',
        meta: { title: 'ثبت سرکشی و بازرسی جدید' },
        component: () => import('src/pages/inspections/RegisterFieldInspectionPage.vue'),
      },
      // --- Unions ---
      {
        path: 'unions',
        meta: { title: 'مدیریت اتحادیه‌های صنفی' },
        component: () => import('src/pages/UnionsManagementPage.vue'),
      },
      // --- Reports (Admin Only) ---
      {
        path: 'reports',
        meta: { title: 'گزارش‌گیری و تحلیل نظارتی' },
        component: () => import('src/pages/reports/ReportsHubPage.vue'),
      },
      // --- Settings Tree ---
      {
        path: 'settings',
        meta: { title: 'تنظیمات و پیکربندی سیستم' },
        component: () => import('src/pages/settings/SettingsHubPage.vue'),
      },
      {
        path: 'settings/users-roles',
        meta: { title: 'مدیریت کاربران و نقش‌های سامانه' },
        component: () => import('src/pages/settings/UsersRolesHubPage.vue'),
      },
      {
        path: 'settings/users',
        meta: { title: 'کاربران سامانه' },
        component: () => import('src/pages/settings/UsersManagementPage.vue'),
      },
      {
        path: 'settings/roles',
        meta: { title: 'ماتریس نقش‌ها و سطوح دسترسی' },
        component: () => import('src/pages/settings/RolesMatrixPage.vue'),
      },
      {
        path: 'settings/constants',
        meta: { title: 'مدیریت ثوابت و تعاریف پایه' },
        component: () => import('src/pages/settings/ConstantsPage.vue'),
      },
      {
        path: 'settings/zones',
        meta: { title: 'مدیریت حریم منطقه' },
        component: () => import('src/pages/settings/ZonesManagementPage.vue'),
      },
      // --- Profile ---
      {
        path: 'profile',
        meta: { title: 'پروفایل و تنظیمات کاربری' },
        component: () => import('src/pages/ProfileSettingsPage.vue'),
      },
    ],
  },
  {
    path: '/:catchAll(.*)*',
    redirect: '/',
  },
];

export default routes;
