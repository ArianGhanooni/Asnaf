<script setup lang="ts">
import { ref, computed, onMounted, onBeforeUnmount, watch } from 'vue';
import { useRouter } from 'vue-router';
import { useQuasar } from 'quasar';
import { useUnitsStore } from 'src/stores/units';
import { useUnionsStore } from 'src/stores/unions';
import { useSessionStore } from 'src/stores/session';
import { useConstantsStore } from 'src/stores/constants';
import { ahvazNeighborhoods, findNeighborhoodByCoords } from 'src/utils/ahvazNeighborhoods';
import NeshanLocationPickerMap from 'src/components/map/NeshanLocationPickerMap.vue';
import RiskPill from 'src/components/gov/RiskPill.vue';
import NonCoopBanner from 'src/components/gov/NonCoopBanner.vue';
import AutoCompleteSelect from 'src/components/common/AutoCompleteSelect.vue';
import { fa } from 'src/utils/fa';
import { isValidIranianNationalCode, normalizeDigits, cleanPersianText } from 'src/utils/sharedValidators';
import { requestCurrentBrowserPosition } from 'src/utils/browserGeolocation';
import { optionalInspectorLocationSync } from 'src/services/optionalInspectorLocationSync';
import {
  containsNoSignPhrase,
  evaluateFuzzyRisk,
  parseInspectionReasonMetadata,
} from 'src/utils/fuzzyRiskEngine';
import type { InspectionReasonMetadata } from 'src/types/asnaf';
import {
  Building2,
  User,
  MapPin,
  Send,
  ChevronDown,
  Search,
  Check,
  Crosshair,
  Loader2,
  Calendar,
} from 'lucide-vue-next';

const router = useRouter();
const $q = useQuasar();
const unitsStore = useUnitsStore();
const unionsStore = useUnionsStore();
const sessionStore = useSessionStore();
const constantsStore = useConstantsStore();

// انتخاب اتحادیه با دراپ‌داون مدرن اختصاصی
const unionOptions = computed(() => unionsStore.unions.map((u) => u.name));
const isUnionDropdownOpen = ref(false);
const unionSearch = ref('');
const unionDropdownRef = ref<HTMLDivElement | null>(null);
const unionSearchInputRef = ref<HTMLInputElement | null>(null);

function toggleUnionDropdown(): void {
  isUnionDropdownOpen.value = !isUnionDropdownOpen.value;
  if (isUnionDropdownOpen.value) {
    unionSearch.value = '';
    setTimeout(() => {
      unionSearchInputRef.value?.focus();
    }, 50);
  }
}

const filteredUnions = computed(() => {
  const query = unionSearch.value.trim().toLowerCase();
  if (!query) return unionOptions.value;
  return unionOptions.value.filter((name) =>
    name.toLowerCase().includes(query)
  );
});

function selectUnion(uName: string): void {
  selectedUnion.value = uName;
  isUnionDropdownOpen.value = false;
  unionSearch.value = '';
}

function handleClickOutside(event: MouseEvent): void {
  if (unionDropdownRef.value && !unionDropdownRef.value.contains(event.target as Node)) {
    isUnionDropdownOpen.value = false;
  }
}

onMounted(() => {
  document.addEventListener('click', handleClickOutside);
  if (unionsStore.unions.length === 0 && !unionsStore.loadingUnions) {
    void unionsStore.fetchUnions();
  }
  void unitsStore.fetchFuzzyRiskSettings();
  void loadInspectionReasons();
  if (sessionStore.session?.role === 'union' && sessionStore.session?.org) {
    selectedUnion.value = sessionStore.session.org;
  }
  if (sessionStore.session?.role === 'inspector' || sessionStore.session?.role === 'roomInspector') {
    void unitsStore.fetchMissions({ onlyMine: true });
  }
});

onBeforeUnmount(() => {
  document.removeEventListener('click', handleClickOutside);
});

const violationOptions = ref<InspectionReasonMetadata[]>([]);
const loadingReasons = ref(false);
const selectedReasonId = ref('');
const selectedPrimaryReasonId = ref('');

function isNonCoopReason(opt: InspectionReasonMetadata): boolean {
  return opt.constantValue === 'REASON_NON_COOPERATION' || opt.defaultNonCooperation;
}

function isReasonSelected(opt: InspectionReasonMetadata): boolean {
  if (isNonCoopReason(opt)) {
    return hasNonCooperation.value || selectedReasonId.value === opt.id;
  }
  return selectedPrimaryReasonId.value === opt.id;
}

async function loadInspectionReasons(): Promise<void> {
  loadingReasons.value = true;
  try {
    const items = await constantsStore.fetchChildrenByRootCode('INSPECTION_REASONS');
    const parsed = items.map(parseInspectionReasonMetadata);
    violationOptions.value = parsed;
    if (parsed.length > 0 && !selectedReasonId.value) {
      const firstPrimary = parsed.find((item) => !isNonCoopReason(item)) || parsed[0];
      if (firstPrimary) {
        selectViolation(firstPrimary);
      }
    }
  } finally {
    loadingReasons.value = false;
  }
}

// Form fields
const name = ref('');
const selectedUnion = ref('');
const selectedCoords = ref<[number, number]>([31.34437, 48.6866]);
const detectedNeighborhood = ref<string>('کیانپارس');
const detectedRegion = ref<string>('منطقه ۲');
const notes = ref('');

const regionOptions = [
  'منطقه ۱',
  'منطقه ۲',
  'منطقه ۳',
  'منطقه ۴',
  'منطقه ۵',
  'منطقه ۶',
  'منطقه ۷',
  'منطقه ۸',
];

const availableNeighborhoods = computed(() => {
  if (!detectedRegion.value) return ahvazNeighborhoods;
  const filtered = ahvazNeighborhoods.filter((n) => n.region === detectedRegion.value);
  return filtered.length > 0 ? filtered : ahvazNeighborhoods;
});

const manualFullAddress = ref('اهواز، منطقه ۲، کیانپارس، محور تجاری خیابان وهابی و چمران');
const isAddressManuallyEdited = ref(false);

watch([detectedNeighborhood, detectedRegion], ([newNeigh, newReg]) => {
  if (!isAddressManuallyEdited.value) {
    manualFullAddress.value = computeFullAddress(newNeigh, newReg);
  }
});

function handleRegionChange(newReg: string): void {
  detectedRegion.value = newReg;
  const firstInRegion = ahvazNeighborhoods.find((n) => n.region === newReg);
  if (firstInRegion) {
    detectedNeighborhood.value = firstInRegion.name;
    selectedCoords.value = [firstInRegion.center[0], firstInRegion.center[1]];
  }
}

