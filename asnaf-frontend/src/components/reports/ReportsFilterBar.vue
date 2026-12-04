<script setup lang="ts">
import { ref, computed } from 'vue';
import { Calendar, Filter, RotateCcw, Search, SlidersHorizontal, ChevronDown, ChevronUp } from 'lucide-vue-next';
import type { ReportFilterState } from 'src/types/reports';
import { fa } from 'src/utils/fa';
import AutoCompleteSelect from 'src/components/common/AutoCompleteSelect.vue';

interface Props {
  readonly modelValue: ReportFilterState;
  readonly unionOptions: string[];
  readonly inspectorOptions: string[];
  readonly regionOptions: string[];
}

const props = defineProps<Props>();

const emit = defineEmits<{
  (e: 'update:modelValue', value: ReportFilterState): void;
  (e: 'reset'): void;
}>();

const mobileFiltersExpanded = ref(false);

const activeFiltersCount = computed(() => {
  let count = 0;
  if (props.modelValue.fromDate.trim()) count += 1;
  if (props.modelValue.toDate.trim()) count += 1;
  if (props.modelValue.selectedUnion !== 'all') count += 1;
  if (props.modelValue.selectedInspector !== 'all') count += 1;
  if (props.modelValue.selectedRegion !== 'all') count += 1;
  return count;
});

function updateField<K extends keyof ReportFilterState>(key: K, value: ReportFilterState[K]): void {
  emit('update:modelValue', {
    ...props.modelValue,
    [key]: value,
  });
}
</script>

<template>
  <div class="filters-card shadow-card no-print" data-testid="reports-filter-bar">
    <div class="filters-header-row">
      <div class="filters-title">
        <Filter class="w-4 h-4 text-primary" />
        <span>فیلترهای گزارش‌گیری و جستجو</span>
      </div>

      <button
        type="button"
        class="mobile-filter-toggle"
        data-testid="btn-toggle-mobile-filters"
        @click="mobileFiltersExpanded = !mobileFiltersExpanded"
      >
        <SlidersHorizontal class="w-4 h-4" />
        <span>فیلترهای پیشرفته</span>
        <span v-if="activeFiltersCount > 0" class="filter-count-badge">
          {{ fa(activeFiltersCount) }}
        </span>
        <ChevronUp v-if="mobileFiltersExpanded" class="w-4 h-4" />
        <ChevronDown v-else class="w-4 h-4" />
      </button>
    </div>

    <!-- Always visible quick search -->
    <div class="search-strip">
      <Search class="w-4 h-4 search-icon" />
      <input
        :value="modelValue.searchQuery"
        type="text"
        class="search-input"
        data-testid="input-report-search"
        placeholder="جستجوی سریع: نام واحد، متصدی، کد ملی، شناسه فیش، شماره نامه، محله یا شرح..."
        @input="updateField('searchQuery', ($event.target as HTMLInputElement).value)"
      />
    </div>

    <!-- Filter fields (always visible on desktop, collapsible on mobile) -->
    <div class="filters-grid" :class="{ 'is-mobile-open': mobileFiltersExpanded }">
      <div class="filter-item">
        <label class="filter-label">از تاریخ</label>
        <div class="date-input-wrap">
          <input
            :value="modelValue.fromDate"
            type="text"
            class="filter-input"
            data-testid="input-filter-from-date"
            placeholder="مثلاً ۱۴۰۵/۰۱/۰۱"
            @input="updateField('fromDate', ($event.target as HTMLInputElement).value)"
          />
          <button
            type="button"
            class="cal-btn"
            title="انتخاب تاریخ شروع"
            data-testid="btn-cal-from-date"
          >
            <Calendar class="w-4 h-4" />
            <q-popup-proxy cover transition-show="scale" transition-hide="scale">
              <q-date
                :model-value="modelValue.fromDate"
                calendar="persian"
                mask="YYYY/MM/DD"
                today-btn
                @update:model-value="(val) => updateField('fromDate', String(val ?? ''))"
              >
                <div class="row items-center justify-end q-pa-xs">
                  <q-btn v-close-popup label="بستن" color="primary" dense flat />
                </div>
              </q-date>
            </q-popup-proxy>
          </button>
        </div>
      </div>

      <div class="filter-item">
        <label class="filter-label">تا تاریخ</label>
        <div class="date-input-wrap">
          <input
            :value="modelValue.toDate"
            type="text"
            class="filter-input"
            data-testid="input-filter-to-date"
            placeholder="مثلاً ۱۴۰۵/۱۲/۲۹"
            @input="updateField('toDate', ($event.target as HTMLInputElement).value)"
          />
          <button
            type="button"
            class="cal-btn"
            title="انتخاب تاریخ پایان"
            data-testid="btn-cal-to-date"
          >
            <Calendar class="w-4 h-4" />
            <q-popup-proxy cover transition-show="scale" transition-hide="scale">
              <q-date
                :model-value="modelValue.toDate"
                calendar="persian"
                mask="YYYY/MM/DD"
                today-btn
                @update:model-value="(val) => updateField('toDate', String(val ?? ''))"
              >
                <div class="row items-center justify-end q-pa-xs">
                  <q-btn v-close-popup label="بستن" color="primary" dense flat />
                </div>
              </q-date>
            </q-popup-proxy>
          </button>
        </div>
      </div>

      <div class="filter-item">
        <label class="filter-label">اتحادیه صنفی</label>
        <AutoCompleteSelect
          :model-value="modelValue.selectedUnion"
          :options="[{ label: 'همه اتحادیه‌ها', value: 'all' }, ...unionOptions.map((u) => ({ label: u, value: u }))]"
          test-id="select-filter-union"
          placeholder="همه اتحادیه‌ها"
          @update:model-value="(val) => updateField('selectedUnion', String(val || 'all'))"
        />
      </div>

      <div class="filter-item">
        <label class="filter-label">بازرس میدانی</label>
        <AutoCompleteSelect
          :model-value="modelValue.selectedInspector"
          :options="[{ label: 'همه بازرسان', value: 'all' }, ...inspectorOptions.map((ins) => ({ label: ins, value: ins }))]"
          test-id="select-filter-inspector"
          placeholder="همه بازرسان"
          @update:model-value="(val) => updateField('selectedInspector', String(val || 'all'))"
        />
      </div>

      <div class="filter-item">
        <label class="filter-label">منطقه شهرداری</label>
        <AutoCompleteSelect
          :model-value="modelValue.selectedRegion"
          :options="[{ label: 'همه مناطق', value: 'all' }, ...regionOptions.map((reg) => ({ label: reg, value: reg }))]"
          test-id="select-filter-region"
          placeholder="همه مناطق"
          @update:model-value="(val) => updateField('selectedRegion', String(val || 'all'))"
        />
      </div>

      <div class="filter-item filter-actions">
        <button
          type="button"
          class="btn-reset-filters"
          data-testid="btn-reset-filters"
          @click="emit('reset')"
        >
          <RotateCcw class="w-4 h-4" />
          <span>حذف فیلترها</span>
        </button>
      </div>
    </div>
  </div>
