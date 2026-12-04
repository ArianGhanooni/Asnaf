import { defineStore } from 'pinia';
import { ref, computed } from 'vue';
import type {
  Role,
  Section,
  SessionUser,
  UpdateMyProfilePayload,
  UserProfileDTO,
} from 'src/types/auth';
import { can, roleLabels } from 'src/types/auth';
import { Dark } from 'quasar';
import { api } from 'src/boot/axios';
import { profileApi } from 'src/api/profileApi';
import { getPermissionCodeForRoute } from 'src/utils/systemMenus';
import { extractApiErrorMessage } from 'src/utils/sharedValidators';

export interface LoginPayload {
  username: string;
  pass: string;
  selectedRole: Role;
  captchaToken: string;
  captchaInput: string;
  applicationId?: string;
}

const SESSION_STORAGE_KEY = 'asnaf-session';
const LAST_ACTIVITY_KEY = 'asnaf-last-activity';

const rawTimeout = import.meta.env.VITE_SESSION_TIMEOUT_MINUTES || import.meta.env.QCLI_SESSION_TIMEOUT_MINUTES;
export const TIMEOUT_MINUTES = Number(rawTimeout);
export const INACTIVITY_TIMEOUT_MS = TIMEOUT_MINUTES * 60 * 1000;

export function parseJwtExp(token: string): number | null {
  try {
    const parts = token.split('.');
    if (parts.length !== 3 || !parts[1]) return null;
    const base64Url = parts[1];
    const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/');
    const jsonPayload = decodeURIComponent(
      atob(base64)
        .split('')
        .map((c) => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2))
        .join('')
    );
    const parsed = JSON.parse(jsonPayload) as { exp?: number };
    return typeof parsed.exp === 'number' ? parsed.exp * 1000 : null;
  } catch {
    return null;
  }
}

