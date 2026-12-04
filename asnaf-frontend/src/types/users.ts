export type UnifiedRoleKey = 'admin' | 'bossRoom' | 'room' | 'roomInspector' | 'union' | 'inspector';

export interface UnifiedUserDTO {
  id: string;
  fusionUserId: string;
  fullName: string;
  firstName: string;
  lastName: string;
  username: string;
  nationalId: string;
  mobile: string;
  email: string;
  role: string;
  roleTitle: string;
  type: 'chamber' | 'union' | 'inspector';
  org: string;
  unionId?: string | null;
  unionIds?: string[];
  isAllUnions?: boolean;
  isActive: boolean;
  permissionsSummary: string;
  avatarUrl?: string | null;
  createdAt: string;
}

export interface CreateUnifiedUserPayload {
  fullName: string;
  firstName?: string;
  lastName?: string;
  username: string;
  nationalId: string;
  mobile: string;
  password?: string;
  role: UnifiedRoleKey;
  roleTitle?: string;
  unionId?: string | null;
  unionIds?: string[];
  isAllUnions?: boolean;
}

export interface UpdateUnifiedUserPayload {
  fullName?: string | undefined;
  firstName?: string | undefined;
  lastName?: string | undefined;
  nationalId?: string | undefined;
  mobile?: string | undefined;
  password?: string | undefined;
  role?: UnifiedRoleKey | undefined;
  roleTitle?: string | undefined;
  unionId?: string | null | undefined;
  unionIds?: string[] | undefined;
  isAllUnions?: boolean | undefined;
}