function handleNeighborhoodChange(newNeigh: string): void {
  detectedNeighborhood.value = newNeigh;
  const match = ahvazNeighborhoods.find((n) => n.name === newNeigh);
  if (match) {
    if (match.region && match.region !== detectedRegion.value) {
      detectedRegion.value = match.region;
    }
    selectedCoords.value = [match.center[0], match.center[1]];
  }
}

// مشخصات متصدی (طبق گام ۱ سند نیازمندی‌ها)
const firstName = ref('');
const lastName = ref('');
const nationalId = ref('');
const mobile = ref('');
const birthDate = ref('');
const violation = ref('');
const hasLicense = ref(false);
const hasNonCooperation = ref(false);
const hasNoSignboard = ref(false);
const isWarningExpired = ref(false);

const autoDetectedNoSign = computed(() =>
  containsNoSignPhrase(name.value, unitsStore.fuzzyRiskSettings),
);
const effectiveNoSign = computed(() => hasNoSignboard.value || autoDetectedNoSign.value);
const liveRiskEvaluation = computed(() => {
  const settings = unitsStore.fuzzyRiskSettings;
  if (!settings) return null;
  return evaluateFuzzyRisk(
    {
      noLicense: !hasLicense.value,
      hasNonCooperation: hasNonCooperation.value,
      hasNoSignboard: effectiveNoSign.value,
      isWarningExpired: isWarningExpired.value,
    },
    settings,
  );
});

const isSubmitting = ref(false);
const isCapturingGps = ref(false);
const locationPickerRef = ref<InstanceType<typeof NeshanLocationPickerMap> | null>(null);

function captureCurrentLocationForShop(): void {
  if (isCapturingGps.value) return;
  isCapturingGps.value = true;

  requestCurrentBrowserPosition({
    onSuccess: (pos) => {
      isCapturingGps.value = false;
      selectedCoords.value = [pos.latitude, pos.longitude];

      const geo = findNeighborhoodByCoords(pos.latitude, pos.longitude);
      if (geo) {
        detectedNeighborhood.value = geo.name;
        detectedRegion.value = geo.region;
        manualFullAddress.value = computeFullAddress(geo.name, geo.region);
        isAddressManuallyEdited.value = false;
      } else {
        manualFullAddress.value = computeFullAddress(detectedNeighborhood.value, detectedRegion.value);
      }

      // Fly map smoothly to captured coordinates, move pin, and trigger Neshan reverse geocoding
      locationPickerRef.value?.setLocationFromGps(pos.latitude, pos.longitude);

      if (sessionStore.session?.role === 'inspector') {
        optionalInspectorLocationSync.reportCapturedLocation(pos.latitude, pos.longitude);
      }

      $q.notify({
        type: 'positive',
        message: 'موقعیت فعلی شما با موفقیت به عنوان مختصات واحد صنفی ثبت گردید.',
        ...(pos.accuracy > 0 ? { caption: `دقت تقریبی GPS: ${fa(pos.accuracy)} متر` } : {}),
        position: 'top',
        timeout: 3000,
      });
    },
    onError: (err) => {
      isCapturingGps.value = false;
      $q.notify({
        type: err.code === 'permission_denied' || err.code === 'insecure_context' ? 'warning' : 'negative',
        message: err.message,
        ...(err.caption ? { caption: err.caption } : {}),
        position: 'top',
        timeout: 5500,
      });
    },
  });
}

function handlePickerGpsCaptured(coords: [number, number]): void {
  if (sessionStore.session?.role === 'inspector') {
    optionalInspectorLocationSync.reportCapturedLocation(coords[0], coords[1]);
  }
}

function selectViolation(opt: InspectionReasonMetadata): void {
  if (isNonCoopReason(opt)) {
    const nextNonCoop = !hasNonCooperation.value;
    if (!nextNonCoop && !selectedPrimaryReasonId.value) {
      // اگر هیچ دلیل اصلی انتخاب نشده، امکان غیرفعال کردن تنها گزینه وجود ندارد
      return;
    }
    hasNonCooperation.value = nextNonCoop;
    const primaryOpt = violationOptions.value.find((item) => item.id === selectedPrimaryReasonId.value);
    if (primaryOpt) {
      selectedReasonId.value = primaryOpt.id;
      violation.value = nextNonCoop ? `${primaryOpt.title} + ${opt.shortTitle}` : primaryOpt.title;
    } else if (nextNonCoop) {
      selectedReasonId.value = opt.id;
      violation.value = opt.title;
    }
    return;
  }

  selectedPrimaryReasonId.value = opt.id;
  selectedReasonId.value = opt.id;
  violation.value = hasNonCooperation.value ? `${opt.title} + عدم همکاری با بازرس` : opt.title;
  hasLicense.value = !opt.defaultNoLicense;
  if (opt.defaultNoSign) {
    hasNoSignboard.value = true;
  }
}

// استخراج آدرس متنی دقیق و کامل از لوکیشن انتخاب‌شده روی نقشه
function computeFullAddress(neighName: string, reg: string): string {
  const nObj = ahvazNeighborhoods.find((n) => n.name === neighName);
  let streetDetail = '';
  if (nObj?.description) {
    const parts = nObj.description.split('،');
    streetDetail = parts[1]?.trim() || parts[0]?.trim() || '';
  }
  const streetStr = streetDetail ? `، ${streetDetail}` : '، خیابان اصلی';
  return `اهواز، ${reg}، ${neighName}${streetStr}`;
}

const fullGeneratedAddress = computed(() => {
  return manualFullAddress.value.trim() || computeFullAddress(detectedNeighborhood.value, detectedRegion.value);
});

function handleLocationSelected(info: {
  latLng: [number, number];
  neighborhood?: string | undefined;
  region?: string | undefined;
  formattedAddress?: string | undefined;
}): void {
  selectedCoords.value = info.latLng;
  if (info.region) {
    detectedRegion.value = info.region;
  }
  if (info.neighborhood) {
    detectedNeighborhood.value = info.neighborhood;
  }
  if (info.formattedAddress) {
    manualFullAddress.value = info.formattedAddress;
    isAddressManuallyEdited.value = false;
  } else if (!isAddressManuallyEdited.value) {
    manualFullAddress.value = computeFullAddress(detectedNeighborhood.value, detectedRegion.value);
  }
}

