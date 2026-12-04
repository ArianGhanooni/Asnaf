<script setup lang="ts">
import type { Component } from 'vue';
import { computed } from 'vue';
import { useSessionStore } from 'src/stores/session';
import {
  ClipboardCheck,
  Clock,
  AlertTriangle,
  Lock,
  CheckCircle2,
  FileCheck,
} from 'lucide-vue-next';

interface InspectionStageCard {
  to: string;
  title: string;
  desc: string;
  icon: Component;
  iconClass: string;
  permission?: string;
  testId: string;
}

const sessionStore = useSessionStore();
const userRole = computed(() => sessionStore.session?.role);
const isUnion = computed(() => userRole.value === 'union');

const allCards: InspectionStageCard[] = [
  {
    to: '/missions/inspections/new',
    title: 'ثبت سرکشی جدید',
    desc: 'ثبت مشخصات واحد صنفی، اطلاعات متصدی و صدور اخطاریه بدوی بازرسی (مرحله ۱)',
    icon: ClipboardCheck,
    iconClass: 'icon-blue',
    permission: 'menu_inspections_new',
    testId: 'hub-card-new',
  },
  {
    to: '/missions/inspections/warnings',
    title: 'اخطار (مهلت ۷۲ ساعته)',
    desc: 'لیست واحدهای دارای اخطار اولیه منقضی‌شده که بیش از ۷۲ ساعت از ابلاغ آنها سپری گردیده است',
    icon: Clock,
    iconClass: 'icon-amber',
    permission: 'menu_inspections_warnings',
    testId: 'hub-card-warning',
  },
  {
    to: '/missions/inspections/seal',
    title: 'اقدام به پلمپ واحدهای صنفی',
    desc: 'واحدهای دارای دستور پلمپ صادره، برنامه‌ریزی گشت مشترک و ثبت صورتجلسه پلمپ',
    icon: Lock,
    iconClass: 'icon-red',
    permission: 'menu_inspections_seal',
    testId: 'hub-card-seal',
  },
  {
    to: '/missions/inspections/dismissed',
    title: 'منع پیگیری و مصالحه',
    desc: 'پرونده‌های دارای مهلت قانونی (امهال ۱ یا ۲ ماهه) یا دارای مجوز و پروانه معتبر',
    icon: CheckCircle2,
    iconClass: 'icon-emerald',
    permission: 'menu_missions_inspections',
    testId: 'hub-card-dismissed',
  },
  {
    to: '/missions/inspections/unseal',
    title: 'فک پلمپ واحدهای صنفی',
    desc: 'ثبت دستور فک پلمپ موقت یا دائم پس از تکمیل مدارک و پرداخت جرایم قانونی',
    icon: FileCheck,
    iconClass: 'icon-teal',
    permission: 'menu_inspections_unseal',
    testId: 'hub-card-unseal',
  },
  {
    to: '/missions/inspections/license',
    title: 'دریافت پروانه کسب',
    desc: 'ثبت و بایگانی فایل اسکن‌شده پروانه کسب و خاتمه چرخه بازرسی ماده ۲۷ (آماده اتصال به احکام تجارت)',
    icon: FileCheck,
    iconClass: 'icon-emerald',
    permission: 'menu_missions_inspections',
    testId: 'hub-card-license',
  },
];

const allowedCards = computed(() => {
  if (!sessionStore.session) return [];
  const role = sessionStore.session.role;

  if (role === 'admin' || role === 'bossRoom') return allCards;

  // بازرس افتخاری: منحصراً ثبت سرکشی جدید
  if (role === 'inspector') {
    return allCards.filter((c) => c.to === '/missions/inspections/new');
  }

  // بازرس اتاق اصناف: منحصراً ۳ صفحه (ثبت سرکشی جدید، اخطار ۷۲ ساعته، اقدام به پلمپ)
  if (role === 'roomInspector') {
    return allCards.filter((c) =>
      [
        '/missions/inspections/new',
        '/missions/inspections/warnings',
        '/missions/inspections/seal',
      ].includes(c.to),
    );
  }

  // کاربر اتاق اصناف: منع پیگیری، فک پلمپ و دریافت پروانه کسب
  if (role === 'room' || role === 'general') {
    return allCards.filter((c) =>
      [
        '/missions/inspections/dismissed',
        '/missions/inspections/unseal',
        '/missions/inspections/license',
      ].includes(c.to),
    );
  }

  // کاربر اتحادیه: کارتابل منع پیگیری و دریافت پروانه کسب
  if (role === 'union') {
    return allCards.filter((c) =>
      ['/missions/inspections/dismissed', '/missions/inspections/license'].includes(c.to),
    );
  }

  return allCards.filter((card) => {
    if (isUnion.value && (card.to === '/missions/inspections/seal' || card.to === '/missions/inspections/unseal')) {
      return false;
    }
    return !card.permission || sessionStore.hasPermission(card.permission);
  });
});
</script>

<template>
  <div class="inspections-hub-view" data-testid="unit-inspections-page">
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
.inspections-hub-view {
  display: flex;
  flex-direction: column;
  align-items: stretch;
  justify-content: center;
  width: 100%;
  max-width: 58rem;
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
  padding: 2.75rem 1.25rem;
  border-radius: 1.5rem;
  background: var(--card);
  border: 1px solid var(--border);
  text-decoration: none;
  color: inherit;
  transition: all 0.25s ease;
  min-height: 15.5rem;
  box-sizing: border-box;

  @media (max-width: 640px) {
    padding: 2rem 1rem;
  }

  &:hover {
    transform: translateY(-4px);
    box-shadow: 0 16px 32px -8px rgba(0, 0, 0, 0.12);
  }

  &.hub-card-blue:hover {
    border-color: #2563eb;
    box-shadow: 0 16px 32px -8px rgba(37, 99, 235, 0.2);
  }

  &.hub-card-amber:hover {
    border-color: #d97706;
    box-shadow: 0 16px 32px -8px rgba(217, 119, 6, 0.2);
  }

  &.hub-card-orange:hover {
    border-color: #ea580c;
    box-shadow: 0 16px 32px -8px rgba(234, 88, 12, 0.2);
  }

  &.hub-card-red:hover {
    border-color: #dc2626;
    box-shadow: 0 16px 32px -8px rgba(220, 38, 38, 0.2);
  }

  &.hub-card-emerald:hover {
    border-color: #059669;
    box-shadow: 0 16px 32px -8px rgba(5, 150, 105, 0.2);
  }

  &.hub-card-teal:hover {
    border-color: #0d9488;
    box-shadow: 0 16px 32px -8px rgba(13, 148, 136, 0.2);
  }
}

.card-icon-wrap {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 3.75rem;
  height: 3.75rem;
  border-radius: 1.15rem;
  margin-bottom: 1.25rem;

  &.icon-blue {
    background: rgba(37, 99, 235, 0.12);
    color: #2563eb;
  }

  &.icon-amber {
    background: rgba(217, 119, 6, 0.12);
    color: #d97706;
  }

  &.icon-orange {
    background: rgba(234, 88, 12, 0.12);
    color: #ea580c;
  }

  &.icon-red {
    background: rgba(220, 38, 38, 0.12);
    color: #dc2626;
  }

  &.icon-emerald {
    background: rgba(5, 150, 105, 0.12);
    color: #059669;
  }

  &.icon-teal {
    background: rgba(13, 148, 136, 0.12);
    color: #0d9488;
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
  font-size: clamp(1.15rem, 4.2cqw, 1.3rem);
  font-weight: 800;
  color: var(--foreground);
  margin: 0 0 0.65rem 0;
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
