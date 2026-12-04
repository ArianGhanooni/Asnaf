<script setup lang="ts">
import { ref, computed, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { Capacitor } from '@capacitor/core';
import { useQuasar } from 'quasar';
import { isValidCoordinate } from 'src/utils/ahvazNeighborhoods';
import {
  Navigation,
  ExternalLink,
  ArrowLeft,
  Route,
  X,
  Copy,
  MapPin,
} from 'lucide-vue-next';

interface Props {
  readonly modelValue: boolean;
  readonly unitName?: string | undefined;
  readonly address?: string | undefined;
  readonly latitude: number;
  readonly longitude: number;
  readonly originLatitude?: number | undefined;
  readonly originLongitude?: number | undefined;
}

const props = withDefaults(defineProps<Props>(), {
  unitName: 'واحد صنفی',
  address: '',
  originLatitude: undefined,
  originLongitude: undefined,
});

const emit = defineEmits<{
  (e: 'update:modelValue', value: boolean): void;
}>();

const $q = useQuasar();
const router = useRouter();
const route = useRoute();

const isOpen = computed({
  get: () => props.modelValue,
  set: (val: boolean) => emit('update:modelValue', val),
});

const currentOriginLat = ref<number | null>(props.originLatitude ?? null);
const currentOriginLng = ref<number | null>(props.originLongitude ?? null);

function resolveOrigin(): void {
  if (
    typeof props.originLatitude === 'number' &&
    typeof props.originLongitude === 'number' &&
    isValidCoordinate(props.originLatitude, props.originLongitude)
  ) {
    currentOriginLat.value = props.originLatitude;
    currentOriginLng.value = props.originLongitude;
    return;
  }

  currentOriginLat.value = null;
  currentOriginLng.value = null;
}

watch(
  () => props.modelValue,
  (val) => {
    if (val) {
      resolveOrigin();
    }
  },
  { immediate: true },
);

interface NavOption {
  id: string;
  name: string;
  tagline: string;
  badge: string;
  color: string;
  iconBg: string;
  isInternal?: boolean;
  getUrl: (lat: number, lng: number) => string;
}

const navOptions = computed<NavOption[]>(() => {
  const oLat = currentOriginLat.value;
  const oLng = currentOriginLng.value;
  const hasOrigin = typeof oLat === 'number' && typeof oLng === 'number' && isValidCoordinate(oLat, oLng);

  return [
    {
      id: 'in-app',
      name: 'مسیریابی درون نرم‌افزاری',
      tagline: 'مسیریابی مستقیم روی نقشه نشان در داخل سامانه همراه با راهنمای گام‌به‌گام مسیر',
      badge: 'درون‌برنامه‌ای',
      color: '#7c3aed',
      iconBg: 'rgba(124, 58, 237, 0.12)',
      isInternal: true,
      getUrl: () => '/missions/navigation',
    },
    {
      id: 'neshan',
      name: 'مسیریاب نشان',
      tagline: 'مسیریاب هوشمند ایرانی با پشتیبانی دقیق معابر و طرح‌های اهواز',
      badge: 'پیشنهادی',
      color: '#0284c7',
      iconBg: 'rgba(2, 132, 199, 0.1)',
      getUrl: (lat, lng) =>
        hasOrigin
          ? `https://neshan.org/maps/routing?origin=${oLat},${oLng}&destination=${lat},${lng}`
          : `https://neshan.org/maps/routing?destination=${lat},${lng}`,
    },
    {
      id: 'balad',
      name: 'مسیریاب بلد',
      tagline: 'نقشه و مسیریاب سخنگوی فارسی با گزارش ترافیک محلی',
      badge: 'داخلی',
      color: '#16a34a',
      iconBg: 'rgba(22, 163, 74, 0.1)',
      getUrl: (lat, lng) =>
        hasOrigin
          ? `https://balad.ir/routing?origin=${oLat},${oLng}&destination=${lat},${lng}`
          : `https://balad.ir/location?latitude=${lat}&longitude=${lng}`,
    },
    {
      id: 'google',
      name: 'Google Maps',
      tagline: 'نقشه و مسیریابی استاندارد گوگل',
      badge: 'بین‌المللی',
      color: '#ea4335',
      iconBg: 'rgba(234, 67, 53, 0.1)',
      getUrl: (lat, lng) =>
        hasOrigin
          ? `https://www.google.com/maps/dir/?api=1&origin=${oLat},${oLng}&destination=${lat},${lng}`
          : `https://www.google.com/maps/dir/?api=1&destination=${lat},${lng}`,
    },
    {
      id: 'waze',
      name: 'Waze',
      tagline: 'مسیریابی برخط ترافیکی بر پایه گزارش‌های رانندگان',
      badge: 'جامعه‌محور',
      color: '#0ea5e9',
      iconBg: 'rgba(14, 165, 233, 0.1)',
      getUrl: (lat, lng) => `https://waze.com/ul?ll=${lat},${lng}&navigate=yes`,
    },
  ];
});

function openNav(opt: NavOption): void {
  if (opt.isInternal) {
    const query: Record<string, string> = {
      lat: String(props.latitude),
      lng: String(props.longitude),
      name: props.unitName || 'واحد صنفی',
    };
    if (props.address) {
      query.address = props.address;
    }
    if (
      typeof currentOriginLat.value === 'number' &&
      typeof currentOriginLng.value === 'number' &&
      isValidCoordinate(currentOriginLat.value, currentOriginLng.value)
    ) {
      query.originLat = String(currentOriginLat.value);
      query.originLng = String(currentOriginLng.value);
    }
    if (route?.fullPath) {
      query.from = route.fullPath;
    }
    isOpen.value = false;
    void router.push({ path: '/missions/navigation', query });
    return;
  }

  const url = opt.getUrl(props.latitude, props.longitude);
  const target = Capacitor.isNativePlatform() ? '_system' : '_blank';
  window.open(url, target, 'noopener,noreferrer');
  isOpen.value = false;
}

async function copyCoordinates(): Promise<void> {
  const text = `${props.latitude}, ${props.longitude}`;
  try {
    if (navigator?.clipboard?.writeText) {
      await navigator.clipboard.writeText(text);
      $q.notify({
        type: 'positive',
        message: 'مختصات جغرافیایی در کلیپ‌بورد کپی شد.',
        caption: text,
        position: 'top',
        timeout: 2500,
      });
    }
  } catch {
    // ignore
  }
}
</script>

<template>
  <q-dialog
    v-model="isOpen"
    transition-show="scale"
    transition-hide="scale"
  >
    <q-card class="nav-dialog-card" dir="rtl" data-testid="navigation-chooser-dialog">
      <!-- Header -->
      <q-card-section class="nav-dialog-header">
        <div class="header-main">
          <div class="header-icon-wrap">
            <Navigation class="icon-sm text-white" />
          </div>
          <div class="header-titles">
            <h3 class="dialog-title">انتخاب نرم‌افزار مسیریابی</h3>
            <p class="dialog-subtitle">مسیریابی به سمت واحد «{{ props.unitName }}»</p>
          </div>
        </div>
        <button
          type="button"
          class="dialog-close-btn"
          aria-label="بستن"
          @click="isOpen = false"
        >
          <X class="icon-sm" />
        </button>
      </q-card-section>

      <q-separator />

      <!-- Location info strip -->
      <div v-if="props.address || (props.latitude && props.longitude)" class="target-info-strip">
        <MapPin class="icon-xs text-primary shrink-0" />
        <span v-if="props.address" class="address-text">{{ props.address }}</span>
        <button
          type="button"
          class="copy-coords-btn"
          title="کپی مختصات"
          @click="copyCoordinates"
        >
          <Copy class="icon-xxs" />
          <span>{{ props.latitude.toFixed(5) }}, {{ props.longitude.toFixed(5) }}</span>
        </button>
      </div>

      <!-- App choices list -->
      <q-card-section class="nav-options-list">
        <button
          v-for="opt in navOptions"
          :key="opt.id"
          type="button"
          class="nav-option-item"
          :data-testid="`nav-option-${opt.id}`"
          @click="openNav(opt)"
        >
          <div class="opt-icon-box" :style="{ background: opt.iconBg, color: opt.color }">
            <Route v-if="opt.isInternal" class="icon-sm" />
            <Navigation v-else class="icon-sm" />
          </div>
          <div class="opt-text-block">
            <div class="opt-name-row">
              <span class="opt-name">{{ opt.name }}</span>
              <span class="opt-badge" :style="{ background: opt.iconBg, color: opt.color }">{{ opt.badge }}</span>
            </div>
            <p class="opt-tagline">{{ opt.tagline }}</p>
          </div>
          <ArrowLeft v-if="opt.isInternal" class="icon-xs opt-external-icon" />
          <ExternalLink v-else class="icon-xs opt-external-icon" />
        </button>
      </q-card-section>

      <q-separator />

      <!-- Footer -->
      <q-card-actions class="nav-dialog-footer">
        <button
          type="button"
          class="btn-nav-cancel"
          @click="isOpen = false"
        >
          انصراف
        </button>
      </q-card-actions>
    </q-card>
  </q-dialog>
</template>

<style scoped lang="scss">
.nav-dialog-card {
  width: 100%;
  max-width: 460px;
  background: var(--card, #ffffff);
  border-radius: 1rem;
  box-shadow: 0 20px 40px rgba(0, 0, 0, 0.2);
  border: 1px solid var(--border, #e2e8f0);
  overflow: hidden;
}

.nav-dialog-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 1.1rem 1.25rem;
  background: var(--muted, #f8fafc);
}

.header-main {
  display: flex;
  align-items: center;
  gap: 0.75rem;
}

.header-icon-wrap {
  width: 36px;
  height: 36px;
  border-radius: 0.6rem;
  background: linear-gradient(135deg, #2563eb, #7c3aed);
  display: flex;
  align-items: center;
  justify-content: center;
  box-shadow: 0 4px 10px rgba(37, 99, 235, 0.3);
}

.header-titles {
  display: flex;
  flex-direction: column;
}

.dialog-title {
  margin: 0;
  font-size: 0.98rem;
  font-weight: 800;
  color: var(--foreground, #0f172a);
}

.dialog-subtitle {
  margin: 0.15rem 0 0;
  font-size: 0.76rem;
  color: var(--muted-foreground, #64748b);
}

.dialog-close-btn {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 2rem;
  height: 2rem;
  border: none;
  background: transparent;
  border-radius: 9999px;
  color: var(--muted-foreground, #64748b);
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover {
    background: var(--border, #e2e8f0);
    color: var(--foreground, #0f172a);
  }
}

.target-info-strip {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.5rem;
  padding: 0.6rem 1.25rem;
  background: rgba(37, 99, 235, 0.04);
  border-bottom: 1px solid var(--border, #e2e8f0);
  font-size: 0.76rem;
}

.address-text {
  flex: 1;
  color: var(--foreground, #1e293b);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.copy-coords-btn {
  display: inline-flex;
  align-items: center;
  gap: 0.3rem;
  background: var(--card, #ffffff);
  border: 1px solid var(--border, #cbd5e1);
  border-radius: 0.35rem;
  padding: 0.2rem 0.45rem;
  font-size: 0.7rem;
  color: var(--muted-foreground, #64748b);
  cursor: pointer;
  direction: ltr;

  &:hover {
    background: var(--muted, #f1f5f9);
    color: var(--primary, #2563eb);
  }
}

.nav-options-list {
  padding: 0.85rem 1.25rem;
  display: flex;
  flex-direction: column;
  gap: 0.65rem;
}

.nav-option-item {
  width: 100%;
  display: flex;
  align-items: center;
  gap: 0.85rem;
  padding: 0.8rem 1rem;
  background: var(--card, #ffffff);
  border: 1.5px solid var(--border, #e2e8f0);
  border-radius: 0.75rem;
  cursor: pointer;
  text-align: right;
  transition: all 0.2s ease;

  &:hover {
    border-color: #2563eb;
    background: rgba(37, 99, 235, 0.03);
    transform: translateY(-1px);
    box-shadow: 0 4px 12px rgba(0, 0, 0, 0.05);

    .opt-external-icon {
      color: #2563eb;
      transform: translateX(-2px);
    }
  }
}

.opt-icon-box {
  width: 38px;
  height: 38px;
  border-radius: 0.55rem;
  display: flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
}

.opt-text-block {
  flex: 1;
  display: flex;
  flex-direction: column;
}

.opt-name-row {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.opt-name {
  font-size: 0.88rem;
  font-weight: 700;
  color: var(--foreground, #0f172a);
}

.opt-badge {
  font-size: 0.68rem;
  font-weight: 700;
  padding: 0.15rem 0.45rem;
  border-radius: 9999px;
}

.opt-tagline {
  margin: 0.15rem 0 0;
  font-size: 0.72rem;
  color: var(--muted-foreground, #64748b);
  line-height: 1.4;
}

.opt-external-icon {
  color: var(--muted-foreground, #94a3b8);
  transition: all 0.2s ease;
  flex-shrink: 0;
}

.nav-dialog-footer {
  padding: 0.75rem 1.25rem;
  display: flex;
  justify-content: flex-end;
}

.btn-nav-cancel {
  padding: 0.5rem 1.15rem;
  border-radius: 0.55rem;
  border: 1px solid var(--border, #cbd5e1);
  background: var(--card, #ffffff);
  color: var(--foreground, #334155);
  font-size: 0.82rem;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover {
    background: var(--muted, #f1f5f9);
  }
}

.shrink-0 {
  flex-shrink: 0;
}
</style>

