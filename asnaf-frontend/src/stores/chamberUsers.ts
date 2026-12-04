import { defineStore } from 'pinia';
import { ref } from 'vue';
import { api } from 'src/boot/axios';
import type { UnifiedUserDTO, CreateUnifiedUserPayload, UpdateUnifiedUserPayload } from 'src/types/users';

export type ChamberRoleTitle =
  | 'رئیس اتاق اصناف'
  | 'مدیر بازرسی و نظارت'
  | 'کارشناس اجرائیات و پلمپ'
  | 'کارشناس ممیزی و سامانه'
  | 'کارشناس پذیرش و امور اصناف';

export interface ChamberUserPermissions {
  canIssueAmakenSealOrder: boolean;   // صدور مکاتبه رسمی دستور پلمپ انتظامی به اماکن
  canReferSecondWarning: boolean;     // ارجاع اخطار ثانویه ۱۰ روزه اماکن
  canDispatchJointMissions: boolean;  // تخصیص و اعزام گشت مشترک با تعزیرات و بهداشت
  canViewAuditLogs: boolean;          // دسترسی به لاگ‌های ممیزی پرونده‌ها و گزارشات کلان
  canManageUnions: boolean;           // مدیریت، پایش عملکرد و تعریف اتحادیه‌ها
}

export interface ChamberUserAccount {
  readonly id: number;
  fullName: string;
  username: string;
  nationalId: string;
  mobile: string;
  roleTitle: ChamberRoleTitle;
  isActive: boolean;
  password?: string;
  permissions: ChamberUserPermissions;
  createdAt: string;
}

export interface InspectorAccount {
  readonly id: number;
  fullName: string;
  username: string;
  code: string;
  mobile: string;
  region: string;
  rank: string;
  isActive: boolean;
}

export type PermissionLevel = 'full' | 'limited' | 'none';

export interface SystemSectionDef {
  key: string;
  title: string;
}

export interface RoleMatrixItem {
  id: string;
  title: string;
  isSystem: boolean;
  permissions: Record<string, {
    level: PermissionLevel;
    text: string;
  }>;
}

export const systemSections: SystemSectionDef[] = [
  { key: 'dashboard', title: 'داشبورد و شاخص‌های نظارتی' },
  { key: 'unionsManagement', title: 'مدیریت و دایرکتوری اتحادیه‌های صنفی' },
  { key: 'unionUsers', title: 'تعریف و مدیریت کاربران اتحادیه' },
  { key: 'chamberUsers', title: 'تعریف و مدیریت کاربران اتاق اصناف' },
  { key: 'sealOrders', title: 'صدور دستور پلمپ و اخطار اماکن' },
  { key: 'unsealDismissal', title: 'تایید فک پلمپ و منع پیگیری' },
  { key: 'auditLogs', title: 'ممیزی، لاگ امنیتی و گزارشات کلان' },
];