</template>

<style scoped lang="scss">
.filters-card {
  padding: 1rem 1.15rem;
  border-radius: 1.15rem;
  background: var(--card);
  border: 1px solid var(--border);
  display: flex;
  flex-direction: column;
  gap: 0.85rem;
}

.filters-header-row {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 0.65rem;
}

.filters-title {
  display: flex;
  align-items: center;
  gap: 0.45rem;
  font-size: 0.86rem;
  font-weight: 800;
  color: var(--foreground);
}

.mobile-filter-toggle {
  display: inline-flex;
  align-items: center;
  gap: 0.4rem;
  padding: 0.45rem 0.75rem;
  min-height: 2.35rem;
  border-radius: 0.65rem;
  border: 1px solid var(--border);
  background: var(--muted);
  color: var(--foreground);
  font-size: 0.78rem;
  font-weight: 700;

  @media (min-width: 769px) {
    display: none;
  }
}

.filter-count-badge {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-width: 1.35rem;
  height: 1.35rem;
  padding-inline: 0.35rem;
  border-radius: 999px;
  background: var(--primary);
  color: var(--primary-foreground);
  font-size: 0.72rem;
  font-weight: 800;
}

.search-strip {
  position: relative;
  display: flex;
  align-items: center;
}

.search-icon {
  position: absolute;
  inset-inline-start: 0.85rem;
  color: var(--muted-foreground);
  pointer-events: none;
}

.search-input {
  width: 100%;
  min-height: 2.75rem;
  padding-block: 0.55rem;
  padding-inline-start: 2.45rem;
  padding-inline-end: 0.9rem;
  border-radius: 0.75rem;
  border: 1px solid var(--border);
  background: var(--background);
  color: var(--foreground);
  font-size: 0.84rem;
  font-family: inherit;
}

.filters-grid {
  display: none;
  grid-template-columns: minmax(0, 1fr);
  gap: 0.75rem;

  &.is-mobile-open {
    display: grid;
  }

  @media (min-width: 769px) {
    display: grid;
    grid-template-columns: repeat(3, minmax(0, 1fr));
  }

  @media (min-width: 1120px) {
    grid-template-columns: repeat(6, minmax(0, 1fr));
  }
}

.filter-item {
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
}

.filter-label {
  font-size: 0.76rem;
  font-weight: 700;
  color: var(--muted-foreground);
}

.filter-input {
  width: 100%;
  min-height: 2.6rem;
  padding: 0.45rem 0.7rem;
  border-radius: 0.65rem;
  border: 1px solid var(--border);
  background: var(--background);
  color: var(--foreground);
  font-size: 0.82rem;
  font-family: inherit;
  box-sizing: border-box;
}

.date-input-wrap {
  display: flex;
  align-items: center;
  gap: 0.35rem;
}

.cal-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 2.6rem;
  height: 2.6rem;
  border-radius: 0.65rem;
  border: 1px solid var(--border);
  background: var(--muted);
  color: var(--foreground);
  cursor: pointer;
  flex-shrink: 0;
}

.filter-actions {
  justify-content: flex-end;
}

.btn-reset-filters {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 0.4rem;
  width: 100%;
  min-height: 2.6rem;
  padding: 0.5rem 0.75rem;
  border-radius: 0.65rem;
  border: 1px solid var(--border);
  background: var(--muted);
  color: var(--foreground);
  font-size: 0.8rem;
  font-weight: 700;
  cursor: pointer;

  &:hover {
    background: var(--border);
  }
}
</style>
