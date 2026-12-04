import type { Router } from 'vue-router';
import { useSessionStore } from 'src/stores/session';

export default ({ router }: { router: Router }): void => {
  if (typeof window === 'undefined') return;

  const sessionStore = useSessionStore();

  const handleUserActivity = (): void => {
    if (sessionStore.isAuthenticated) {
      sessionStore.recordActivity();
    }
  };

  const activityEvents = ['mousedown', 'keydown', 'scroll', 'touchstart', 'click'];
  activityEvents.forEach((evt) => {
    window.addEventListener(evt, handleUserActivity, { passive: true });
  });

  // Cross-tab synchronization via storage events
  window.addEventListener('storage', (event) => {
    if (event.key === 'asnaf-session' && !event.newValue) {
      sessionStore.session = null;
      if (router.currentRoute.value.path !== '/') {
        void router.push('/');
      }
    }
  });

  // Periodic session and inactivity checker (every 10 seconds)
  setInterval(() => {
    if (!sessionStore.session || !sessionStore.session.token) return;

    if (sessionStore.isSessionExpired()) {
      sessionStore.logout();
      if (router.currentRoute.value.path !== '/') {
        void router.push('/');
      }
      return;
    }

    // Silent renewal for continuous activity:
    // If token has less than 5 minutes remaining and user is actively interacting (not idle)
    const tokenTimeLeft = sessionStore.getTimeUntilTokenExpiry();
    const inactivityTimeLeft = sessionStore.getTimeUntilInactivity();
    if (
      tokenTimeLeft > 0 &&
      tokenTimeLeft <= 5 * 60 * 1000 &&
      inactivityTimeLeft > 5 * 60 * 1000
    ) {
      void sessionStore.renewTokenSilently();
    }
  }, 10000);
};

