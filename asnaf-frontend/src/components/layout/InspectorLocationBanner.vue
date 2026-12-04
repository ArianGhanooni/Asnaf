<script setup lang="ts">
import { ref, computed } from 'vue';
import { useQuasar } from 'quasar';
import { useSessionStore } from 'src/stores/session';
import {
  inspectorLocationState,
  optionalInspectorLocationSync,
} from 'src/services/optionalInspectorLocationSync';
import { detectGeolocationPlatform } from 'src/utils/browserGeolocation';
import {
  MapPinOff,
  MapPin,
  Settings,
  RefreshCw,
  HelpCircle,
  X,
  Smartphone,
  CheckCircle2,
} from 'lucide-vue-next';

const $q = useQuasar();
const sessionStore = useSessionStore();
const isBusy = ref(false);

const isInspectorRole = computed(() => {
  const role = sessionStore.session?.role;
  return role === 'inspector' || role === 'roomInspector';
});

const shouldShowBanner = computed(() => {
  if (!isInspectorRole.value) return false;
  return (
    inspectorLocationState.status === 'permission_denied' ||
    inspectorLocationState.status === 'prompt_needed' ||
    inspectorLocationState.status === 'gps_disabled'
  );
});

const platform = computed(() => detectGeolocationPlatform());

const bannerTitle = computed(() => {
  if (inspectorLocationState.status === 'gps_disabled') {
    return 'موقعیت‌یاب (GPS) دستگاه خاموش است';
  }
  if (inspectorLocationState.status === 'prompt_needed') {
    return 'دسترسی موقعیت مکانی (GPS) هنوز تایید نشده است';
  }
  return 'دسترسی به موقعیت مکانی (GPS) مسدود شده است';
});

const bannerDescription = computed(() => {
  if (inspectorLocationState.isNative) {
    if (inspectorLocationState.status === 'gps_disabled') {
      return 'برای ثبت موقعیت مکانی بازرسی‌ها، لطفاً GPS گوشی خود را روشن کنید.';
    }
    if (inspectorLocationState.canRequestSystemDialog) {
      return 'برای ثبت موقعیت مکانی در مأموریت‌ها، روی دکمه زیر بزنید و گزینه Allow (مجاز) را انتخاب کنید.';
    }
    return 'به دلیل رد قبلی مجوز، اندروید پنجره مجوز را بسته است؛ روی دکمه زیر بزنید تا مستقیماً صفحه تنظیمات دسترسی برنامه باز شود.';
  }
  return 'به دلیل رد شدن قبلی دسترسی در مرورگر، ثبت خودکار موقعیت متوقف شده است. از دکمه‌های زیر برای فعال‌سازی مجدد استفاده کنید.';
});

const primaryActionLabel = computed(() => {
  if (inspectorLocationState.isNative) {
    if (inspectorLocationState.status === 'gps_disabled') {
      return 'روشن کردن GPS گوشی';
    }
    if (inspectorLocationState.canRequestSystemDialog) {
      return 'درخواست مجدد مجوز GPS';
    }
    return 'باز کردن تنظیمات دسترسی برنامه';
  }
  return 'تلاش مجدد و فعال‌سازی GPS';
});

async function handlePrimaryAction(): Promise<void> {
  if (isBusy.value) return;
  isBusy.value = true;
  try {
    const result = await optionalInspectorLocationSync.requestOrRecoverPermission();
    if (result === 'granted') {
      $q.notify({
        type: 'positive',
        message: 'دسترسی موقعیت مکانی (GPS) با موفقیت فعال شد و در حال ثبت است.',
        position: 'top',
        timeout: 3000,
      });
    } else if (result === 'opened_native_settings') {
      $q.notify({
        type: 'info',
        message: 'در صفحه تنظیمات برنامه: بخش Permissions > Location را روی Allow قرار داده و به برنامه برگردید.',
        position: 'top',
        timeout: 5500,
      });
    }
  } finally {
    isBusy.value = false;
  }
}

async function handleOpenAppSettingsDirect(): Promise<void> {
  await optionalInspectorLocationSync.openNativeAppSettings();
}

async function handleOpenLocationSettingsDirect(): Promise<void> {
  await optionalInspectorLocationSync.openNativeLocationSettings();
}
</script>

