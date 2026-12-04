export interface SystemMenuItem {
  code: string;
  title: string;
  icon: string;
  route?: string;
  parentCode?: string;
  priority: number;
  children?: SystemMenuItem[];
}

export const SYSTEM_MENUS: SystemMenuItem[] = [
  {
    code: 'menu_dashboard',
    title: 'داشبورد مرکزی',
    icon: 'LayoutDashboard',
    route: '/dashboard',
    priority: 1,
  },
  {
    code: 'menu_missions',
    title: 'ماموریت‌های نظارت و بازرسی',
    icon: 'Briefcase',
    route: '/missions',
    priority: 2,
    children: [
      {
        code: 'menu_missions_gis',
        title: 'مانیتورینگ ماموران و ماموریت‌ها',
        icon: 'MapPin',
        route: '/missions',
        parentCode: 'menu_missions',
        priority: 1,
      },
      {
        code: 'menu_missions_assignments',
        title: 'تخصیص ماموریت بازرسی',
        icon: 'UserCheck',
        parentCode: 'menu_missions',
        priority: 2,
        children: [
          {
            code: 'menu_assignments_regional',
            title: 'سرکشی میدانی و منطقه‌ای',
            icon: 'Navigation',
            route: '/missions/assignments/regional',
            parentCode: 'menu_missions_assignments',
            priority: 1,
          },
          {
            code: 'menu_assignments_followup',
            title: 'پیگیری اخطارها و پلمپ',
            icon: 'ShieldAlert',
            route: '/missions/assignments/followup',
            parentCode: 'menu_missions_assignments',
            priority: 2,
          },
        ],
      },
      {
        code: 'menu_missions_inspections',
        title: 'پایش و بازرسی واحدهای صنفی',
        icon: 'ClipboardCheck',
        route: '/missions/inspections',
        parentCode: 'menu_missions',
        priority: 3,
        children: [
          {
            code: 'menu_inspections_new',
            title: 'ثبت سرکشی میدانی جدید',
            icon: 'PlusCircle',
            route: '/missions/inspections/new',
            parentCode: 'menu_missions_inspections',
            priority: 1,
          },
          {
            code: 'menu_inspections_warnings',
            title: 'صدور و پیگیری اخطار ۷۲ ساعته',
            icon: 'ClockAlert',
            route: '/missions/inspections/warnings',
            parentCode: 'menu_missions_inspections',
            priority: 2,
          },
          {
            code: 'menu_inspections_seal',
            title: 'اجرای حکم پلمپ اماکن',
            icon: 'Lock',
            route: '/missions/inspections/seal',
            parentCode: 'menu_missions_inspections',
            priority: 3,
          },
          {
            code: 'menu_inspections_unseal',
            title: 'فک پلمپ و رفع توقیف',
            icon: 'Unlock',
            route: '/missions/inspections/unseal',
            parentCode: 'menu_missions_inspections',
            priority: 4,
          },
        ],
      },
    ],
  },
  {
    code: 'menu_unions',
    title: 'مدیریت اتحادیه‌های صنفی',
    icon: 'Building2',
    route: '/unions',
    priority: 3,
  },
  {
    code: 'menu_settings',
    title: 'تنظیمات و پیکربندی سیستم',
    icon: 'Settings',
    route: '/settings',
    priority: 10,
    children: [
      {
        code: 'menu_settings_chamber_users',
        title: 'مدیریت کاربران ستادی و اتاق اصناف',
        icon: 'Users',
        parentCode: 'menu_settings',
        priority: 1,
      },
      {
        code: 'menu_settings_union_users',
        title: 'مدیریت کاربران اتحادیه‌های صنفی',
        icon: 'UserPlus',
        parentCode: 'menu_settings',
        priority: 2,
      },
      {
        code: 'menu_settings_matrix',
        title: 'ماتریس نقش‌ها و سطوح دسترسی',
        icon: 'ShieldCheck',
        parentCode: 'menu_settings',
        priority: 3,
      },
      {
        code: 'menu_settings_constants',
        title: 'مدیریت ثوابت و تعاریف پایه',
        icon: 'Database',
        parentCode: 'menu_settings',
        priority: 4,
      },
    ],
  },
  {
    code: 'menu_profile',
    title: 'پروفایل و تنظیمات کاربری',
    icon: 'UserCheck',
    route: '/profile',
    priority: 11,
  },
];

/**
 * Maps route paths to system permission codes
 */
export function getPermissionCodeForRoute(path: string): string | null {
  const normalized = path.replace(/\/$/, '') || '/';
  
  if (normalized === '/dashboard') return 'menu_dashboard';
  if (normalized === '/missions/gis') return 'menu_missions_gis';
  if (normalized === '/missions/assignments/regional') return 'menu_assignments_regional';
  if (normalized === '/missions/assignments/followup') return 'menu_assignments_followup';
  if (normalized === '/missions/assignments') return 'menu_missions_assignments';
  if (normalized === '/missions/inspections/new') return 'menu_inspections_new';
  if (normalized === '/missions/inspections/warnings') return 'menu_inspections_warnings';
  if (normalized === '/missions/inspections/seal') return 'menu_inspections_seal';
  if (normalized === '/missions/inspections/unseal') return 'menu_inspections_unseal';
  if (normalized === '/missions/inspections/dismissed') return 'menu_missions_inspections';
  if (normalized === '/missions/inspections/dismissed/cases') return 'menu_missions_inspections';
  if (normalized === '/missions/inspections') return 'menu_missions_inspections';
  if (normalized === '/missions') return 'menu_missions';
  if (normalized === '/unions') return 'menu_unions';
  if (normalized === '/settings/users-roles') return 'menu_settings_chamber_users';
  if (normalized === '/settings/users') return 'menu_settings_chamber_users';
  if (normalized === '/settings/roles') return 'menu_settings_matrix';
  if (normalized === '/settings/constants') return 'menu_settings_constants';
  if (normalized === '/settings') return 'menu_settings';
  if (normalized === '/profile') return 'menu_profile';

  return null;
}

