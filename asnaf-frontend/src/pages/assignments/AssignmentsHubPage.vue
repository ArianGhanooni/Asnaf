<script setup lang="ts">
import type { Component } from 'vue';
import { computed } from 'vue';
import { useSessionStore } from 'src/stores/session';
import {
  Compass,
  Clock,
} from 'lucide-vue-next';

interface AssignmentHubCard {
  to: string;
  title: string;
  desc: string;
  icon: Component;
  iconClass: string;
  permission?: string;
  testId: string;
}

const sessionStore = useSessionStore();

const cards: AssignmentHubCard[] = [
  {
    to: '/missions/assignments/regional',
    title: 'تخصیص سرکشی منطقه‌ای',
    desc: 'تخصیص هدفمند زون‌ها و محلات شهری به بازرسان جهت سرکشی جامع میدانی واحدهای صنفی',
    icon: Compass,
    iconClass: 'icon-blue',
    permission: 'menu_assignments_regional',
    testId: 'card-assignment-regional',
  },
  {
    to: '/missions/assignments/followup',
    title: 'تخصیص پرونده‌های پیگیری',
    desc: 'ارجاع و تخصیص پرونده‌های نیازمند پیگیری، بازرسی مجدد و بررسی رفع نواقص اخطاریه‌ها',
    icon: Clock,
    iconClass: 'icon-purple',
    permission: 'menu_assignments_followup',
    testId: 'card-assignment-followup',
  },
];

const allowedCards = computed(() => {
  if (!sessionStore.session) return [];
  if (sessionStore.session.role === 'admin' || sessionStore.session.role === 'bossRoom') return cards;
  return cards.filter((card) => !card.permission || sessionStore.hasPermission(card.permission));
});
</script>

<template>
  <div class="assignments-hub-view" data-testid="assignments-hub-page">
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
.assignments-hub-view {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  width: 100%;
  max-width: 54rem;
  margin: 1.5rem auto 3rem;
  padding-inline: 1rem;
}

.cards-grid-container {
  display: grid;
  grid-template-columns: repeat(1, minmax(0, 1fr));
  gap: 1.5rem;
  inline-size: 100%;

  @media (min-width: 640px) {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  &.is-single-card {
    grid-template-columns: minmax(0, 1fr);
    max-inline-size: 31.25rem;
    margin-inline: auto;
  }
}

.hub-hero-card {
  container-type: inline-size;
  container-name: hero-card;
  inline-size: 100%;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  text-align: center;
  padding: 3rem 1.5rem;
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

  &.icon-blue {
    background: rgba(37, 99, 235, 0.12);
    color: #2563eb;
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