<template>
  <div v-if="isInspectorRole">
    <!-- Top Persistent Warning Banner when GPS Permission is Denied or Disabled -->
    <transition name="banner-slide">
      <div
        v-if="shouldShowBanner"
        class="location-recovery-banner"
        data-testid="inspector-location-recovery-banner"
      >
        <div class="banner-content">
          <div class="banner-icon-wrap">
            <MapPinOff class="banner-icon" />
          </div>
          <div class="banner-text-group">
            <span class="banner-title">{{ bannerTitle }}</span>
            <span class="banner-desc">{{ bannerDescription }}</span>
          </div>
        </div>

        <div class="banner-actions">
          <button
            type="button"
            class="banner-btn-primary"
            :disabled="isBusy"
            data-testid="btn-recover-location-permission"
            @click="handlePrimaryAction"
          >
            <RefreshCw v-if="isBusy" class="btn-icon spin" />
            <Settings v-else-if="inspectorLocationState.isNative && !inspectorLocationState.canRequestSystemDialog" class="btn-icon" />
            <MapPin v-else class="btn-icon" />
            <span>{{ primaryActionLabel }}</span>
          </button>

          <button
            type="button"
            class="banner-btn-secondary"
            data-testid="btn-open-location-guide"
            @click="optionalInspectorLocationSync.openGuideModal()"
          >
            <HelpCircle class="btn-icon" />
            <span>راهنمای فعال‌سازی</span>
          </button>
        </div>
      </div>
    </transition>

    <!-- Interactive Step-by-Step Permission Recovery Guide Modal -->
    <Teleport to="body">
      <div
        v-if="inspectorLocationState.showGuideModal"
        class="loc-guide-backdrop"
        dir="rtl"
        data-testid="location-recovery-guide-modal"
        @click.self="optionalInspectorLocationSync.closeGuideModal()"
      >
        <div class="loc-guide-card">
          <div class="loc-guide-header">
            <div class="loc-guide-header-title">
              <div class="loc-guide-badge-icon">
                <MapPinOff class="w-5 h-5" />
              </div>
              <div>
                <h3 class="guide-title">راهنمای رفع مسدودیت موقعیت مکانی (GPS)</h3>
                <p class="guide-subtitle">
                  {{
                    inspectorLocationState.isNative
                      ? 'اپلیکیشن موبایل دیده‌بان اصناف (اندروید)'
                      : 'فعال‌سازی مجدد مجوز در مرورگر'
                  }}
                </p>
              </div>
            </div>
            <button
              type="button"
              class="guide-close-btn"
              aria-label="بستن"
              @click="optionalInspectorLocationSync.closeGuideModal()"
            >
              <X class="w-5 h-5" />
            </button>
          </div>

          <div class="loc-guide-body">
            <!-- Native Android Capacitor Guide -->
            <template v-if="inspectorLocationState.isNative">
              <div class="guide-notice">
                هنگامی که در اندروید مجوز موقعیت مکانی رد شود، سیستم‌عامل پنجره پاپ‌آپ را غیرفعال می‌کند. با ۳ گام ساده زیر مجوز را فعال کنید؛ به محض بازگشت به برنامه، موقعیت مکانی به‌صورت خودکار ثبت می‌شود:
              </div>

              <div class="guide-steps-list">
                <div class="guide-step-item">
                  <span class="step-num">۱</span>
                  <div class="step-text">
                    روی دکمه <strong>«باز کردن تنظیمات دسترسی برنامه»</strong> در پایین همین پنجره بزنید تا مستقیماً صفحه اطلاعات برنامه باز شود.
                  </div>
                </div>
                <div class="guide-step-item">
                  <span class="step-num">۲</span>
                  <div class="step-text">
                    وارد بخش <strong>Permissions (مجوزها)</strong> و سپس <strong>Location (موقعیت مکانی)</strong> شوید.
                  </div>
                </div>
                <div class="guide-step-item">
                  <span class="step-num">۳</span>
                  <div class="step-text">
                    گزینه <strong>Allow only while using the app (مجاز هنگام استفاده از برنامه)</strong> را انتخاب کرده و دکمه بازگشت گوشی را بزنید.
                  </div>
                </div>
              </div>

              <div class="native-direct-btns">
                <button
                  type="button"
                  class="guide-action-primary"
                  @click="handleOpenAppSettingsDirect"
                >
                  <Settings class="btn-icon" />
                  <span>۱. باز کردن تنظیمات دسترسی برنامه (Permissions)</span>
                </button>

                <button
                  type="button"
                  class="guide-action-secondary"
                  @click="handleOpenLocationSettingsDirect"
                >
                  <Smartphone class="btn-icon" />
                  <span>۲. باز کردن تنظیمات روشن/خاموش کردن GPS گوشی</span>
                </button>
              </div>
            </template>

            <!-- Web Browser Guide (Android Chrome / iOS Safari / Desktop) -->
            <template v-else>
              <div class="guide-notice">
                وقتی در مرورگر گزینه <strong>Block / Don't Allow</strong> انتخاب شود، مرورگر اجازه نمایش مجدد پاپ‌آپ را تا زمان تغییر از نوار آدرس نمی‌دهد:
              </div>

              <div v-if="platform === 'ios'" class="guide-steps-list">
                <div class="guide-step-item">
                  <span class="step-num">۱</span>
                  <div class="step-text">
                    در آیفون وارد <strong>Settings &gt; Privacy &amp; Security &gt; Location Services</strong> شوید و مطمئن شوید روشن است.
                  </div>
                </div>
                <div class="guide-step-item">
                  <span class="step-num">۲</span>
                  <div class="step-text">
                    در همان لیست، مرورگر <strong>Safari Websites</strong> یا <strong>Chrome</strong> را روی <strong>While Using the App</strong> قرار دهید.
                  </div>
                </div>
                <div class="guide-step-item">
                  <span class="step-num">۳</span>
                  <div class="step-text">
                    در نوار آدرس Safari روی آیکون <strong>aA</strong> یا تنظیمات کنار آدرس بزنید &gt; <strong>Website Settings</strong> &gt; گزینه <strong>Location</strong> را روی <strong>Allow</strong> قرار دهید.
                  </div>
                </div>
              </div>

              <div v-else class="guide-steps-list">
                <div class="guide-step-item">
                  <span class="step-num">۱</span>
                  <div class="step-text">
                    روی <strong>آیکون تنظیمات / قفل</strong> کنار نوار آدرس مرورگر (سمت چپ آدرس <code>asnaf.ailand.ai</code>) کلیک کنید.
                  </div>
                </div>
                <div class="guide-step-item">
                  <span class="step-num">۲</span>
                  <div class="step-text">
                    وارد بخش <strong>Permissions (مجوزها)</strong> شده و کلید <strong>Location (موقعیت مکانی)</strong> را روی حالت <strong>Allow (مجاز)</strong> یا <strong>Reset permission</strong> قرار دهید.
                  </div>
                </div>
                <div class="guide-step-item">
                  <span class="step-num">۳</span>
                  <div class="step-text">
                    سپس روی دکمه <strong>«بررسی مجدد و اتصال GPS»</strong> در زیر کلیک کنید تا موقعیت مکانی بلافاصله فعال شود.
                  </div>
                </div>
              </div>
            </template>
          </div>

          <div class="loc-guide-footer">
            <button
              type="button"
              class="guide-verify-btn"
              :disabled="isBusy"
              data-testid="btn-guide-recheck-gps"
              @click="handlePrimaryAction"
            >
              <RefreshCw v-if="isBusy" class="btn-icon spin" />
              <CheckCircle2 v-else class="btn-icon" />
              <span>بررسی مجدد و اتصال GPS</span>
            </button>

            <button
              type="button"
              class="guide-dismiss-btn"
              @click="optionalInspectorLocationSync.closeGuideModal()"
            >
              بستن راهنما
            </button>
          </div>
        </div>
      </div>
    </Teleport>
  </div>