export const initialSystemRoles: RoleMatrixItem[] = [
  {
    id: 'general',
    title: 'اتاق اصناف اهواز',
    isSystem: true,
    permissions: {
      dashboard: { level: 'full', text: 'دسترسی کامل استانی' },
      unionsManagement: { level: 'full', text: 'ثبت، ویرایش و پایش' },
      unionUsers: { level: 'full', text: 'نظارت و مدیریت' },
      chamberUsers: { level: 'full', text: 'دسترسی مستقیم' },
      sealOrders: { level: 'full', text: 'صلاحیت انحصاری صدور' },
      unsealDismissal: { level: 'full', text: 'تایید نهایی و ابلاغ' },
      auditLogs: { level: 'full', text: 'دسترسی کامل' },
    },
  },
  {
    id: 'union',
    title: 'اتحادیه‌های صنفی',
    isSystem: true,
    permissions: {
      dashboard: { level: 'limited', text: 'محدود به صنف' },
      unionsManagement: { level: 'none', text: 'عدم دسترسی' },
      unionUsers: { level: 'full', text: 'تعریف کاربران خود صنف' },
      chamberUsers: { level: 'none', text: 'عدم دسترسی' },
      sealOrders: { level: 'limited', text: 'پیشنهاد و تقاضا' },
      unsealDismissal: { level: 'limited', text: 'صدور پیش‌نویس اولیه' },
      auditLogs: { level: 'none', text: 'عدم دسترسی' },
    },
  },
  {
    id: 'inspector',
    title: 'بازرسان میدانی',
    isSystem: true,
    permissions: {
      dashboard: { level: 'limited', text: 'محدود به منطقه بازرسی' },
      unionsManagement: { level: 'none', text: 'عدم دسترسی' },
      unionUsers: { level: 'none', text: 'عدم دسترسی' },
      chamberUsers: { level: 'none', text: 'عدم دسترسی' },
      sealOrders: { level: 'limited', text: 'ثبت گزارش میدانی' },
      unsealDismissal: { level: 'none', text: 'عدم دسترسی' },
      auditLogs: { level: 'none', text: 'عدم دسترسی' },
    },
  },
  {
    id: 'admin',
    title: 'مدیر ارشد (Admin)',
    isSystem: true,
    permissions: {
      dashboard: { level: 'full', text: 'دسترسی کامل حاکمیتی' },
      unionsManagement: { level: 'full', text: 'دسترسی کامل' },
      unionUsers: { level: 'full', text: 'دسترسی کامل' },
      chamberUsers: { level: 'full', text: 'دسترسی کامل' },
      sealOrders: { level: 'full', text: 'دسترسی کامل' },
      unsealDismissal: { level: 'full', text: 'دسترسی کامل' },
      auditLogs: { level: 'full', text: 'دسترسی کامل' },
    },
  },
];

const initialChamberUsers: ChamberUserAccount[] = [];

const initialInspectors: InspectorAccount[] = [];

