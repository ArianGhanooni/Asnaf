<script setup lang="ts">
import { computed, ref } from 'vue';
import { useRouter } from 'vue-router';
import { useQuasar } from 'quasar';
import { useUnitsStore } from 'src/stores/units';
import { useSessionStore } from 'src/stores/session';
import { useConstantsStore } from 'src/stores/constants';
import { ahvazNeighborhoods } from 'src/utils/ahvazNeighborhoods';
import PageHeader from 'src/components/gov/PageHeader.vue';
import RegionalAssignmentForm from 'src/components/assignments/RegionalAssignmentForm.vue';
import NeshanRegionalMap from 'src/components/map/NeshanRegionalMap.vue';
import type { RegionalAssignmentInput } from 'src/types/asnaf';
import { fa } from 'src/utils/fa';
import { Navigation } from 'lucide-vue-next';

const router = useRouter();
const $q = useQuasar();
const unitsStore = useUnitsStore();
const sessionStore = useSessionStore();

const userName = computed(() => sessionStore.session?.name || 'مدیر سیستم');
const isSubmitting = ref(false);
const resetCounter = ref(0);

// Build neighborhood assignment map from real missions for the map component
// assignedNeighborhoodIds: set of neighborhood constant IDs with active assignments
const assignedNeighborhoodIds = computed<string[]>(() => {
  const ids = new Set<string>();
  unitsStore.missions.forEach((m) => {
    // If the mission has a neighborhood constant ID, mark it assigned
    if ((m as any).neighborhoodConstantId) {
      ids.add(String((m as any).neighborhoodConstantId));
    }
    if (m.allowedNeighborhoodIds && Array.isArray(m.allowedNeighborhoodIds)) {
      m.allowedNeighborhoodIds.forEach((nid) => ids.add(String(nid)));
    }
  });
  return Array.from(ids);
});

async function handleFormSubmit(payload: RegionalAssignmentInput): Promise<void> {
  if (isSubmitting.value) return;
  isSubmitting.value = true;
  try {
    const neighNames = payload.neighborhoods || [];
    const allSelectedNeighIds = (payload.neighborhoodConstantIds && payload.neighborhoodConstantIds.length > 0)
      ? payload.neighborhoodConstantIds
      : ahvazNeighborhoods.filter((n) => neighNames.includes(n.name)).map((n) => n.constantId);
    const primaryNeighId = payload.neighborhoodConstantId || allSelectedNeighIds[0] || '';

    const inspectorIds = (payload.inspectorBaseProfileIds && payload.inspectorBaseProfileIds.length > 0)
      ? payload.inspectorBaseProfileIds
      : (payload.inspectorBaseProfileId
        ? [payload.inspectorBaseProfileId]
        : (typeof payload.inspectorId === 'string' && payload.inspectorId.includes('-')
          ? [payload.inspectorId]
          : []));

    const inspectorPrimaryId = inspectorIds[0] || '';

    const startDate = payload.startDate || payload.date;
    const endDate = payload.endDate || startDate;
    const rangeTag = `[بازه: ${startDate} تا ${endDate}]`;
    const baseDesc = payload.notes || `تخصیص محلات (${neighNames.join('، ')}) به ${payload.inspectorName || 'بازرسان'}`;
    const regionsLabel = payload.regions && payload.regions.length > 0 ? payload.regions.join('، ') : 'اهواز';
    const missionTitle = `سرکشی منطقه‌ای (${regionsLabel} — ${fa(neighNames.length)} محله)`;

    if (primaryNeighId && inspectorPrimaryId) {
      await unitsStore.assignRegionalAsync({
        neighborhoodConstantId: primaryNeighId,
        neighborhoodConstantIds: allSelectedNeighIds.length > 0 ? allSelectedNeighIds : [primaryNeighId],
        inspectorBaseProfileId: inspectorPrimaryId,
        inspectorBaseProfileIds: inspectorIds,
        unionId: payload.unionId,
        missionDatePersian: startDate,
        missionEndDatePersian: endDate,
        title: missionTitle,
        desc: `${rangeTag} ${baseDesc}`,
      });
      await unitsStore.fetchMissions();
    } else {
      unitsStore.assignRegionalMission(payload, userName.value);
    }

    resetCounter.value += 1;

    const assignedNames = payload.inspectorNames && payload.inspectorNames.length > 0
      ? payload.inspectorNames.join(' و ')
      : (payload.inspectorName || 'بازرسان منتخب');

    $q.notify({
      type: 'positive',
      message: `حکم ماموریت منطقه‌ای برای ${assignedNames} با موفقیت ثبت/ادغام و ابلاغ شد.`,
      position: 'top',
      timeout: 3500,
      actions: [
        {
          label: 'مشاهده در نقشه',
          color: 'white',
          handler: () => {
            void router.push('/missions');
          },
        },
      ],
    });
  } catch (err: any) {
    $q.notify({
      type: 'negative',
      message: err?.message || 'خطا در ثبت تخصیص منطقه‌ای',
      position: 'top',
    });
  } finally {
    isSubmitting.value = false;
  }
}
</script>