</template>

<style scoped lang="scss">
.location-recovery-banner {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 0.75rem;
  padding: 0.75rem 1.25rem;
  background: rgba(239, 68, 68, 0.1);
  border-bottom: 1px solid rgba(239, 68, 68, 0.3);
  color: var(--foreground);
}

.banner-content {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  flex: 1;
  min-width: 240px;
}

.banner-icon-wrap {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 2.25rem;
  height: 2.25rem;
  border-radius: 9999px;
  background: rgba(239, 68, 68, 0.16);
  color: #dc2626;
  flex-shrink: 0;
}

.banner-icon {
  width: 1.2rem;
  height: 1.2rem;
}

.banner-text-group {
  display: flex;
  flex-direction: column;
  gap: 0.15rem;
}

.banner-title {
  font-size: 0.85rem;
  font-weight: 800;
  color: #dc2626;
}

.banner-desc {
  font-size: 0.76rem;
  color: var(--muted-foreground);
  line-height: 1.5;
}

.banner-actions {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.5rem;
}

.banner-btn-primary {
  display: inline-flex;
  align-items: center;
  gap: 0.4rem;
  padding: 0.45rem 0.9rem;
  border-radius: var(--radius-md);
  background: #dc2626;
  color: #ffffff;
  border: none;
  font-size: 0.78rem;
  font-weight: 700;
  cursor: pointer;
  transition: opacity 0.15s ease;
}