async function submitInspection(): Promise<void> {
  const businessName = name.value.trim();
  if (!businessName) {
    $q.notify({
      type: 'warning',
      message: 'لطفاً نام واحد صنفی را وارد نمایید.',
      position: 'top',
    });
    return;
  }

  if (!selectedUnion.value.trim()) {
    $q.notify({
      type: 'warning',
      message: 'لطفاً رسته صنفی و اتحادیه مربوطه را انتخاب نمایید.',
      position: 'top',
    });
    return;
  }

  if (!firstName.value.trim() || !lastName.value.trim()) {
    $q.notify({
      type: 'warning',
      message: 'نام و نام خانوادگی متصدی الزامی است.',
      position: 'top',
    });
    return;
  }

  const cleanNationalId = nationalId.value.trim();
  if (cleanNationalId && !isValidIranianNationalCode(cleanNationalId)) {
    $q.notify({
      type: 'warning',
      message: 'کد ملی متصدی ۱۰ رقمی معتبر نیست (کنترل رقم اعتبارسنجی ثبت احوال).',
      position: 'top',
    });
    return;
  }

  const cleanMobile = mobile.value.trim();
  if (!cleanMobile || cleanMobile.length !== 11 || !cleanMobile.startsWith('09') || !/^\d{11}$/.test(cleanMobile)) {
    $q.notify({
      type: 'warning',
      message: 'شماره تلفن همراه متصدی باید ۱۱ رقم با پیش‌شماره ۰۹ باشد.',
      position: 'top',
    });
    return;
  }

  isSubmitting.value = true;
  try {
    const inspectorName = sessionStore.session?.name || 'بازرس میدانی';
    const sessionUserId = sessionStore.session?.userId;
    const sessionBaseProfileId = sessionStore.session?.baseProfileId;
    const inspectorProfileId = sessionBaseProfileId || sessionUserId;
    const warningNo = `WARN-${Date.now().toString().slice(-4)}`;

    const matchingUnion = unionsStore.unions.find(
      (u) => u.name === selectedUnion.value,
    );
    const resolvedUnionId = matchingUnion?.id || unionsStore.unions[0]?.id;
    const matchingNeigh = ahvazNeighborhoods.find((n) => n.name === detectedNeighborhood.value);
    const resolvedNeighId = matchingNeigh?.constantId;

    const userRole = sessionStore.session?.role;
    const isUnionInspector = userRole === 'inspector';
    const isRoomInspector = userRole === 'roomInspector';

    if (isUnionInspector || isRoomInspector) {
      const toNormalizedJalali = (raw?: string | null): string => {
        if (!raw) return '';
        const norm = normalizeDigits(raw).trim();
        const match = norm.match(/(\d{4})[/-](\d{1,2})[/-](\d{1,2})/);
        if (!match) return '';
        return `${match[1]}/${match[2]!.padStart(2, '0')}/${match[3]!.padStart(2, '0')}`;
      };

      const todayPersian = toNormalizedJalali(
        new Intl.DateTimeFormat('fa-IR', {
          year: 'numeric',
          month: '2-digit',
          day: '2-digit',
        }).format(new Date()),
      );

      const extractMissionDateRange = (
        m: (typeof unitsStore.missions)[number],
      ): { start: string; end: string } => {
        let start = toNormalizedJalali(m.startDate || m.date);
        let end = toNormalizedJalali(m.endDate || m.startDate || m.date);

        if ((!start || !end) && m.notes) {
          const normNotes = normalizeDigits(m.notes);
          const rangeMatch = normNotes.match(
            /بازه[:\s]*(\d{4}[/-]\d{1,2}[/-]\d{1,2})\s*تا\s*(\d{4}[/-]\d{1,2}[/-]\d{1,2})/,
          );
          if (rangeMatch) {
            start = start || toNormalizedJalali(rangeMatch[1]);
            end = end || toNormalizedJalali(rangeMatch[2]);
          }
        }

        if (!start) {
          start = toNormalizedJalali(m.date);
        }
        if (!end) {
          end = start;
        }
        return { start, end };
      };

      const normalizePersian = (val?: string | null): string => {
        if (!val) return '';
        return cleanPersianText(normalizeDigits(val))
          .replace(/[\u200c\u200b\s]+/g, ' ')
          .trim()
          .toLowerCase();
      };

      const curRegNorm = normalizePersian(detectedRegion.value);
      const curNeighNorm = normalizePersian(detectedNeighborhood.value);

      const matchingMission = unitsStore.missions.find((m) => {
        // Check inspector ownership if profile id or user id is available
        if (m.inspectorBaseProfileId) {
          const mProfileId = m.inspectorBaseProfileId.toLowerCase();
          const matchesProfile = sessionBaseProfileId && mProfileId === sessionBaseProfileId.toLowerCase();
          const matchesUser = sessionUserId && mProfileId === sessionUserId.toLowerCase();
          if (!matchesProfile && !matchesUser && (sessionBaseProfileId || sessionUserId)) {
            return false;
          }
        }

        const { start, end } = extractMissionDateRange(m);
        if (start && todayPersian) {
          if (todayPersian < start || (end && todayPersian > end)) {
            return false;
          }
        }

        const explicitNeighMatched =
          Boolean(
            resolvedNeighId &&
              m.allowedNeighborhoodIds &&
              m.allowedNeighborhoodIds.includes(resolvedNeighId),
          ) ||
          Boolean(
            m.allowedNeighborhoodNames &&
              m.allowedNeighborhoodNames.some((n) => {
                const nNorm = normalizePersian(n).replace(/\([^)]*\)/g, '').trim();
                const cNorm = curNeighNorm.replace(/\([^)]*\)/g, '').trim();
                return Boolean(nNorm && cNorm && (nNorm.includes(cNorm) || cNorm.includes(nNorm)));
              }),
          );

        const regionMatches =
          !m.region ||
          normalizePersian(m.region).includes(curRegNorm) ||
          curRegNorm.includes(normalizePersian(m.region));

        const fallbackNeighMatches =
          (m.neighborhoodName &&
            (normalizePersian(m.neighborhoodName).includes(curNeighNorm) ||
              curNeighNorm.includes(normalizePersian(m.neighborhoodName)))) ||
          (!m.allowedNeighborhoodIds?.length && !m.allowedNeighborhoodNames?.length && regionMatches);

        return explicitNeighMatched || (regionMatches && fallbackNeighMatches);
      });

      if (!matchingMission) {
        $q.notify({
          type: 'negative',
          message: `شما در تاریخ امروز (${todayPersian}) مأموریت فعال تأییدشده‌ای برای «${detectedRegion.value} - محله ${detectedNeighborhood.value}» ندارید. بازرسان صرفاً در بازه تاریخ اجرا تا تاریخ پایان مأموریت تخصیص‌یافته مجاز به ثبت سرکشی می‌باشند.`,
          position: 'top',
          timeout: 5500,
        });
        return;
      }
    }

    const finalAddress = manualFullAddress.value.trim() || fullGeneratedAddress.value;

    if (resolvedUnionId) {
      const createdMission = await unitsStore.registerFieldInspectionAsync({
        name: businessName,
        hasSign: !effectiveNoSign.value,
        operatorFirstName: firstName.value.trim(),
        operatorLastName: lastName.value.trim(),
        nationalId: cleanNationalId,
        mobile: cleanMobile,
        unionId: resolvedUnionId,
        union: selectedUnion.value,
        region: detectedRegion.value,
        address: finalAddress,
        violation: violation.value,
        warningNo,
        nonCooperation: hasNonCooperation.value,
        hasLicense: hasLicense.value,
        hasNoSignboard: effectiveNoSign.value,
        isWarningExpired: isWarningExpired.value,
        inspectionReasonConstantId: selectedReasonId.value || undefined,
        notes: notes.value.trim() || undefined,
        inspector: inspectorName,
        inspectorBaseProfileId: inspectorProfileId,
        latitude: selectedCoords.value[0],
        longitude: selectedCoords.value[1],
        neighborhoodConstantId: resolvedNeighId,
      });

      if (createdMission.smsSent) {
        $q.notify({
          type: 'info',
          message: 'پیامک ابلاغ سرکشی به شماره همراه متصدی ارسال شد.',
          ...(createdMission.smsStatusMessage ? { caption: createdMission.smsStatusMessage } : {}),
          position: 'top',
          timeout: 4500,
        });
      } else if (createdMission.smsStatusMessage) {
        $q.notify({
          type: 'warning',
          message: 'ثبت انجام شد اما پیامک ارسال نشد.',
          caption: createdMission.smsStatusMessage,
          position: 'top',
          timeout: 5000,
        });
      }
    } else {
      unitsStore.registerFieldInspection({
        name: businessName,
        hasSign: !effectiveNoSign.value,
        operator: `${firstName.value.trim()} ${lastName.value.trim()}`,
        nationalId: cleanNationalId,
        mobile: cleanMobile,
        union: selectedUnion.value,
        region: detectedRegion.value,
        address: finalAddress,
        violation: violation.value,
        warningNo,
        nonCooperation: hasNonCooperation.value,
        hasLicense: hasLicense.value,
        isWarningExpired: isWarningExpired.value,
        inspectionReasonConstantId: selectedReasonId.value || undefined,
        notes: notes.value.trim() || undefined,
        inspector: inspectorName,
        x: selectedCoords.value[0],
        y: selectedCoords.value[1],
      });
    }

    $q.notify({
      type: 'positive',
      message: `سرکشی میدانی واحد «${businessName}» با موفقیت ثبت شد و برگ اخطار بدوی ۷۲ ساعته صادر گردید.`,
      caption: `شماره اخطار: ${warningNo}`,
      position: 'top',
      timeout: 4000,
    });

    const nextRoute =
      sessionStore.session?.role === 'inspector'
        ? '/missions/inspections'
        : '/missions/inspections/warnings';
    void router.push(nextRoute);
  } catch (error: unknown) {
    const errorMessage =
      error instanceof Error
        ? error.message
        : 'خطا در ثبت سرکشی. لطفاً اطلاعات را مجدداً بررسی فرمایید.';
    $q.notify({
      type: 'negative',
      message: errorMessage,
      position: 'top',
    });
  } finally {
    isSubmitting.value = false;
  }
}
</script>

