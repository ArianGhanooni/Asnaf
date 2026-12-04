<script setup lang="ts">
import { fa } from 'src/utils/fa';

defineProps<{
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  loading?: boolean;
  testId?: string;
}>();

const emit = defineEmits<{
  (e: 'update:page', value: number): void;
  (e: 'update:pageSize', value: number): void;
}>();
</script>

<template>
  <div class="report-pagination-bar" :data-testid="testId || 'report-pagination-bar'">
    <div class="pagination-meta">
      <span class="pagination-summary">
        صفحه {{ fa(page) }} از {{ fa(Math.max(1, totalPages)) }} — مجموع {{ fa(totalCount) }} رکورد
      </span>
      <span v-if="loading" class="pagination-loading">در حال بارگذاری...</span>
    </div>

    <div class="pagination-controls">
      <label class="page-size-label">
        <span>تعداد در صفحه:</span>
        <select
          :value="pageSize"
          class="page-size-select"
          @change="emit('update:pageSize', Number(($event.target as HTMLSelectElement).value))"
        >
          <option :value="10">{{ fa(10) }}</option>
          <option :value="20">{{ fa(20) }}</option>
          <option :value="50">{{ fa(50) }}</option>
          <option :value="100">{{ fa(100) }}</option>
        </select>
      </label>

      <q-pagination
        :model-value="page"
        :max="Math.max(1, totalPages)"
        :max-pages="5"
        direction-links
        boundary-links
        color="primary"
        active-design="unelevated"
        active-color="primary"
        active-text-color="white"
        size="sm"
        @update:model-value="emit('update:page', $event)"
      />
    </div>
  </div>
</template>

<style scoped lang="scss">
.report-pagination-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  padding: 0.65rem 0.9rem;
  margin-block-start: 0.65rem;
  background-color: var(--muted, #f8fafc);
  border: 1px solid var(--border, #e2e8f0);
  border-radius: 0.75rem;
}

.pagination-meta {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.pagination-summary {
  font-size: 0.78rem;
  font-weight: 600;
  color: var(--muted-foreground, #64748b);
}

.pagination-loading {
  font-size: 0.75rem;
  color: var(--primary, #2563eb);
  font-weight: 600;
}

.pagination-controls {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.65rem;
}

.page-size-label {
  display: flex;
  align-items: center;
  gap: 0.35rem;
  font-size: 0.75rem;
  color: var(--muted-foreground, #64748b);
}

.page-size-select {
  height: 1.9rem;
  padding: 0 0.45rem;
  border-radius: 0.45rem;
  border: 1px solid var(--border, #cbd5e1);
  background-color: var(--card, #ffffff);
  color: var(--foreground, #0f172a);
  font-size: 0.78rem;
}

@media (max-width: 640px) {
  .report-pagination-bar {
    flex-direction: column;
    align-items: stretch;
  }

  .pagination-controls {
    justify-content: space-between;
  }
}
</style>
