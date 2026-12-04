import { defineRouter } from '#q-app';
import {
  createMemoryHistory,
  createRouter,
  createWebHashHistory,
  createWebHistory,
} from 'vue-router';
import { Notify } from 'quasar';
import { getPermissionCodeForRoute } from 'src/utils/systemMenus';
import { isRouteAllowedForRole, type Role } from 'src/types/auth';

import routes from './routes';

/*
 * If not building with SSR mode, you can
 * directly export the Router instantiation;
 *
 * The function below can be async too; either use
 * async/await or return a Promise which resolves
 * with the Router instance.
 */

export default defineRouter((/* { store, ssrContext } */) => {
  const createHistory = import.meta.env.QUASAR_SERVER
    ? createMemoryHistory
    : (import.meta.env.QUASAR_VUE_ROUTER_MODE === 'history' ? createWebHistory : createWebHashHistory);

  const Router = createRouter({
    scrollBehavior: (to, from, savedPosition) => {
      if (savedPosition) return savedPosition;
      // Query-only changes on the same page (e.g. report tabs/filters synced to URL) must not scroll to top.
      if (to.path === from.path) return false;
      return { left: 0, top: 0 };
    },
    routes,

    // Leave this as is and make changes in quasar.conf.js instead!
    // quasar.conf.js -> build -> vueRouterMode
    // quasar.conf.js -> build -> publicPath
    history: createHistory(import.meta.env.QUASAR_VUE_ROUTER_BASE)
  });

  Router.beforeEach((to) => {
    if (to.path === '/') {
      return true;
    }

    const rawSession = localStorage.getItem('asnaf-session');
    if (!rawSession) {
      return '/';
    }

    try {
      const lastActiveRaw = localStorage.getItem('asnaf-last-activity');
      const lastActive = lastActiveRaw ? Number(lastActiveRaw) : 0;
      const timeoutMinutes = Number(import.meta.env.VITE_SESSION_TIMEOUT_MINUTES) || 30;
      const timeoutMs = timeoutMinutes * 60 * 1000;

      if (lastActive > 0 && Date.now() - lastActive >= timeoutMs) {
        localStorage.removeItem('asnaf-session');
        localStorage.removeItem('asnaf-last-activity');
        return '/';
      }

      const session = JSON.parse(rawSession) as { token?: string };
      if (!session.token) {
        return '/';
      }

      const parts = session.token.split('.');
      if (parts.length === 3 && parts[1]) {
        const base64Url = parts[1];
        const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/');
        const jsonPayload = decodeURIComponent(
          atob(base64)
            .split('')
            .map((c) => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2))
            .join('')
        );
        const payload = JSON.parse(jsonPayload) as { exp?: number };
        if (typeof payload.exp === 'number' && Date.now() >= payload.exp * 1000) {
          localStorage.removeItem('asnaf-session');
          localStorage.removeItem('asnaf-last-activity');
          return '/';
        }
      }

      // Hard role restriction for honorary inspectors (inspector)
      const normalizedPath = to.path.replace(/\/$/, '') || '/';
      const userRole = (session as { role?: Role }).role;
      if (userRole && to.path !== '/' && !isRouteAllowedForRole(userRole, normalizedPath)) {
        Notify.create({
          type: 'warning',
          message: 'شما دسترسی مجاز جهت ورود به این بخش از سامانه را ندارید.',
          position: 'top',
        });
        return '/dashboard';
      }
      const honoraryInspectorBlockedPrefixes = [
        '/missions/inspections/warnings',
        '/missions/inspections/seal',
        '/missions/inspections/unseal',
        '/missions/inspections/dismissed',
        '/missions/assignments',
        '/unions',
        '/settings',
      ];
      if (
        userRole === 'inspector' &&
        honoraryInspectorBlockedPrefixes.some(
          (prefix) => normalizedPath === prefix || normalizedPath.startsWith(`${prefix}/`),
        )
      ) {
        Notify.create({
          type: 'warning',
          message: 'شما دسترسی مجاز جهت ورود به این بخش از سامانه را ندارید.',
          position: 'top',
        });
        return '/dashboard';
      }

      // Dynamic permission guard
      const missionChildPermissions = [
        'menu_missions_gis',
        'menu_missions_assignments',
        'menu_missions_inspections',
        'menu_inspections_new',
        'menu_inspections_warnings',
        'menu_inspections_seal',
        'menu_inspections_unseal',
      ];
      if (to.path !== '/' && to.path !== '/dashboard') {
        const requiredCode = getPermissionCodeForRoute(to.path);
        if (requiredCode) {
          if (userRole && userRole !== 'admin' && userRole !== 'bossRoom') {
            const rawPerms = localStorage.getItem('asnaf-active-perms');
            if (rawPerms) {
              try {
                const perms = JSON.parse(rawPerms) as string[];
                const hasDirectOrChild =
                  perms.includes('*') ||
                  perms.includes(requiredCode) ||
                  (requiredCode === 'menu_missions' &&
                    missionChildPermissions.some((code) => perms.includes(code)));
                if (Array.isArray(perms) && perms.length > 0 && !hasDirectOrChild) {
                  Notify.create({
                    type: 'warning',
                    message: 'شما دسترسی مجاز جهت ورود به این بخش از سامانه را ندارید.',
                    position: 'top',
                  });
                  return '/dashboard';
                }
              } catch {
                // ignore
              }
            }
          }
        }
      }
    } catch {
      return '/';
    }

    return true;
  });

  Router.onError((error, to) => {
    if (error?.message?.includes('Failed to fetch dynamically imported module')) {
      if (typeof window !== 'undefined' && to?.fullPath) {
        window.location.href = to.fullPath;
      }
    }
  });

  return Router;
});