.banner-btn-primary:hover:not(:disabled) {
  opacity: 0.92;
}

.banner-btn-primary:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.banner-btn-secondary {
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  padding: 0.45rem 0.75rem;
  border-radius: var(--radius-md);
  background: var(--card);
  color: var(--foreground);
  border: 1px solid var(--border);
  font-size: 0.76rem;
  font-weight: 600;
  cursor: pointer;
}

.banner-btn-secondary:hover {
  background: var(--muted);
}

.btn-icon {
  width: 1rem;
  height: 1rem;
}

.spin {
  animation: loc-spin 1s linear infinite;
}

@keyframes loc-spin {
  from {
    transform: rotate(0deg);
  }
  to {
    transform: rotate(360deg);
  }
}

.loc-guide-backdrop {
  position: fixed;
  inset: 0;
  z-index: 9999;
  background: rgba(15, 23, 42, 0.65);
  backdrop-filter: blur(3px);
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 1rem;
}

.loc-guide-card {
  width: 100%;
  max-width: 520px;
  background: var(--card);
  color: var(--foreground);
  border: 1px solid var(--border);
  border-radius: var(--radius-xl, 1rem);
  box-shadow: 0 20px 45px rgba(0, 0, 0, 0.3);
  overflow: hidden;
  display: flex;
  flex-direction: column;
}

.loc-guide-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 1rem 1.25rem;
  border-bottom: 1px solid var(--border);
  background: var(--muted);
}

.loc-guide-header-title {
  display: flex;
  align-items: center;
  gap: 0.75rem;
}

.loc-guide-badge-icon {
  width: 2.5rem;
  height: 2.5rem;
  border-radius: 0.75rem;
  background: rgba(239, 68, 68, 0.14);
  color: #dc2626;
  display: flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
}

.guide-title {
  margin: 0;
  font-size: 0.95rem;
  font-weight: 800;
}

.guide-subtitle {
  margin: 0.15rem 0 0;
  font-size: 0.75rem;
  color: var(--muted-foreground);
}

.guide-close-btn {
  background: transparent;
  border: none;
  color: var(--muted-foreground);
  cursor: pointer;
  padding: 0.35rem;
  border-radius: 0.5rem;
}

.loc-guide-body {
  padding: 1.25rem;
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.guide-notice {
  font-size: 0.8rem;
  line-height: 1.65;
  color: var(--foreground);
  background: rgba(245, 158, 11, 0.1);
  border: 1px solid rgba(245, 158, 11, 0.3);
  border-radius: var(--radius-md);
  padding: 0.75rem 0.9rem;
}

.guide-steps-list {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
}

.guide-step-item {
  display: flex;
  align-items: flex-start;
  gap: 0.75rem;
  background: var(--muted);
  padding: 0.75rem;
  border-radius: var(--radius-md);
  border: 1px solid var(--border);
}

.step-num {
  width: 1.6rem;
  height: 1.6rem;
  border-radius: 9999px;
  background: var(--primary);
  color: #ffffff;
  font-size: 0.8rem;
  font-weight: 800;
  display: flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
}

.step-text {
  font-size: 0.8rem;
  line-height: 1.6;
  color: var(--foreground);
}

.native-direct-btns {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
}

.guide-action-primary {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 0.5rem;
  width: 100%;
  padding: 0.65rem 1rem;
  border-radius: var(--radius-md);
  background: var(--primary);
  color: #ffffff;
  border: none;
  font-size: 0.82rem;
  font-weight: 700;
  cursor: pointer;
}

.guide-action-secondary {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 0.5rem;
  width: 100%;
  padding: 0.6rem 1rem;
  border-radius: var(--radius-md);
  background: var(--muted);
  color: var(--foreground);
  border: 1px solid var(--border);
  font-size: 0.78rem;
  font-weight: 600;
  cursor: pointer;
}

.loc-guide-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  padding: 0.9rem 1.25rem;
  border-top: 1px solid var(--border);
  background: var(--muted);
}

.guide-verify-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 0.45rem;
  flex: 1;
  padding: 0.6rem 1rem;
  border-radius: var(--radius-md);
  background: #16a34a;
  color: #ffffff;
  border: none;
  font-size: 0.82rem;
  font-weight: 700;
  cursor: pointer;
}

.guide-dismiss-btn {
  padding: 0.6rem 1rem;
  border-radius: var(--radius-md);
  background: var(--card);
  color: var(--foreground);
  border: 1px solid var(--border);
  font-size: 0.8rem;
  font-weight: 600;
  cursor: pointer;
}
</style>
