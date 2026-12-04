<script setup lang="ts">
import type { Component } from 'vue';
import { computed } from 'vue';
import { useSessionStore } from 'src/stores/session';
import { can, type Section } from 'src/types/auth';
import {
  Map,
  Building2,
  Settings,
  BarChart3,
} from 'lucide-vue-next';

interface DashboardHubCard {
  to: string;
  title: string;
  desc: string;
  icon: Component;
  iconClass: string;
  section: Section;
  permission: string;
  testId: string;
  adminOnly?: boolean;
}

const sessionStore = useSessionStore();

const allCards: DashboardHubCard[] = [
  {
    to: '/missions',
    title: 'ماموریت‌های بازرسی',
    desc: 'مدیریت و مشاهده ماموریت‌های بازرسان، پایش زنده روی نقشه زون‌های شهری و تخصیص‌ها',
    icon: Map,
    iconClass: 'icon-blue',
    section: 'missions',
    permission: 'menu_missions',
    testId: 'card-missions',
  },
  {
    to: '/unions',
    title: 'مدیریت اتحادیه‌های صنفی',
    desc: 'کارتابل مشخصات اتحادیه‌های صنفی، اعضای هیئت‌مدیره، متصدیان و پروانه‌های کسب',
    icon: Building2,
    iconClass: 'icon-teal',
    section: 'unions',
    permission: 'menu_unions',
    testId: 'card-unions',
  },
  {
    to: '/reports',
    title: 'گزارش‌گیری و تحلیل نظارتی',
    desc: 'انواع گزارش‌های آماری و عملکردی سرکشی‌های میدانی، تخلفات صنفی، اخطاریه‌ها و وضعیت پرونده‌ها',
    icon: BarChart3,
    iconClass: 'icon-amber',
    section: 'reports',
    permission: 'menu_reports',
    testId: 'card-reports',
  },
  {
    to: '/settings',
    title: 'تنظیمات و پیکربندی سیستم',
    desc: 'مدیریت کاربران ستادی و اتحادیه‌ها، ماتریس نقش‌ها و سطوح دسترسی و مدیریت ثوابت پایه',
    icon: Settings,
    iconClass: 'icon-purple',
    section: 'settings',
    permission: 'menu_settings',
    testId: 'card-settings',
  },
];

const missionChildPermissions = [
  'menu_missions_gis',
  'menu_missions_assignments',
  'menu_missions_inspections',
  'menu_inspections_new',
  'menu_inspections_warnings',
  'menu_inspections_seal',
  'menu_inspections_unseal',
];

function hasCardPermission(card: DashboardHubCard): boolean {
  if (sessionStore.hasPermission(card.permission)) return true;
  if (card.permission === 'menu_missions') {
    return missionChildPermissions.some((code) => sessionStore.hasPermission(code));
  }
  return false;
}

const allowedCards = computed(() => {
  if (!sessionStore.session) return [];
  const role = sessionStore.session.role;
  if (role === 'admin' || role === 'bossRoom') return allCards;
  if (role === 'room' || role === 'union' || role === 'general') {
    return allCards.filter((card) => card.section === 'missions' || card.section === 'reports');
  }
  if (role === 'inspector' || role === 'roomInspector') {
    return allCards.filter((card) => card.section === 'missions');
  }
  return allCards.filter(
    (card) => !card.adminOnly && can(role, card.section) && hasCardPermission(card),
  );
});
</script>

<template>
  <div v-if="sessionStore.session" class="dashboard-hub-view" data-testid="dashboard-page">
    <!-- Multi-Role Card-Centric Grid (Unified across Admin and all roles) -->
    <div
      class="cards-grid-container"
      :class="{ 'is-single-card': allowedCards.length === 1 }"
    >
      <router-link
        v-for="card in allowedCards"
        :key="card.to"
        :to="card.to"
        :class="['hub-hero-card shadow-card group', `hub-card-${card.iconClass.replace('icon-', '')}`]"
        :data-testid="card.testId"
      >
        <div :class="['card-icon-wrap', card.iconClass]">
          <component :is="card.icon" class="card-icon" />
        </div>
        <h2 class="card-title">{{ card.title }}</h2>
        <p class="card-desc">{{ card.desc }}</p>
      </router-link>
    </div>
  </div>
</template>

<style scoped lang="scss">
.dashboard-hub-view {
  display: flex;
  flex-direction: column;
  align-items: stretch;
  justify-content: center;
  width: 100%;
  max-width: 64rem;
  margin-block: 1.5rem 3rem;
  margin-inline: auto;
  padding-inline: 1rem;
  box-sizing: border-box;
}

.cards-grid-container {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: 1.5rem;
  width: 100%;

  @media (min-width: 640px) {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  &.is-single-card {
    grid-template-columns: minmax(0, 1fr);
    width: 100%;
    max-width: 32rem;
    margin-inline: auto;
  }
}

.hub-hero-card {
  width: 100%;
  min-width: 0;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  text-align: center;
  padding: 2.75rem 1.75rem;
  border-radius: 1.5rem;
  background: var(--card);
  border: 1px solid var(--border);
  text-decoration: none;
  color: inherit;
  transition: all 0.25s ease;
  min-height: 16rem;
  box-sizing: border-box;

  @media (max-width: 640px) {
    padding: 2.25rem 1.25rem;
  }

  &:hover {
    transform: translateY(-4px);
    box-shadow: 0 16px 32px -8px rgba(0, 0, 0, 0.12);
  }

  &.hub-card-blue:hover {
    border-color: #2563eb;
    box-shadow: 0 16px 32px -8px rgba(37, 99, 235, 0.2);
  }

  &.hub-card-teal:hover {
    border-color: #0d9488;
    box-shadow: 0 16px 32px -8px rgba(13, 148, 136, 0.2);
  }

  &.hub-card-amber:hover {
    border-color: #d97706;
    box-shadow: 0 16px 32px -8px rgba(217, 119, 6, 0.2);
  }

  &.hub-card-purple:hover {
    border-color: #7c3aed;
    box-shadow: 0 16px 32px -8px rgba(124, 58, 237, 0.2);
  }
}

.card-icon-wrap {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 3.75rem;
  height: 3.75rem;
  border-radius: 1.15rem;
  margin-bottom: 1.5rem;
  flex-shrink: 0;

  &.icon-blue {
    background: rgba(37, 99, 235, 0.12);
    color: #2563eb;
  }

  &.icon-teal {
    background: rgba(13, 148, 136, 0.12);
    color: #0d9488;
  }

  &.icon-amber {
    background: rgba(217, 119, 6, 0.12);
    color: #d97706;
  }

  &.icon-purple {
    background: rgba(124, 58, 237, 0.12);
    color: #7c3aed;
  }

  .card-icon {
    width: 2rem;
    height: 2rem;
  }
}

.card-title {
  font-size: clamp(1.15rem, 2.2vw, 1.375rem);
  font-weight: 800;
  color: var(--foreground);
  margin: 0 0 0.75rem 0;
  text-align: center;
}

.card-desc {
  width: 100%;
  max-width: 100%;
  font-size: clamp(0.82rem, 1.4vw, 0.9rem);
  line-height: 1.7;
  color: var(--muted-foreground);
  margin: 0;
  text-align: center;
  word-break: normal;
  overflow-wrap: break-word;
}
</style>