<template>
  <div class="page-container" data-testid="regional-assignment-page">
    <PageHeader
      title="تخصیص سرکشی منطقه‌ای"
      subtitle="اعزام بازرسان اتاق اصناف و بازرسان اتحادیه جهت پایش میدانی و ثبت سرکشی جدید"
    />

    <!-- نقشه نشان (محله‌های آبی/سبز، بدون هیچ دایره واحد صنفی یا مامور) -->
    <div class="map-card" data-testid="regional-map-container">
      <div class="map-header">
        <Navigation class="w-4 h-4 icon-map" />
        <span class="map-title">نقشه محدوده مناطق و محلات اهواز</span>
        <span class="map-legend">
          <span class="legend-item blue">محله بدون تخصیص</span>
          <span class="legend-item green">محله دارای بازرس</span>
        </span>
      </div>
      <div class="map-frame">
        <!-- ZERO unit/inspector circles; unassigned=BLUE, assigned=GREEN -->
        <NeshanRegionalMap
          :assigned-neighborhood-ids="assignedNeighborhoodIds"
          height="620px"
        />
      </div>
    </div>

    <!-- فرم تخصیص -->
    <div class="form-container">
      <RegionalAssignmentForm
        :submitting="isSubmitting"
        :reset-trigger="resetCounter"
        @submit="handleFormSubmit"
      />
    </div>
  </div>
</template>

<style scoped lang="scss">
.page-container {
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
  max-width: 80rem;
  margin-inline: auto;
  width: 100%;
  padding-block: 1.25rem;
  padding-inline: 1.5rem;
}

.map-card {
  width: 100%;
  background-color: var(--card, #ffffff);
  border: 1px solid var(--border, #e2e8f0);
  border-radius: 1rem;
  overflow: hidden;
  box-shadow: var(--shadow-card, 0 1px 3px rgba(0, 0, 0, 0.05));
  transition: background-color 0.2s ease, border-color 0.2s ease;
}

.map-header {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  padding: 0.875rem 1.25rem;
  background-color: var(--secondary, #f8fafc);
  border-block-end: 1px solid var(--border, #e2e8f0);
}

.icon-map {
  color: #10b981;
  flex-shrink: 0;
}

.map-title {
  font-size: 0.875rem;
  font-weight: 600;
  color: var(--foreground, #334155);
}

.map-legend {
  display: inline-flex;
  align-items: center;
  gap: 0.75rem;
  margin-inline-start: auto;
}

.legend-item {
  display: inline-flex;
  align-items: center;
  gap: 0.25rem;
  font-size: 0.75rem;
  font-weight: 600;
  padding-block: 0.125rem;
  padding-inline: 0.5rem;
  border-radius: 9999px;

  &.blue {
    background-color: rgba(37, 99, 235, 0.14);
    color: #2563eb;
  }

  &.green {
    background-color: rgba(22, 163, 74, 0.14);
    color: #16a34a;
  }
}

.map-frame {
  width: 100%;
  min-height: 620px;
  position: relative;
}

.form-container {
  width: 100%;
}

body.body--dark {
  .map-card {
    background-color: var(--card);
    border-color: var(--border);
  }
  .map-header {
    background-color: var(--secondary);
    border-color: var(--border);
  }
}
</style>