export const useChamberUsersStore = defineStore('chamberUsers', () => {
  const chamberUsers = ref<ChamberUserAccount[]>([...initialChamberUsers]);
  const inspectors = ref<InspectorAccount[]>([...initialInspectors]);
  const systemRoles = ref<RoleMatrixItem[]>([...initialSystemRoles]);
  const unifiedUsers = ref<UnifiedUserDTO[]>([]);
  const loadingUsers = ref<boolean>(false);
  const fetchError = ref<string | null>(null);

  async function fetchUnifiedUsers(): Promise<void> {
    loadingUsers.value = true;
    fetchError.value = null;
    try {
      const resp = await api.get<UnifiedUserDTO[]>('/Users');
      unifiedUsers.value = resp.data || [];
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'خطا در واکشی اطلاعات کاربران';
      fetchError.value = msg;
      console.warn('Failed to fetch unified users:', msg);
    } finally {
      loadingUsers.value = false;
    }
  }

  async function fetchSystemRoles(): Promise<void> {
    try {
      const resp = await api.get<Array<{ id: string; name: string; description?: string }>>('/Auth/Roles');
      if (resp.data && resp.data.length > 0) {
        const dynamicRoles: RoleMatrixItem[] = resp.data.map((r) => {
          const existing = systemRoles.value.find((sr) => sr.id === r.name);
          return {
            id: r.name,
            title: r.description || r.name,
            isSystem: true,
            permissions: existing?.permissions || {
              dashboard: { level: 'limited', text: 'دسترسی عملیاتی' },
              unionsManagement: { level: 'none', text: 'عدم دسترسی' },
              unionUsers: { level: 'none', text: 'عدم دسترسی' },
              chamberUsers: { level: 'none', text: 'عدم دسترسی' },
              sealOrders: { level: 'none', text: 'عدم دسترسی' },
              unsealDismissal: { level: 'none', text: 'عدم دسترسی' },
              auditLogs: { level: 'none', text: 'عدم دسترسی' },
            },
          };
        });
        systemRoles.value = dynamicRoles;
      }
    } catch (err: unknown) {
      console.warn('Could not fetch dynamic roles from /Auth/Roles, keeping cached defaults', err);
    }
  }

  async function createUnifiedUser(payload: CreateUnifiedUserPayload): Promise<UnifiedUserDTO> {
    const resp = await api.post<UnifiedUserDTO>('/Users', payload);
    const newUser = resp.data;
    unifiedUsers.value = [newUser, ...unifiedUsers.value.filter((u) => u.id !== newUser.id)];
    return newUser;
  }

  async function toggleUnifiedUserStatus(id: string): Promise<{ id: string; isActive: boolean }> {
    const user = unifiedUsers.value.find((u) => u.id === id);
    const oldStatus = user?.isActive;
    if (user) {
      user.isActive = !user.isActive;
    }
    try {
      const resp = await api.post<{ id: string; isActive: boolean }>(`/Users/ToggleStatus/${id}`);
      if (user && resp.data?.isActive !== undefined) {
        user.isActive = resp.data.isActive;
      }
      return resp.data;
    } catch (err) {
      if (user && oldStatus !== undefined) user.isActive = oldStatus;
      throw err;
    }
  }

  async function updateUnifiedUser(id: string, payload: UpdateUnifiedUserPayload): Promise<UnifiedUserDTO> {
    const resp = await api.put<UnifiedUserDTO>(`/Users/${id}`, payload);
    const updated = resp.data;
    const idx = unifiedUsers.value.findIndex((u) => u.id === id);
    if (idx !== -1) {
      unifiedUsers.value[idx] = updated;
    }
    return updated;
  }

  async function deleteUnifiedUser(id: string): Promise<void> {
    try {
      await api.delete(`/Users/${id}`);
      unifiedUsers.value = unifiedUsers.value.filter((u) => u.id !== id);
    } catch (err) {
      console.error('Failed to delete user:', err);
      throw err;
    }
  }

  function addRole(payload: { title: string; permissions: Record<string, { level: PermissionLevel; text: string }> }): RoleMatrixItem {
    const newId = `role_${Date.now()}`;
    const newRole: RoleMatrixItem = {
      id: newId,
      title: payload.title,
      isSystem: false,
      permissions: payload.permissions,
    };
    systemRoles.value.push(newRole);
    return newRole;
  }

  function updateRole(id: string, patch: Partial<RoleMatrixItem>): void {
    const idx = systemRoles.value.findIndex((r) => r.id === id);
    const existingRole = systemRoles.value[idx];
    if (existingRole) {
      systemRoles.value[idx] = {
        ...existingRole,
        ...patch,
      } as RoleMatrixItem;
    }
  }

  function deleteRole(id: string): void {
    systemRoles.value = systemRoles.value.filter((r) => r.id !== id);
  }

  function addChamberUser(payload: Omit<ChamberUserAccount, 'id' | 'createdAt'>): ChamberUserAccount {
    const newId = chamberUsers.value.length > 0 ? Math.max(...chamberUsers.value.map((u) => u.id)) + 1 : 1;
    const today = new Intl.DateTimeFormat('fa-IR-u-nu-latn', {
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
    }).format(new Date());

    const newUser: ChamberUserAccount = {
      id: newId,
      ...payload,
      createdAt: today,
    };
    chamberUsers.value.unshift(newUser);
    return newUser;
  }

  function updateChamberUser(id: number, patch: Partial<ChamberUserAccount>): void {
    const idx = chamberUsers.value.findIndex((u) => u.id === id);
    if (idx !== -1) {
      chamberUsers.value[idx] = {
        ...chamberUsers.value[idx],
        ...patch,
      } as ChamberUserAccount;
    }
  }

  function toggleChamberUserStatus(id: number): void {
    const user = chamberUsers.value.find((u) => u.id === id);
    if (user) {
      user.isActive = !user.isActive;
    }
  }

  function toggleInspectorStatus(id: number): void {
    const ins = inspectors.value.find((i) => i.id === id);
    if (ins) {
      ins.isActive = !ins.isActive;
    }
  }

  function deleteChamberUser(id: number): void {
    const idx = chamberUsers.value.findIndex((u) => u.id === id);
    if (idx !== -1) {
      chamberUsers.value.splice(idx, 1);
    }
  }

  return {
    chamberUsers,
    inspectors,
    systemRoles,
    fetchSystemRoles,
    unifiedUsers,
    loadingUsers,
    fetchUnifiedUsers,
    createUnifiedUser,
    updateUnifiedUser,
    toggleUnifiedUserStatus,
    deleteUnifiedUser,
    addRole,
    updateRole,
    deleteRole,
    addChamberUser,
    updateChamberUser,
    toggleChamberUserStatus,
    toggleInspectorStatus,
    deleteChamberUser,
  };
});

