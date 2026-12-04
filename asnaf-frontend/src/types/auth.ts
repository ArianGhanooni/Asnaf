export type Role = 'admin' | 'room' | 'bossRoom' | 'union' | 'inspector' | 'roomInspector' | 'general';

export type Section =
  | 'dashboard'
  | 'unions'
  | 'missions'
  | 'reports'
  | 'settings'
  | 'profile';

export interface SessionUser {
  readonly role: Role;
  readonly name: string;
  readonly firstName?: string | undefined;
  readonly lastName?: string | undefined;
  readonly username: string;
  readonly nationalCode?: string | undefined;
  readonly mobile?: string | undefined;
  readonly email?: string | undefined;
  readonly roleTitle?: string | undefined;
  readonly org?: string | undefined;
  readonly unionId?: string | null | undefined;
  readonly isActive?: boolean | undefined;
  readonly token: string;
  readonly userId?: string | undefined;
  readonly baseProfileId?: string | undefined;
  readonly roles?: string[] | undefined;
}

export interface UserProfileDTO {
  readonly id: string;
  readonly fusionUserId: string;
  readonly firstName: string;
  readonly lastName: string;
  readonly fullName: string;
  readonly username: string;
  readonly nationalCode: string;
  readonly phoneNumber: string;
  readonly email: string;
  readonly roleKey: string;
  readonly roleTitle: string;
  readonly organizationName: string;
  readonly unionId?: string | null | undefined;
  readonly avatarUrl?: string | null | undefined;
  readonly isActive: boolean;
}

export interface UpdateMyProfilePayload {
  readonly firstName?: string | undefined;
  readonly lastName?: string | undefined;
  readonly fullName: string;
  readonly nationalCode: string;
  readonly phoneNumber: string;
}

export const roleLabels: Record<Role, string> = {
  admin: 'مدیر سامانه',
  bossRoom: 'مدیر اتاق اصناف',
  room: 'کاربر اتاق اصناف',
  roomInspector: 'بازرس اتاق اصناف',
  union: 'کاربر اتحادیه',
  inspector: 'بازرسان افتخاری',
  general: 'اتاق اصناف',
};

export const access: Record<Role, Section[]> = {
  admin: ['dashboard', 'unions', 'missions', 'reports', 'settings', 'profile'],
  bossRoom: ['dashboard', 'unions', 'missions', 'reports', 'settings', 'profile'],
  room: ['dashboard', 'missions', 'reports', 'profile'],
  general: ['dashboard', 'missions', 'reports', 'profile'],
  union: ['dashboard', 'missions', 'reports', 'profile'],
  inspector: ['dashboard', 'missions', 'profile'],
  roomInspector: ['dashboard', 'missions', 'profile'],
};

export function can(role: Role, s: Section): boolean {
  return access[role]?.includes(s) ?? false;
}

/**
 * Strict route-level access check matching the system RBAC matrix.
 */
export function isRouteAllowedForRole(role: Role, rawPath: string): boolean {
  const path = rawPath.split('?')[0]?.replace(/\/+$/, '') || '/';

  if (role === 'admin' || role === 'bossRoom') {
    return true;
  }

  if (path === '/dashboard' || path === '/profile' || path === '/missions/navigation') {
    return true;
  }

  if (role === 'room' || role === 'general') {
    return (
      path === '/reports' ||
      path === '/missions' ||
      path === '/missions/inspections' ||
      path === '/missions/inspections/dismissed' ||
      path === '/missions/inspections/dismissed/cases' ||
      path === '/missions/inspections/unseal' ||
      path === '/missions/inspections/license'
    );
  }

  if (role === 'union') {
    return (
      path === '/reports' ||
      path === '/missions' ||
      path === '/missions/inspections' ||
      path === '/missions/inspections/dismissed' ||
      path === '/missions/inspections/dismissed/cases' ||
      path === '/missions/inspections/license'
    );
  }

  if (role === 'roomInspector') {
    return (
      path === '/missions' ||
      path === '/missions/inspections' ||
      path === '/missions/inspections/new' ||
      path === '/missions/inspections/field-register' ||
      path === '/missions/inspections/warnings' ||
      path === '/missions/inspections/seal'
    );
  }

  if (role === 'inspector') {
    return (
      path === '/missions' ||
      path === '/missions/inspections' ||
      path === '/missions/inspections/new' ||
      path === '/missions/inspections/field-register'
    );
  }

  return false;
}