<template>
  <div class="registration-page-container" data-testid="register-field-inspection-page">
    <!-- Header -->
    <div class="reg-header">
      <div class="title-wrap">
        <h1 class="reg-title">ثبت سرکشی و بازرسی میدانی جدید</h1>
      </div>
    </div>

    <!-- Registration Form Grid -->
    <form class="reg-form" @submit.prevent="submitInspection">
      <div class="form-columns-grid">
        <!-- Right Column: Business & Operator Info -->
        <div class="form-column">
          <!-- Section 1: Business Identity & Reason -->
          <div class="form-section-card">
            <h2 class="section-title">
              <Building2 class="icon-sm text-primary" />
              <span>مشخصات واحد صنفی و علت بازرسی</span>
            </h2>

            <div class="fields-group">
              <!-- علت بازرسی -->
              <div class="field-item">
                <label class="field-label required">
                  علت بازرسی
                </label>
                <div v-if="loadingReasons" class="reasons-loading">
                  در حال بارگذاری علل بازرسی از سامانه ثوابت...
                </div>
                <div v-else class="violation-choices-grid">
                  <div
                    v-for="opt in violationOptions"
                    :key="opt.id"
                    :class="['violation-choice-card', isReasonSelected(opt) ? 'is-selected' : '']"
                    @click="selectViolation(opt)"
                    data-testid="violation-choice-card"
                  >
                    <div class="choice-top">
                      <span class="custom-radio-dot" :class="{ 'is-checked': isReasonSelected(opt) }"></span>
                      <span
                        class="choice-law-pill"
                        :class="{
                          'pill-red': opt.constantValue.startsWith('REASON_ARTICLE_27'),
                          'pill-amber': opt.constantValue.startsWith('REASON_ARTICLE_28'),
                          'pill-rose': opt.constantValue === 'REASON_NON_COOPERATION',
                        }"
                      >
                        {{ opt.shortTitle }}
                      </span>
                    </div>
                    <div class="choice-content">
                      <h4 class="choice-heading">{{ opt.title }}</h4>
                    </div>
                  </div>
                </div>
              </div>

              <!-- انتخاب اتحادیه با دراپ‌داون مدرن سفارشی -->
              <div class="field-item">
                <label class="field-label required">رسته صنفی و اتحادیه مربوطه</label>
                <div ref="unionDropdownRef" class="custom-combobox-wrap" data-testid="reg-union-combobox">
                  <div
                    class="combobox-trigger"
                    @click="toggleUnionDropdown"
                    :class="{ 'is-open': isUnionDropdownOpen }"
                    role="combobox"
                    aria-haspopup="listbox"
                    :aria-expanded="isUnionDropdownOpen"
                  >
                    <Building2 class="icon-xs text-muted combobox-icon" />
                    <input
                      v-model="selectedUnion"
                      type="text"
                      class="combobox-input"
                      placeholder="انتخاب رسته صنفی و اتحادیه..."
                      readonly
                      data-testid="reg-union-input"
                    />
                    <ChevronDown class="icon-xs text-muted trigger-chevron" :class="{ 'is-rotated': isUnionDropdownOpen }" />
                  </div>

                  <!-- Floating Dropdown Menu -->
                  <div v-if="isUnionDropdownOpen" class="combobox-dropdown" role="listbox">
                    <div class="dropdown-search-wrap">
                      <Search class="icon-xs text-muted" />
                      <input
                        ref="unionSearchInputRef"
                        v-model="unionSearch"
                        type="text"
                        placeholder="جستجوی اتحادیه صنفی..."
                        class="dropdown-search-input"
                        @click.stop
                      />
                    </div>

                    <div class="dropdown-options-list">
                      <div
                        v-for="uName in filteredUnions"
                        :key="uName"
                        class="dropdown-option-item"
                        :class="{ 'is-selected': selectedUnion === uName }"
                        @click="selectUnion(uName)"
                        role="option"
                        :aria-selected="selectedUnion === uName"
                      >
                        <span class="option-name">{{ uName }}</span>
                        <Check v-if="selectedUnion === uName" class="icon-xs text-primary" />
                      </div>
                      <div v-if="filteredUnions.length === 0" class="dropdown-empty">
                        اتحادیه‌ای با این عنوان یافت نشد.
                      </div>
                    </div>
                  </div>
                </div>
              </div>

              <!-- نام واحد صنفی -->
              <div class="field-item">
                <label class="field-label required" for="reg-business-name">نام واحد صنفی</label>
                <input
                  id="reg-business-name"
                  v-model="name"
                  type="text"
                  class="custom-input"
                  data-testid="reg-business-name-input"
                  required
                />
              </div>

              <!-- شاخص‌های ارزیابی ریسک فازی (SRS §4.2) -->
              <fieldset class="risk-fieldset" data-testid="reg-fuzzy-risk-fieldset">
                <legend class="risk-legend">شاخص‌های ارزیابی ریسک فازی و وضعیت تخلف</legend>

                <div class="risk-toggles-grid">
                  <label class="risk-check-label" for="reg-has-license">
                    <input
                      id="reg-has-license"
                      v-model="hasLicense"
                      type="checkbox"
                      data-testid="reg-has-license-checkbox"
                    />
                    <span>دارای پروانه کسب معتبر است</span>
                  </label>

                  <label class="risk-check-label" for="reg-non-coop">
                    <input
                      id="reg-non-coop"
                      v-model="hasNonCooperation"
                      type="checkbox"
                      data-testid="reg-non-coop-checkbox"
                    />
                    <span>عدم همکاری / ممانعت از بازرسی</span>
                  </label>

                  <label class="risk-check-label" for="reg-no-sign">
                    <input
                      id="reg-no-sign"
                      v-model="hasNoSignboard"
                      type="checkbox"
                      data-testid="reg-no-sign-checkbox"
                    />
                    <span>
                      واحد فاقد تابلو است
                      <em v-if="autoDetectedNoSign" class="auto-detected-tag">(تشخیص خودکار از نام واحد)</em>
                    </span>
                  </label>

                  <label class="risk-check-label" for="reg-warning-expired">
                    <input
                      id="reg-warning-expired"
                      v-model="isWarningExpired"
                      type="checkbox"
                      data-testid="reg-warning-expired-checkbox"
                    />
                    <span>سابقه انقضای مهلت اخطار</span>
                  </label>
                </div>

                <div
                  v-if="liveRiskEvaluation"
                  class="risk-preview-box"
                  role="status"
                  aria-live="polite"
                  data-testid="reg-risk-preview"
                >
                  <div class="risk-preview-header">
                    <span class="risk-preview-title">برآورد لحظه‌ای ریسک فازی:</span>
                    <RiskPill
                      :level="liveRiskEvaluation.level"
                      :score="liveRiskEvaluation.score"
                      :label="liveRiskEvaluation.levelTitlePersian"
                    />
                  </div>
                  <p class="risk-preview-action">{{ liveRiskEvaluation.recommendedAction }}</p>
                  <div v-if="liveRiskEvaluation.triggeredRules.length > 0" class="risk-rules-list">
                    <span v-for="ruleTitle in liveRiskEvaluation.triggeredRules" :key="ruleTitle" class="risk-rule-chip">
                      {{ ruleTitle }}
                    </span>
                  </div>
                  <NonCoopBanner v-if="hasNonCooperation" />
                </div>
              </fieldset>
            </div>
          </div>

          <!-- Section 2: Operator Identity -->
          <div class="form-section-card">
            <h2 class="section-title">
              <User class="icon-sm text-primary" />
              <span>مشخصات متصدی واحد صنفی</span>
            </h2>

            <div class="fields-group">
              <div class="grid-2-cols">
                <div class="field-item">
                  <label for="reg-firstname" class="field-label required">نام متصدی</label>
                  <input
                    id="reg-firstname"
                    v-model="firstName"
                    type="text"
                    autocomplete="given-name"
                    enterkeyhint="next"
                    class="custom-input"
                    data-testid="reg-firstname-input"
                    required
                  />
                </div>
                <div class="field-item">
                  <label for="reg-lastname" class="field-label required">نام خانوادگی متصدی</label>
                  <input
                    id="reg-lastname"
                    v-model="lastName"
                    type="text"
                    autocomplete="family-name"
                    enterkeyhint="next"
                    class="custom-input"
                    data-testid="reg-lastname-input"
                    required
                  />
                </div>
              </div>

              <div class="grid-2-cols">
                <div class="field-item">
                  <label for="reg-nationalid" class="field-label">کد ملی (۱۰ رقم - اختیاری)</label>
                  <input
                    id="reg-nationalid"
                    v-model="nationalId"
                    type="text"
                    inputmode="numeric"
                    pattern="\d{10}"
                    dir="ltr"
                    maxlength="10"
                    autocorrect="off"
                    spellcheck="false"
                    enterkeyhint="next"
                    class="custom-input text-left"
                    data-testid="reg-nationalid-input"
                  />
                </div>
              </div>

              <div class="field-item">
                <label for="reg-mobile" class="field-label required">
                  شماره تلفن همراه
                </label>
                <input
                  id="reg-mobile"
                  v-model="mobile"
                  type="tel"
                  inputmode="tel"
                  autocomplete="tel"
                  dir="ltr"
                  maxlength="11"
                  enterkeyhint="next"
                  class="custom-input text-left"
                  data-testid="reg-mobile-input"
                  required
                />
              </div>
            </div>
          </div>
        </div>

        <!-- Left Column: Location & Ahvaz GIS Map -->
        <div class="form-column">
          <div class="form-section-card location-section">
            <h2 class="section-title">
              <MapPin class="icon-sm text-primary" />
              <span>موقعیت مکانی و آدرس واحد صنفی</span>
            </h2>

            <div class="fields-group">
              <!-- Interactive GIS Location Picker Map -->
              <div class="map-picker-wrap">
                <div class="picker-header-row">
                  <label class="field-label required">
                    تعیین موقعیت واحد صنفی
                  </label>
                  <button
                    type="button"
                    class="btn-capture-shop-gps"
                    :disabled="isCapturingGps"
                    data-testid="btn-capture-shop-gps"
                    @click="captureCurrentLocationForShop"
                  >
                    <Loader2 v-if="isCapturingGps" class="icon-xs spin" />
                    <Crosshair v-else class="icon-xs" />
                    <span>{{ isCapturingGps ? 'در حال ثبت موقعیت...' : 'ثبت موقعیت فعلی واحد (GPS)' }}</span>
                  </button>
                </div>
                <NeshanLocationPickerMap
                  ref="locationPickerRef"
                  :lat-lng="selectedCoords"
                  :show-top-gps-button="false"
                  @update:lat-lng="(coords) => (selectedCoords = coords)"
                  @location-selected="handleLocationSelected"
                  @gps-captured="handlePickerGpsCaptured"
                />
              </div>

              <!-- آدرس متنی کامل استخراج‌شده از روی نقشه برای چک کردن با امکان ویرایش دستی -->
              <div class="detected-address-card" data-testid="detected-address-card">
                <div class="address-header">
                  <div class="header-main">
                    <MapPin class="icon-sm text-primary" />
                    <span class="address-title">آدرس متنی کامل واحد صنفی:</span>
                  </div>
                  <span class="region-badge">{{ detectedRegion }}</span>
                </div>
                <div class="address-body">
                  <div class="address-tags-row">
                    <span class="address-sub-tag">محله: <strong>{{ detectedNeighborhood }}</strong></span>
                    <span class="address-sub-tag">منطقه شهرداری: <strong>{{ detectedRegion }}</strong></span>
                  </div>

                  <!-- کنترل‌های ویرایش دستی منطقه و محله -->
                  <div class="address-manual-edit-grid">
                    <div class="manual-edit-item">
                      <label class="manual-edit-label">ویرایش منطقه شهرداری:</label>
                      <AutoCompleteSelect
                        :model-value="detectedRegion"
                        :options="regionOptions"
                        test-id="edit-detected-region"
                        placeholder="جستجو و انتخاب منطقه..."
                        @update:model-value="(val) => val && handleRegionChange(String(val))"
                      />
                    </div>

                    <div class="manual-edit-item">
                      <label class="manual-edit-label">ویرایش محله:</label>
                      <AutoCompleteSelect
                        :model-value="detectedNeighborhood"
                        :options="availableNeighborhoods.map((n) => ({ label: `${n.name} (${n.region})`, value: n.name }))"
                        test-id="edit-detected-neighborhood"
                        placeholder="جستجو و انتخاب محله..."
                        @update:model-value="(val) => val && handleNeighborhoodChange(String(val))"
                      />
                    </div>
                  </div>

                  <!-- کنترل ویرایش متن آدرس -->
                  <div class="manual-address-text-wrap">
                    <label class="manual-edit-label">ویرایش متن آدرس (کوچه، پلاک، جزئیات):</label>
                    <textarea
                      v-model="manualFullAddress"
                      rows="2"
                      class="custom-textarea manual-address-textarea"
                      placeholder=""
                      data-testid="edit-detected-address-text"
                      @input="isAddressManuallyEdited = true"
                    ></textarea>
                  </div>
                </div>
              </div>

              <!-- کادر اختصاصی توضیحات (کاملاً مجزا از نقشه در div اختصاصی) -->
              <div class="field-item notes-field-wrap" data-testid="reg-notes-wrap">
                <label class="field-label">توضیحات</label>
                <textarea
                  v-model="notes"
                  rows="3"
                  class="custom-textarea"
                  data-testid="reg-notes-input"
                ></textarea>
              </div>
            </div>
          </div>
        </div>
      </div>

      <!-- Action Footer -->
      <div class="form-footer-actions">
        <button
          type="button"
          class="btn-cancel"
          @click="router.push('/missions/inspections')"
          data-testid="reg-cancel-btn"
        >
          انصراف
        </button>

        <button
          type="submit"
          :disabled="isSubmitting"
          class="btn-submit"
          data-testid="reg-submit-btn"
        >
          <Send class="icon-sm" />
          <span>{{ isSubmitting ? 'در حال ثبت...' : 'ثبت اخطاریه' }}</span>
        </button>
      </div>
    </form>
  </div>
