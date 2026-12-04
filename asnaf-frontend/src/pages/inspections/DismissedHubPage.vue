<script setup lang="ts">
import type { Component } from 'vue';
import { computed } from 'vue';
import { useSessionStore } from 'src/stores/session';
import { ShieldCheck, Clock } from 'lucide-vue-next';

interface DismissedSubCard {
  to: string;
  title: string;
  desc: string;
  icon: Component;
  iconClass: string;
  testId: string;
}

const sessionStore = useSessionStore();
const isUnion = computed(() => sessionStore.session?.role === 'union');

const allCards: DismissedSubCard[] = [
  {
    to: '/missions/inspections/dismissed/cases?duration=2m',
    title: 'منع پیگیری (مهلت ۲ ماهه)',
    desc: 'پرونده‌های دارای مهلت قانونی ۲ ماهه جهت رفع نواقص، استعلامات و صدور پروانه کسب معتبر',
    icon: ShieldCheck,
    iconClass: 'icon-emerald',
    testId: 'hub-card-dismissed-2m',
  },
  {
    to: '/missions/inspections/dismissed/cases?duration=1m',
    title: 'منع پیگیری (مهلت ۱ ماهه)',
    desc: 'پرونده‌های دارای مهلت قانونی ۱ ماهه جهت تکمیل مستندات، نامه ثبتی و تعیین تکلیف فوری',
    icon: Clock,
    iconClass: 'icon-blue',
    testId: 'hub-card-dismissed-1m',
  },
];

const allowedCards = computed(() => {
  // اتحادیه‌ها منحصراً به فرآیند مهلت ۲ ماهه دسترسی دارند
  if (isUnion.value) {
    return allCards.filter((c) => c.to.includes('duration=2m'));
  }
  return allCards;
});
</script>

<template>
  <div class="dismissed-hub-view" data-testid="dismissed-hub-page">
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
.dismissed-hub-view {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  width: 100%;
  max-width: 58rem;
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

  &.hub-card-emerald:hover {
    border-color: #059669;
    box-shadow: 0 16px 32px -8px rgba(5, 150, 105, 0.2);
  }

  &.hub-card-blue:hover {
    border-color: #2563eb;
    box-shadow: 0 16px 32px -8px rgba(37, 99, 235, 0.2);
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

  &.icon-emerald {
    background: rgba(5, 150, 105, 0.12);
    color: #059669;
  }

  &.icon-blue {
    background: rgba(37, 99, 235, 0.12);
    color: #2563eb;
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