export const useSessionStore = defineStore('session', () => {
  const session = ref<SessionUser | null>(null);
  const ready = ref(false);
  const theme = ref<'light' | 'dark'>('light');
  const activePermissions = ref<Set<string>>(new Set());
  const profileLoading = ref(false);
  const profileError = ref<string | null>(null);
  const ACTIVE_PERMS_KEY = 'asnaf-active-perms';
  let lastLocalRecord = 0;
  let isRenewing = false;
  let profileFetchPromise: Promise<UserProfileDTO | null> | null = null;

  function applyProfileToSession(profile: UserProfileDTO): void {
    if (!session.value) return;

    const fullName = profile.fullName || `${profile.firstName} ${profile.lastName}`.trim();
    const effectiveRole = (profile.roleKey as Role) || session.value.role;
    const resolvedRoleTitle =
      (profile.roleTitle && !profile.roleTitle.includes(fullName) ? profile.roleTitle : null) ||
      (profile.roleKey && roleLabels[profile.roleKey as Role]) ||
      (effectiveRole && roleLabels[effectiveRole]) ||
      session.value.roleTitle ||
      '';

    session.value = {
      ...session.value,
      role: effectiveRole,
      baseProfileId: profile.id,
      name: fullName || profile.username || session.value.name,
      firstName: profile.firstName,
      lastName: profile.lastName,
      username: profile.username || session.value.username,
      nationalCode: profile.nationalCode,
      mobile: profile.phoneNumber,
      email: profile.email,
      roleTitle: resolvedRoleTitle,
      org: profile.organizationName,
      unionId: profile.unionId,
      isActive: profile.isActive,
    };

    try {
      localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session.value));
    } catch {
      // ignore
    }
  }

  async function fetchMyProfile(force = false): Promise<UserProfileDTO | null> {
    if (!session.value?.token) return null;
    if (profileFetchPromise && !force) {
      return profileFetchPromise;
    }

    profileLoading.value = true;
    profileError.value = null;

    const task = (async (): Promise<UserProfileDTO | null> => {
      try {
        const profile = await profileApi.getMe();
        applyProfileToSession(profile);
        return profile;
      } catch (err) {
        profileError.value = extractApiErrorMessage(err, 'خطا در دریافت اطلاعات پروفایل کاربری از پایگاه داده.');
        return null;
      } finally {
        profileLoading.value = false;
        profileFetchPromise = null;
      }
    })();

    profileFetchPromise = task;
    return task;
  }

  async function updateMyProfile(payload: UpdateMyProfilePayload): Promise<UserProfileDTO> {
    profileError.value = null;
    try {
      const updated = await profileApi.updateMe(payload);
      applyProfileToSession(updated);
      return updated;
    } catch (err) {
      const msg = extractApiErrorMessage(err, 'خطا در بروزرسانی مشخصات پروفایل در پایگاه داده.');
      profileError.value = msg;
      throw new Error(msg);
    }
  }

  function recordActivity(force = false): void {
    const now = Date.now();
    if (force || now - lastLocalRecord > 3000) {
      lastLocalRecord = now;
      try {
        localStorage.setItem(LAST_ACTIVITY_KEY, String(now));
      } catch {
        // ignore
      }
    }
  }

  function getLastActivity(): number {
    try {
      const raw = localStorage.getItem(LAST_ACTIVITY_KEY);
      if (!raw) return 0;
      const num = Number(raw);
      return Number.isFinite(num) ? num : 0;
    } catch {
      return 0;
    }
  }

  function isSessionExpired(): boolean {
    if (!session.value || !session.value.token) return true;
    const now = Date.now();

    const lastActive = getLastActivity();
    if (lastActive > 0 && now - lastActive >= INACTIVITY_TIMEOUT_MS) {
      return true;
    }

    const expMs = parseJwtExp(session.value.token);
    if (expMs !== null && now >= expMs) {
      return true;
    }

    return false;
  }

  function applyTheme(t: 'light' | 'dark'): void {
    const isDark = t === 'dark';
    document.documentElement.classList.toggle('dark', isDark);
    Dark.set(isDark);
  }

  function toggleTheme(): void {
    theme.value = theme.value === 'dark' ? 'light' : 'dark';
    applyTheme(theme.value);
    localStorage.setItem('asnaf-theme', theme.value);
  }

  function initSession(): void {
    try {
      const saved = localStorage.getItem(SESSION_STORAGE_KEY);
      if (saved) {
        session.value = JSON.parse(saved);
        if (session.value) {
          const r = session.value.role;
          if (r && roleLabels[r]) {
            session.value = {
              ...session.value,
              roleTitle: roleLabels[r],
            };
          }
        }
        if (isSessionExpired()) {
          logout();
          return;
        }
        recordActivity(true);

        const cachedPerms = localStorage.getItem(ACTIVE_PERMS_KEY);
        if (cachedPerms) {
          try {
            activePermissions.value = new Set(JSON.parse(cachedPerms));
          } catch {
            // ignore
          }
        }
        void loadActivePermissions();
        void fetchMyProfile();
      }
      const savedTheme = localStorage.getItem('asnaf-theme') as 'light' | 'dark' | null;
      if (savedTheme) {
        theme.value = savedTheme;
      }
    } catch {
      // ignore
    } finally {
      applyTheme(theme.value);
      ready.value = true;
    }
  }

  async function login(payload: LoginPayload): Promise<void> {
    const appId =
      payload.applicationId ||
      import.meta.env.VITE_ASNAF_APPLICATION_ID ||
      import.meta.env.QCLI_ASNAF_APPLICATION_ID ||
      '';

    const response = await api.post('/Auth', {
      applicationId: appId,
      userName: payload.username.trim(),
      password: payload.pass,
      selectedRole: payload.selectedRole,
      captchaToken: payload.captchaToken,
      captchaInput: payload.captchaInput.trim(),
    });

    const data = response.data;
    const rawRoles: string[] = (data.roles as string[]) || [];
    let roleKey: Role = (data.role || payload.selectedRole) as Role;
    if (rawRoles.some(r => r.toLowerCase() === 'bossroom')) {
      roleKey = 'bossRoom';
    } else if (
      rawRoles.some(r => r.toLowerCase() === 'roominspector' || r.toLowerCase() === 'inspectorroom') &&
      roleKey === 'inspector'
    ) {
      roleKey = 'roomInspector';
    }

    const user: SessionUser = {
      role: roleKey,
      name: data.fullName || data.userName,
      username: data.userName,
      token: data.token,
      userId: data.userId,
      roles: data.roles || [roleKey],
      roleTitle: roleLabels[roleKey] || '',
    };

    session.value = user;
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(user));
    recordActivity(true);
    await Promise.all([loadActivePermissions(), fetchMyProfile(true)]);
  }

  async function loadActivePermissions(): Promise<void> {
    if (!session.value?.token) {
      activePermissions.value.clear();
      return;
    }
    if (session.value.role === 'admin' || session.value.role === 'bossRoom') {
      activePermissions.value = new Set(['*']);
      localStorage.setItem(ACTIVE_PERMS_KEY, JSON.stringify(['*']));
      return;
    }
    try {
      const resp = await api.get<string[]>('/ConstantPermission/GetMyPermissions');
      const list = resp.data || [];
      activePermissions.value = new Set(list);
      localStorage.setItem(ACTIVE_PERMS_KEY, JSON.stringify(list));
    } catch (err) {
      console.warn('Failed to load active permissions from backend, falling back to cache:', err);
      try {
        const cached = localStorage.getItem(ACTIVE_PERMS_KEY);
        if (cached) {
          activePermissions.value = new Set(JSON.parse(cached));
        }
      } catch {
        // ignore
      }
    }
  }

  function hasPermission(codeOrPath: string): boolean {
    if (!session.value) return false;
    if (session.value.role === 'admin' || session.value.role === 'bossRoom') return true;
    if (activePermissions.value.has('*')) return true;

    // Direct match by code
    if (activePermissions.value.has(codeOrPath)) return true;

    // Route path mapping
    const mappedCode = getPermissionCodeForRoute(codeOrPath);
    if (mappedCode && activePermissions.value.has(mappedCode)) return true;

    // Fallback if active permissions not loaded yet
    if (activePermissions.value.size === 0) {
      const clean = codeOrPath.replace(/^menu_/, '').replace(/^\//, '');
      const parts = clean.split('/');
      const sectionKey = parts[0] as Section;
      return canAccess(sectionKey);
    }

    return false;
  }

  async function renewTokenSilently(): Promise<boolean> {
    if (isRenewing || !session.value?.token) return false;
    isRenewing = true;
    try {
      const resp = await api.post('/Auth/RenewToken');
      if (resp.data?.token) {
        session.value = {
          ...session.value,
          token: resp.data.token,
        };
        localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session.value));
        recordActivity(true);
        return true;
      }
      return false;
    } catch (err) {
      console.warn('Silent token renewal failed:', err);
      return false;
    } finally {
      isRenewing = false;
    }
  }

  function logout(): void {
    session.value = null;
    profileError.value = null;
    activePermissions.value.clear();
    try {
      localStorage.removeItem(SESSION_STORAGE_KEY);
      localStorage.removeItem(LAST_ACTIVITY_KEY);
      localStorage.removeItem(ACTIVE_PERMS_KEY);
    } catch {
      // ignore
    }
  }

  function canAccess(s: Section): boolean {
    if (!session.value) return false;
    return can(session.value.role, s);
  }

  function getTimeUntilInactivity(): number {
    const lastActive = getLastActivity();
    if (lastActive === 0) return 0;
    return Math.max(0, INACTIVITY_TIMEOUT_MS - (Date.now() - lastActive));
  }

  function getTimeUntilTokenExpiry(): number {
    if (!session.value?.token) return 0;
    const expMs = parseJwtExp(session.value.token);
    if (expMs === null) return 0;
    return Math.max(0, expMs - Date.now());
  }

  const isAuthenticated = computed(() => session.value !== null && !!session.value.token && !isSessionExpired());

  return {
    session,
    ready,
    theme,
    profileLoading,
    profileError,
    isAuthenticated,
    initSession,
    toggleTheme,
    login,
    logout,
    canAccess,
    hasPermission,
    loadActivePermissions,
    fetchMyProfile,
    updateMyProfile,
    activePermissions,
    recordActivity,
    isSessionExpired,
    renewTokenSilently,
    getTimeUntilInactivity,
    getTimeUntilTokenExpiry,
  };
});