</template>

<style scoped lang="scss">
.registration-page-container {
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
  max-width: 80rem;
  margin: 0 auto;
  width: 100%;
}

.reg-header {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
}

.title-wrap {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}

.reg-title {
  font-size: 1.45rem;
  font-weight: 800;
  color: var(--foreground);
  margin: 0;
}

.reg-form {
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
}

.form-columns-grid {
  display: grid;
  grid-template-columns: repeat(1, 1fr);
  gap: 1.5rem;

  @media (min-width: 1024px) {
    grid-template-columns: repeat(2, 1fr);
  }
}

.form-column {
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
}

.form-section-card {
  display: flex;
  flex-direction: column;
  gap: 1.25rem;
  padding: 1.5rem;
  border-radius: 1.25rem;
  border: 1px solid var(--border);
  background: var(--card);
  box-shadow: 0 4px 14px rgba(0, 0, 0, 0.04);
}

.section-title {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  font-size: 1.05rem;
  font-weight: 800;
  color: var(--foreground);
  margin: 0;
  padding-bottom: 0.75rem;
  border-bottom: 1px solid var(--border);
}

.fields-group {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.field-item {
  display: flex;
  flex-direction: column;
  gap: 0.45rem;
}

.field-label {
  font-size: 0.85rem;
  font-weight: 700;
  color: var(--foreground);

  &.required::after {
    content: ' *';
    color: #ef4444;
  }
}

/* Violation Choices (ماده ۲۷ یا ۲۸) */
.violation-choices-grid {
  display: grid;
  grid-template-columns: 1fr;
  gap: 0.65rem;
}

.violation-choice-card {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  padding: 0.75rem 1rem;
  border-radius: 0.85rem;
  border: 1.5px solid var(--border);
  background: var(--background);
  cursor: pointer;
  transition: all 0.2s ease;

  &:hover {
    border-color: var(--primary);
    background: rgba(37, 99, 235, 0.03);
  }

  &.is-selected {
    border-color: var(--primary);
    background: rgba(37, 99, 235, 0.06);
    box-shadow: 0 0 0 1px var(--primary);
  }

  .choice-top {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    flex-shrink: 0;
  }

  .custom-radio-dot {
    width: 1.1rem;
    height: 1.1rem;
    border-radius: 50%;
    border: 2px solid var(--border);
    position: relative;
    display: flex;
    align-items: center;
    justify-content: center;
    flex-shrink: 0;

    &.is-checked {
      border-color: var(--primary);

      &::after {
        content: '';
        width: 0.55rem;
        height: 0.55rem;
        border-radius: 50%;
        background: var(--primary);
      }
    }
  }

  .choice-law-pill {
    font-size: 0.725rem;
    font-weight: 800;
    padding: 0.15rem 0.5rem;
    border-radius: 0.4rem;

    &.pill-red {
      background: rgba(239, 68, 68, 0.12);
      color: #dc2626;
      border: 1px solid rgba(239, 68, 68, 0.25);
    }

    &.pill-amber {
      background: rgba(245, 158, 11, 0.12);
      color: #d97706;
      border: 1px solid rgba(245, 158, 11, 0.25);
    }

    &.pill-rose {
      background: rgba(225, 29, 72, 0.12);
      color: #e11d48;
      border: 1px solid rgba(225, 29, 72, 0.25);
    }
  }

  .choice-content {
    display: flex;
    align-items: center;
  }

  .choice-heading {
    font-size: 0.85rem;
    font-weight: 700;
    color: var(--foreground);
    margin: 0;
  }
}

/* Custom Combobox Dropdown */
.custom-combobox-wrap {
  position: relative;
  width: 100%;
}

.combobox-trigger {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.5rem;
  width: 100%;
  height: 2.65rem;
  padding: 0 0.85rem;
  border-radius: 0.7rem;
  border: 1px solid var(--border);
  background: var(--background);
  color: var(--foreground);
  font-size: 0.85rem;
  cursor: pointer;
  text-align: right;
  transition: all 0.2s ease;

  &:hover {
    border-color: var(--primary);
  }

  &.is-open {
    border-color: var(--primary);
    box-shadow: 0 0 0 3px rgba(37, 99, 235, 0.15);
  }

  .combobox-icon {
    flex-shrink: 0;
  }

  .combobox-input {
    flex: 1;
    min-width: 0;
    border: none;
    outline: none;
    background: transparent;
    color: var(--foreground);
    font-size: 0.85rem;
    font-weight: 600;
    cursor: pointer;
    text-align: right;
    padding: 0;

    &::placeholder {
      color: var(--muted-foreground);
      font-weight: 400;
    }
  }

  .trigger-chevron {
    transition: transform 0.2s ease;
    flex-shrink: 0;

    &.is-rotated {
      transform: rotate(180deg);
    }
  }
}

.combobox-dropdown {
  position: absolute;
  top: calc(100% + 4px);
  right: 0;
  left: 0;
  z-index: 60;
  background: var(--card);
  border: 1px solid var(--border);
  border-radius: 0.85rem;
  box-shadow: 0 10px 25px -5px rgba(0, 0, 0, 0.15), 0 4px 6px -2px rgba(0, 0, 0, 0.05);
  padding: 0.5rem;
  display: flex;
  flex-direction: column;
  gap: 0.35rem;

  .dropdown-search-wrap {
    display: flex;
    align-items: center;
    gap: 0.45rem;
    padding: 0.4rem 0.65rem;
    background: var(--background);
    border: 1px solid var(--border);
    border-radius: 0.5rem;

    .dropdown-search-input {
      border: none;
      background: transparent;
      color: var(--foreground);
      font-size: 0.8rem;
      width: 100%;
      outline: none;
    }
  }

  .dropdown-options-list {
    max-height: 220px;
    overflow-y: auto;
    display: flex;
    flex-direction: column;
    gap: 0.15rem;

    /* Custom scrollbar */
    &::-webkit-scrollbar {
      width: 5px;
    }
    &::-webkit-scrollbar-thumb {
      background: var(--border);
      border-radius: 4px;
    }
  }

  .dropdown-option-item {
    display: flex;
    align-items: center;
    justify-content: space-between;
    padding: 0.55rem 0.65rem;
    border-radius: 0.5rem;
    cursor: pointer;
    font-size: 0.825rem;
    font-weight: 500;
    color: var(--foreground);
    transition: background-color 0.15s ease;

    &:hover {
      background-color: var(--muted);
    }

    &.is-selected {
      background-color: rgba(37, 99, 235, 0.08);
      font-weight: 700;
      color: var(--primary);
    }
  }

  .dropdown-empty {
    padding: 0.75rem;
    text-align: center;
    color: var(--muted-foreground);
    font-size: 0.8rem;
  }
}

.custom-input {
  width: 100%;
  height: 2.65rem;
  border-radius: 0.7rem;
  border: 1px solid var(--border);
  background: var(--background);
  color: var(--foreground);
  padding: 0 0.85rem;
  font-size: 0.85rem;
  outline: none;
  transition: all 0.2s ease;

  &:focus {
    border-color: var(--primary);
    box-shadow: 0 0 0 3px rgba(37, 99, 235, 0.15);
  }
}

.date-picker-wrap {
  position: relative;
  display: flex;
  align-items: center;
  width: 100%;
}

.date-input {
  direction: ltr !important;
  text-align: left !important;
  padding-left: 0.85rem !important;
  padding-right: 2.75rem !important;
}

.calendar-trigger-btn {
  position: absolute;
  right: 0.35rem !important;
  left: auto !important;
  display: flex;
  align-items: center;
  justify-content: center;
  width: 2rem;
  height: 2rem;
  background-color: var(--secondary, #f1f5f9);
  border: 1px solid var(--border, #cbd5e1);
  border-radius: 0.5rem;
  color: var(--primary, #2563eb);
  cursor: pointer;
  z-index: 2;
  transition: all 0.2s ease;

  &:hover {
    background-color: var(--primary, #2563eb);
    color: #ffffff;
  }
}

.custom-textarea {
  width: 100%;
  border-radius: 0.7rem;
  border: 1px solid var(--border);
  background: var(--background);
  color: var(--foreground);
  padding: 0.65rem 0.85rem;
  font-size: 0.85rem;
  font-family: inherit;
  outline: none;
  resize: vertical;
  min-height: 4.5rem;
  transition: all 0.2s ease;

  &:focus {
    border-color: var(--primary);
    box-shadow: 0 0 0 3px rgba(37, 99, 235, 0.15);
  }
}

.grid-2-cols {
  display: grid;
  grid-template-columns: repeat(1, 1fr);
  gap: 0.75rem;

  @media (min-width: 640px) {
    grid-template-columns: repeat(2, 1fr);
  }
}

.map-picker-wrap {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
}

.picker-header-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 0.5rem;
}

.btn-capture-shop-gps {
  display: inline-flex;
  align-items: center;
  gap: 0.45rem;
  padding: 0.35rem 0.75rem;
  font-size: 0.78rem;
  font-weight: 700;
  border-radius: 0.5rem;
  border: 1px solid rgba(37, 99, 235, 0.3);
  background: rgba(37, 99, 235, 0.08);
  color: #2563eb;
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover:not(:disabled) {
    background: #2563eb;
    color: #ffffff;
    box-shadow: 0 2px 8px rgba(37, 99, 235, 0.3);
  }

  &:disabled {
    opacity: 0.6;
    cursor: not-allowed;
  }
}

/* Detected Address Card Under Map */
.detected-address-card {
  display: flex;
  flex-direction: column;
  gap: 0.65rem;
  padding: 0.95rem 1.15rem;
  border-radius: 1rem;
  background: var(--muted);
  border: 1.5px solid var(--border);
  box-shadow: 0 2px 8px rgba(0, 0, 0, 0.03);

  .address-header {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 0.5rem;
    flex-wrap: wrap;

    .header-main {
      display: flex;
      align-items: center;
      gap: 0.4rem;
    }

    .address-title {
      font-size: 0.825rem;
      font-weight: 700;
      color: var(--foreground);
    }

    .region-badge {
      font-size: 0.725rem;
      font-weight: 800;
      padding: 0.2rem 0.65rem;
      border-radius: 9999px;
      background: rgba(37, 99, 235, 0.1);
      color: var(--primary);
      border: 1px solid rgba(37, 99, 235, 0.2);
    }
  }

  .address-body {
    display: flex;
    flex-direction: column;
    gap: 0.45rem;
  }

  .address-tags-row {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    flex-wrap: wrap;

    .address-sub-tag {
      font-size: 0.75rem;
      color: var(--muted-foreground);
      background: var(--card);
      padding: 0.15rem 0.5rem;
      border-radius: 0.4rem;
      border: 1px solid var(--border);

      strong {
        color: var(--foreground);
      }
    }
  }

  .address-full-text {
    font-size: 0.9rem;
    font-weight: 700;
    color: var(--foreground);
    line-height: 1.55;
    margin: 0;
    padding: 0.5rem 0.75rem;
    background: var(--card);
    border-radius: 0.6rem;
    border: 1px solid var(--border);
  }

  .address-manual-edit-grid {
    display: grid;
    grid-template-columns: repeat(1, 1fr);
    gap: 0.6rem;
    margin-top: 0.35rem;

    @media (min-width: 640px) {
      grid-template-columns: repeat(2, 1fr);
    }

    .manual-edit-item {
      display: flex;
      flex-direction: column;
      gap: 0.25rem;

      .manual-edit-label {
        font-size: 0.75rem;
        font-weight: 600;
        color: var(--muted-foreground);
      }

      .manual-edit-select {
        width: 100%;
        padding: 0.45rem 0.65rem;
        border-radius: 0.55rem;
        border: 1px solid var(--border);
        background: var(--card);
        color: var(--foreground);
        font-size: 0.825rem;
        font-weight: 600;
        outline: none;
        cursor: pointer;

        &:focus {
          border-color: var(--primary);
          box-shadow: 0 0 0 2px rgba(37, 99, 235, 0.15);
        }
      }
    }
  }

  .manual-address-text-wrap {
    display: flex;
    flex-direction: column;
    gap: 0.25rem;
    margin-top: 0.35rem;

    .manual-edit-label {
      font-size: 0.75rem;
      font-weight: 600;
      color: var(--muted-foreground);
    }

    .manual-address-textarea {
      font-size: 0.85rem;
      font-weight: 600;
      color: var(--foreground);
      line-height: 1.5;
      padding: 0.5rem 0.75rem;
      background: var(--card);
      border-radius: 0.6rem;
      border: 1px solid var(--border);
      min-height: 3.5rem;
    }
  }
}

.notes-field-wrap {
  margin-top: 0.25rem;
}

.form-footer-actions {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 1rem;
  padding: 1.25rem;
  border-radius: 1.25rem;
  background: var(--card);
  border: 1px solid var(--border);

  button {
    display: inline-flex;
    align-items: center;
    gap: 0.5rem;
    padding: 0.75rem 1.5rem;
    border-radius: 0.75rem;
    font-size: 0.95rem;
    font-weight: 700;
    cursor: pointer;
    transition: all 0.2s ease;
  }
}

.btn-cancel {
  background: var(--muted);
  border: 1px solid var(--border);
  color: var(--foreground);

  &:hover {
    background: rgba(0, 0, 0, 0.05);
  }
}

.btn-submit {
  background: #2563eb;
  border: none;
  color: #ffffff;
  box-shadow: 0 4px 14px rgba(37, 99, 235, 0.3);

  &:hover {
    background: #1d4ed8;
  }

  &:disabled {
    opacity: 0.6;
    cursor: not-allowed;
  }
}

.icon-sm {
  width: 1.15rem;
  height: 1.15rem;
}

.icon-xs {
  width: 0.95rem;
  height: 0.95rem;
}

.text-muted {
  color: var(--muted-foreground);
}

.text-left {
  text-align: left;
}

.reasons-loading {
  font-size: 0.85rem;
  color: var(--muted-foreground);
  padding: 0.5rem 0;
}

.risk-fieldset {
  border: 1px solid var(--border);
  border-radius: 0.9rem;
  padding: 1rem;
  display: flex;
  flex-direction: column;
  gap: 0.85rem;
  background: oklch(from var(--muted) l c h / 35%);
}

.risk-legend {
  padding-inline: 0.5rem;
  font-size: 0.875rem;
  font-weight: 700;
  color: var(--foreground);
}

.risk-toggles-grid {
  display: grid;
  grid-template-columns: repeat(1, minmax(0, 1fr));
  gap: 0.6rem;

  @media (min-width: 640px) {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

.risk-check-label {
  display: inline-flex;
  align-items: center;
  gap: 0.5rem;
  font-size: 0.825rem;
  font-weight: 500;
  color: var(--foreground);
  cursor: pointer;
}

.auto-detected-tag {
  font-style: normal;
  font-size: 0.725rem;
  color: var(--warning-foreground);
}

.risk-preview-box {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
  padding: 0.85rem;
  border-radius: 0.75rem;
  border: 1px solid var(--border);
  background: var(--card);
}

.risk-preview-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
}

.risk-preview-title {
  font-size: 0.8125rem;
  font-weight: 700;
  color: var(--foreground);
}

.risk-preview-action {
  margin: 0;
  font-size: 0.8125rem;
  color: var(--primary);
  font-weight: 600;
}

.risk-rules-list {
  display: flex;
  flex-wrap: wrap;
  gap: 0.35rem;
}

.risk-rule-chip {
  font-size: 0.72rem;
  padding: 0.125rem 0.5rem;
  border-radius: 9999px;
  background: var(--muted);
  color: var(--foreground);
}
</style>