<script setup lang="ts">
import { onMounted } from 'vue';
import { useUnionsStore } from 'src/stores/unions';
import { fa } from 'src/utils/fa';
import { Search } from 'lucide-vue-next';
import AutoCompleteSelect from 'src/components/common/AutoCompleteSelect.vue';

export type FollowupRiskFilter = 'all' | 'critical_high' | 'critical' | 'high' | 'medium' | 'low';

interface Props {
  readonly searchQuery: string;
  readonly statusFilter: 'all' | 'warning' | 'seal';
  readonly regionFilter: string;
  readonly unionFilter: string;
  readonly riskFilter: FollowupRiskFilter;
  readonly eligibleCount: number;
}

defineProps<Props>();

const emit = defineEmits<{
  (e: 'update:searchQuery', val: string): void;
  (e: 'update:statusFilter', val: 'all' | 'warning' | 'seal'): void;
  (e: 'update:regionFilter', val: string): void;
  (e: 'update:unionFilter', val: string): void;
  (e: 'update:riskFilter', val: FollowupRiskFilter): void;
}>();

const unionsStore = useUnionsStore();

onMounted(() => {
  if (unionsStore.unions.length === 0 && !unionsStore.loadingUnions) {
    void unionsStore.fetchUnions();
  }
});
</script>

<template>
  <div class="table-toolbar" data-testid="followup-table-filters">
    <div class="search-wrap">
      <Search class="search-icon" />
      <input
        :value="searchQuery"
        type="text"
        placeholder="جستجوی نام واحد، متصدی، کدملی، شماره همراه، نشانی یا بازرس..."
        class="search-input"
        data-testid="followup-search-input"
        @input="emit('update:searchQuery', ($event.target as HTMLInputElement).value)"
      />
    </div>

    <div class="filters-row">
      <div class="filter-group">
        <label class="filter-label">وضعیت پرونده:</label>
        <AutoCompleteSelect
          :model-value="statusFilter"
          :options="[
            { label: `همه وضعیت‌ها (${fa(eligibleCount)})`, value: 'all' },
            { label: 'اخطار ۷۲ ساعته', value: 'warning' },
            { label: 'آماده اقدام به پلمپ', value: 'seal' },
          ]"
          test-id="filter-status-select"
          @update:model-value="(val) => emit('update:statusFilter', String(val || 'all') as 'all' | 'warning' | 'seal')"
        />
      </div>

      <div class="filter-group">
        <label class="filter-label">منطقه شهرداری:</label>
        <AutoCompleteSelect
          :model-value="regionFilter"
          :options="[
            { label: 'همه مناطق', value: 'all' },
            ...[1, 2, 3, 4, 5, 6, 7, 8].map((i) => ({ label: `منطقه ${fa(i)}`, value: `منطقه ${i}` })),
            { label: 'کیانپارس', value: 'کیانپارس' },
            { label: 'زیتون کارمندی', value: 'زیتون' },
            { label: 'کمپلو', value: 'کمپلو' },
            { label: 'عین ۲', value: 'عین ۲' },
          ]"
          test-id="filter-region-select"
          @update:model-value="(val) => emit('update:regionFilter', String(val || 'all'))"
        />
      </div>

      <div class="filter-group">
        <label class="filter-label" for="filter-union-select">اتحادیه صنفی:</label>
        <AutoCompleteSelect
          :model-value="unionFilter"
          :options="[{ label: 'همه اتحادیه‌ها', value: 'all' }, ...unionsStore.unions.map((u) => ({ label: u.name, value: u.name }))]"
          test-id="filter-union-select"
          @update:model-value="(val) => emit('update:unionFilter', String(val || 'all'))"
        />
      </div>

      <div class="filter-group">
        <label class="filter-label" for="filter-risk-select">سطح ریسک:</label>
        <AutoCompleteSelect
          :model-value="riskFilter"
          :options="[
            { label: 'همه سطوح ریسک', value: 'all' },
            { label: 'بحرانی و بالا', value: 'critical_high' },
            { label: 'فقط بحرانی', value: 'critical' },
            { label: 'فقط بالا', value: 'high' },
            { label: 'فقط متوسط', value: 'medium' },
            { label: 'فقط کم', value: 'low' },
          ]"
          test-id="filter-risk-select"
          @update:model-value="(val) => emit('update:riskFilter', String(val || 'all') as FollowupRiskFilter)"
        />
        <button
          type="button"
          :class="['risk-quick-toggle', { 'is-active': riskFilter === 'critical_high' }]"
          data-testid="filter-risk-critical-high-toggle"
          @click="emit('update:riskFilter', riskFilter === 'critical_high' ? 'all' : 'critical_high')"
        >
          بحرانی و بالا
        </button>
      </div>
    </div>
  </div>
</template>

<style scoped lang="scss">
.table-toolbar {
  display: flex; flex-direction: column; gap: 0.75rem; padding: 1rem;
  background-color: var(--muted); border-block-end: 1px solid var(--border);
}
.search-wrap { position: relative; display: flex; align-items: center; width: 100%; }
.search-icon { position: absolute; inset-inline-start: 0.85rem; width: 1.1rem; height: 1.1rem; color: var(--muted-foreground); pointer-events: none; }
.search-input {
  width: 100%; height: 2.5rem; border-radius: 0.65rem; border: 1px solid var(--border);
  background-color: var(--card); color: var(--foreground); padding: 0 1rem 0 2.35rem;
  font-size: 0.8125rem; outline: none; transition: border-color 0.15s;
  &:focus { border-color: var(--primary); }
}
.filters-row { display: flex; flex-wrap: wrap; gap: 0.85rem; }
.filter-group { display: flex; align-items: center; gap: 0.4rem; }
.filter-label { font-size: 0.75rem; font-weight: 700; color: var(--muted-foreground); white-space: nowrap; }
.filter-select {
  height: 2.2rem; padding: 0 0.65rem; font-size: 0.75rem; border-radius: 0.5rem;
  border: 1px solid var(--border); background-color: var(--card); color: var(--foreground); outline: none;
  &:focus { border-color: var(--primary); }
  option { background-color: var(--card); color: var(--foreground); }
}
.risk-quick-toggle {
  height: 2.2rem;
  padding-inline: 0.7rem;
  border-radius: 0.5rem;
  border: 1px solid var(--border);
  background-color: var(--card);
  color: var(--foreground);
  font-size: 0.75rem;
  font-weight: 700;
  cursor: pointer;
  white-space: nowrap;
  &.is-active {
    background-color: var(--destructive);
    border-color: var(--destructive);
    color: #ffffff;
  }
}
</style>

