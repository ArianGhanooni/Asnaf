<script setup lang="ts">
import type { Component } from 'vue';
import { computed } from 'vue';
import { useSessionStore } from 'src/stores/session';
import {
  MapPin,
  UserCheck,
  ClipboardCheck,
} from 'lucide-vue-next';

interface MissionsHubCard {
  to: string;
  title: string;
  desc: string;
  icon: Component;
  iconClass: string;
  permission?: string;
  testId: string;
}

const sessionStore = useSessionStore();

const cards: MissionsHubCard[] = [
  {
    to: '/missions/gis',
    title: 'مانیتورینگ زنده و پایش GIS',
    desc: 'نقشه جامع GIS شهرستان اهواز، موقعیت زنده بازرسان و مانیتورینگ مکانی ماموریت‌ها',
    icon: MapPin,
    iconClass: 'icon-blue',
    permission: 'menu_missions_gis',
    testId: 'card-missions-gis',
  },
  {
    to: '/missions/assignments',
    title: 'تخصیص ماموریت‌های بازرسی',
    desc: 'تخصیص سرکشی محلات شهری و ارجاع پرونده‌های بازرسی مجدد به بازرسان میدانی',
    icon: UserCheck,
    iconClass: 'icon-emerald',
    permission: 'menu_missions_assignments',
    testId: 'card-missions-assignments',
  },
  {
    to: '/missions/inspections',
    title: 'گردش پرونده‌های بازرسی و نظارت میدانی',
    desc: 'ثبت سرکشی میدانی، مدیریت مراحل اخطار ۷۲ ساعته، اماکن، پلمپ و فک پلمپ',
    icon: ClipboardCheck,
    iconClass: 'icon-amber',
    permission: 'menu_missions_inspections',
    testId: 'card-missions-inspections',
  },
];

const allowedCards = computed(() => {
  if (!sessionStore.session) return [];
  const role = sessionStore.session.role;
  if (role === 'admin' || role === 'bossRoom') return cards;
  // فقط ادمین و رئیس اتاق به مانیتورینگ GIS و تخصیص ماموریت دسترسی دارند
  return cards.filter((card) => card.to === '/missions/inspections');
});
</script>

<template>
  <div class="missions-hub-view" data-testid="missions-hub-page">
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
.missions-hub-view {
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
    padding: 2.25rem 1rem;
  }

  &:hover {
    transform: translateY(-4px);
    box-shadow: 0 16px 32px -8px rgba(0, 0, 0, 0.12);
  }

  &.hub-card-blue:hover {
    border-color: #2563eb;
    box-shadow: 0 16px 32px -8px rgba(37, 99, 235, 0.2);
  }

  &.hub-card-emerald:hover {
    border-color: #059669;
    box-shadow: 0 16px 32px -8px rgba(5, 150, 105, 0.2);
  }

  &.hub-card-amber:hover {
    border-color: #d97706;
    box-shadow: 0 16px 32px -8px rgba(217, 119, 6, 0.2);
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

  &.icon-blue {
    background: rgba(37, 99, 235, 0.12);
    color: #2563eb;
  }

  &.icon-emerald {
    background: rgba(5, 150, 105, 0.12);
    color: #059669;
  }

  &.icon-amber {
    background: rgba(217, 119, 6, 0.12);
    color: #d97706;
  }

  .card-icon {
    width: 2rem;
    height: 2rem;
  }
}

.card-title {
  font-size: clamp(1.15rem, 4.2cqw, 1.35rem);
  font-weight: 800;
  color: var(--foreground);
  margin: 0 0 0.75rem 0;
  text-align: center;
}

.card-desc {
  width: 100%;
  max-width: 100%;
  font-size: clamp(0.78rem, 3.2cqw, 0.88rem);
  line-height: 1.65;
  color: var(--muted-foreground);
  margin: 0;
  text-align: center;
  word-break: normal;
  overflow-wrap: break-word;
}
</style>

