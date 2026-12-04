<script setup lang="ts">
import { BarChart3, Download, Printer, RefreshCw, AlertCircle } from 'lucide-vue-next';
import { REPORT_CATEGORIES, useAdminReports } from 'src/composables/useAdminReports';
import ReportsFilterBar from 'src/components/reports/ReportsFilterBar.vue';
import OperationsReportsSection from 'src/components/reports/OperationsReportsSection.vue';
import PerformanceReportsSection from 'src/components/reports/PerformanceReportsSection.vue';
import GeoTemporalReportsSection from 'src/components/reports/GeoTemporalReportsSection.vue';
import AuditFinancialReportsSection from 'src/components/reports/AuditFinancialReportsSection.vue';
import LiveInspectorsMapSection from 'src/components/reports/LiveInspectorsMapSection.vue';
import { formatGregorianToJalali } from 'src/utils/jalali';
import { fa } from 'src/utils/fa';

const {
  activeCategory,
  activeTab,
  activeTabMeta,
  visibleTabsForCategory,
  filters,
  loadingBackendReports,
  backendError,
  unionOptions,
  inspectorOptions,
  regionOptions,
  activeKpis,
  filteredUnits,
  filteredMissions,
  completedInspections,
  liveInspectors,
  refreshLiveInspectors,
  violationGroups,
  warningAndAmakenUnits,
  enforcementUnits,
  repeatOffenders,
  inspectorPerformance,
  inspectorGpsRows,
  unionPerformances,
  neighborhoodCoverages,
  funnelStages,
  slaAgingItems,
  monthlyTrends,
  financialResolutions,
  voidedMissions,
  auditTraces,
  voidedPage,
  voidedPageSize,
  tracesPage,
  tracesPageSize,
  loadingPagedAudit,
  pagedVoidedItems,
  pagedAuditTraceItems,
  pagedVoidedMeta,
  pagedAuditTracesMeta,
  riskSummary,
  selectCategory,
  selectTab,
  getUnitInspector,
  getStageLabel,
  resetFilters,
  refreshAllData,
  handlePrint,
  handleExportCsv,
} = useAdminReports();

const todayJalali = fa(formatGregorianToJalali(new Date()));
</script>

<template>
  <div class="reports-hub-page" dir="rtl" data-testid="reports-hub-page">
    <!-- Print-Only Official Header -->
    <div class="print-only-header">
      <div class="print-org-title">اتاق اصناف شهرستان اهواز — مرکز گزارش‌گیری و تحلیل عملیات بازرسی</div>
      <div class="print-meta-row">
        <span>عنوان گزارش: {{ activeTabMeta.title }}</span>
        <span>تاریخ چاپ: {{ todayJalali }}</span>
      </div>
    </div>

    <!-- Top Header -->
    <div class="reports-header shadow-card no-print">
      <div class="header-title-wrap">
        <div class="header-badge">
          <BarChart3 class="w-5 h-5" />
        </div>
        <div class="header-text">
          <h1 class="page-title">مرکز گزارش‌گیری و تحلیل جامع مدیر سامانه</h1>
          <p class="page-subtitle">
            ۱۵ گزارش تخصصی نظارتی، عملکردی، جغرافیایی، نقشه زنده بازرسان، قیف و تاخیر پرونده‌ها (SLA)، ممیزی مالی و ابطال‌ها
          </p>
        </div>
      </div>

      <div class="header-actions">
        <button
          type="button"
          class="action-btn-secondary"
          data-testid="btn-refresh-reports"
          :disabled="loadingBackendReports"
          @click="refreshAllData"
        >
          <RefreshCw class="w-4 h-4" :class="{ 'spin-icon': loadingBackendReports }" />
          <span>بروزرسانی</span>
        </button>
        <button
          type="button"
          class="action-btn-secondary"
          data-testid="btn-print-report"
          @click="handlePrint"
        >
          <Printer class="w-4 h-4" />
          <span>چاپ گزارش</span>
        </button>
        <button
          type="button"
          class="action-btn-primary"
          data-testid="btn-export-csv"
          @click="handleExportCsv"
        >
          <Download class="w-4 h-4" />
          <span>خروجی اکسل (CSV)</span>
        </button>
      </div>
    </div>

    <!-- Level 1: 4 Category Selector Cards -->
    <div class="report-categories-grid no-print" data-testid="report-categories-grid">
      <button
        v-for="cat in REPORT_CATEGORIES"
        :key="cat.key"
        type="button"
        class="report-category-card shadow-card"
        :class="[cat.colorClass, { active: activeCategory === cat.key }]"
        :data-testid="`report-category-${cat.key}`"
        @click="selectCategory(cat.key)"
      >
        <div class="cat-icon-wrap">
          <component :is="cat.icon" class="w-5 h-5" />
        </div>
        <div class="cat-text">
          <div class="cat-title">{{ cat.title }}</div>
          <div class="cat-sub">{{ cat.subtitle }}</div>
        </div>
      </button>
    </div>

    <!-- Level 2: Sub-Tab Selector Strip (Touch-scrollable on Mobile) -->
    <div class="subtabs-scroll-wrap no-print" data-testid="report-subtabs-strip">
      <div class="subtabs-strip">
        <button
          v-for="tab in visibleTabsForCategory"
          :key="tab.key"
          type="button"
          class="subtab-pill"
          :class="{ active: activeTab === tab.key }"
          :data-testid="`report-tab-${tab.key}`"
          @click="selectTab(tab.key)"
        >
          <component :is="tab.icon" class="w-4 h-4 subtab-icon" />
          <span class="subtab-label-full">{{ tab.title }}</span>
          <span class="subtab-label-short">{{ tab.shortTitle }}</span>
        </button>
      </div>
    </div>

    <!-- Filters Bar -->
    <ReportsFilterBar
      v-model="filters"
      :union-options="unionOptions"
      :inspector-options="inspectorOptions"
      :region-options="regionOptions"
      @reset="resetFilters"
    />

    <!-- Backend Warning Banner (if API fails while local store data remains visible) -->
    <div v-if="backendError" class="error-banner no-print" data-testid="reports-backend-error">
      <div class="error-banner-text">
        <AlertCircle class="w-4 h-4" />
        <span>{{ backendError }}</span>
      </div>
      <button type="button" class="retry-btn" @click="refreshAllData">تلاش مجدد</button>
    </div>

    <!-- Dynamic KPI Summary Cards -->
    <div class="kpi-grid" data-testid="reports-kpi-grid">
      <div v-for="kpi in activeKpis" :key="kpi.key" class="kpi-card shadow-card">
        <span class="kpi-label">{{ kpi.label }}</span>
        <span class="kpi-value" :class="`tone-${kpi.tone}`">{{ kpi.value }}</span>
      </div>
    </div>

    <!-- Active Report Content Body -->
    <div class="report-body-card shadow-card" data-testid="report-body-card">
      <OperationsReportsSection
        v-if="activeCategory === 'operations'"
        :active-tab="activeTab"
        :filters="filters"
        :filtered-units="filteredUnits"
        :filtered-missions="filteredMissions"
        :completed-inspections="completedInspections"
        :violation-groups="violationGroups"
        :warning-and-amaken-units="warningAndAmakenUnits"
        :enforcement-units="enforcementUnits"
        :repeat-offenders="repeatOffenders"
        :risk-summary="riskSummary"
        :get-unit-inspector="getUnitInspector"
        :get-stage-label="getStageLabel"
      />

      <PerformanceReportsSection
        v-else-if="activeCategory === 'performance'"
        :active-tab="activeTab"
        :filters="filters"
        :inspector-performance="inspectorPerformance"
        :inspector-gps-rows="inspectorGpsRows"
        :union-performances="unionPerformances"
      />

      <GeoTemporalReportsSection
        v-else-if="activeCategory === 'geotemporal'"
        :active-tab="activeTab"
        :filters="filters"
        :neighborhood-coverages="neighborhoodCoverages"
        :only-uncovered-neighborhoods="filters.onlyUncoveredNeighborhoods"
        :funnel-stages="funnelStages"
        :sla-aging-items="slaAgingItems"
        :only-sla-breached="filters.onlySlaBreached"
        :monthly-trends="monthlyTrends"
        :get-stage-label="getStageLabel"
        @update:only-uncovered-neighborhoods="(val) => { filters.onlyUncoveredNeighborhoods = val; }"
        @update:only-sla-breached="(val) => { filters.onlySlaBreached = val; }"
      />

      <LiveInspectorsMapSection
        v-else-if="activeCategory === 'live_inspectors'"
        :filters="filters"
        :inspectors="liveInspectors"
        :missions="filteredMissions"
        :units="filteredUnits"
        :on-refresh-inspectors="refreshLiveInspectors"
      />

      <AuditFinancialReportsSection
        v-else
        :active-tab="activeTab"
        :filters="filters"
        :financial-resolutions="financialResolutions"
        :voided-missions="activeTab === 'system_audit_errors' ? pagedVoidedItems : voidedMissions"
        :audit-traces="activeTab === 'system_audit_errors' ? pagedAuditTraceItems : auditTraces"
        :voided-page="voidedPage"
        :voided-page-size="voidedPageSize"
        :voided-total-count="pagedVoidedMeta.totalCount"
        :voided-total-pages="pagedVoidedMeta.totalPages"
        :voided-search-engine-used="pagedVoidedMeta.searchEngineUsed"
        :traces-page="tracesPage"
        :traces-page-size="tracesPageSize"
        :traces-total-count="pagedAuditTracesMeta.totalCount"
        :traces-total-pages="pagedAuditTracesMeta.totalPages"
        :traces-search-engine-used="pagedAuditTracesMeta.searchEngineUsed"
        :loading-paged-audit="loadingPagedAudit"
        :get-stage-label="getStageLabel"
        @update:voided-page="(val) => { voidedPage = val; }"
        @update:voided-page-size="(val) => { voidedPageSize = val; voidedPage = 1; }"
        @update:traces-page="(val) => { tracesPage = val; }"
        @update:traces-page-size="(val) => { tracesPageSize = val; tracesPage = 1; }"
      />
    </div>
  </div>
</template>

<style scoped lang="scss">
.reports-hub-page {
  display: flex;
  flex-direction: column;
  gap: 1.1rem;
  width: 100%;
  max-width: 86rem;
  margin-inline: auto;
  padding-bottom: 1.5rem;
}

.print-only-header {
  display: none;
}

.reports-header {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  padding: 1.15rem 1.35rem;
  border-radius: 1.2rem;
  background: var(--card);
  border: 1px solid var(--border);

  @media (max-width: 640px) {
    padding: 1rem;
    flex-direction: column;
    align-items: stretch;
  }
}

.header-title-wrap {
  display: flex;
  align-items: center;
  gap: 0.85rem;
  min-width: 0;
}

.header-badge {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 2.9rem;
  height: 2.9rem;
  border-radius: 0.9rem;
  background: rgba(217, 119, 6, 0.12);
  color: #d97706;
  flex-shrink: 0;
}

.header-text {
  min-width: 0;
}

.page-title {
  font-size: clamp(1rem, 2.4vw, 1.18rem);
  font-weight: 800;
  color: var(--foreground);
  margin: 0 0 0.25rem 0;
  line-height: 1.45;
}

.page-subtitle {
  font-size: 0.8rem;
  color: var(--muted-foreground);
  margin: 0;
  line-height: 1.55;
}

.header-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 0.55rem;

  @media (max-width: 640px) {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));

    .action-btn-primary {
      grid-column: 1 / -1;
    }
  }
}

.action-btn-primary,
.action-btn-secondary {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 0.45rem;
  min-height: 2.6rem;
  padding: 0.5rem 0.95rem;
  border-radius: 0.75rem;
  font-size: 0.81rem;
  font-weight: 700;
  cursor: pointer;
  transition: all 0.2s ease;

  &:disabled {
    opacity: 0.6;
    cursor: not-allowed;
  }
}

.action-btn-primary {
  border: none;
  background: #059669;
  color: #ffffff;

  &:hover:not(:disabled) {
    background: #047857;
  }
}

.action-btn-secondary {
  border: 1px solid var(--border);
  background: var(--background);
  color: var(--foreground);

  &:hover:not(:disabled) {
    background: var(--muted);
  }
}

.spin-icon {
  animation: spin 1s linear infinite;
}

@keyframes spin {
  from {
    transform: rotate(0deg);
  }
  to {
    transform: rotate(360deg);
  }
}

/* Level 1: Category Grid */
.report-categories-grid {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: 0.75rem;

  @media (min-width: 560px) {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  @media (min-width: 1100px) {
    grid-template-columns: repeat(4, minmax(0, 1fr));
  }
}

.report-category-card {
  display: flex;
  align-items: flex-start;
  gap: 0.75rem;
  padding: 0.95rem 1rem;
  border-radius: 1rem;
  border: 1.5px solid var(--border);
  background: var(--card);
  text-align: start;
  cursor: pointer;
  transition: all 0.2s ease;

  &:hover {
    transform: translateY(-2px);
  }

  &.active {
    border-color: var(--primary);
    background: rgba(37, 99, 235, 0.06);
    box-shadow: 0 8px 20px -6px rgba(37, 99, 235, 0.18);
  }

  &.tone-red .cat-icon-wrap {
    background: rgba(220, 38, 38, 0.12);
    color: #dc2626;
  }

  &.tone-emerald .cat-icon-wrap {
    background: rgba(5, 150, 105, 0.12);
    color: #059669;
  }

  &.tone-blue .cat-icon-wrap {
    background: rgba(37, 99, 235, 0.12);
    color: #2563eb;
  }

  &.tone-purple .cat-icon-wrap {
    background: rgba(124, 58, 237, 0.12);
    color: #7c3aed;
  }

  &.tone-cyan .cat-icon-wrap {
    background: rgba(8, 145, 178, 0.12);
    color: #0891b2;
  }
}

.cat-icon-wrap {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 2.5rem;
  height: 2.5rem;
  border-radius: 0.75rem;
  flex-shrink: 0;
}

.cat-text {
  min-width: 0;
}

.cat-title {
  font-size: 0.88rem;
  font-weight: 800;
  color: var(--foreground);
  margin-bottom: 0.22rem;
}

.cat-sub {
  font-size: 0.74rem;
  line-height: 1.5;
  color: var(--muted-foreground);
}

/* Level 2: Sub-tabs Strip (Horizontal touch scroll on mobile) */
.subtabs-scroll-wrap {
  width: 100%;
  overflow-x: auto;
  -webkit-overflow-scrolling: touch;
  scrollbar-width: none;

  &::-webkit-scrollbar {
    display: none;
  }
}

.subtabs-strip {
  display: inline-flex;
  flex-wrap: nowrap;
  gap: 0.55rem;
  min-width: 100%;
  padding-block: 0.15rem;

  @media (min-width: 900px) {
    flex-wrap: wrap;
  }
}

.subtab-pill {
  display: inline-flex;
  align-items: center;
  gap: 0.45rem;
  min-height: 2.55rem;
  padding: 0.5rem 0.95rem;
  border-radius: 999px;
  border: 1.5px solid var(--border);
  background: var(--card);
  color: var(--foreground);
  font-size: 0.8rem;
  font-weight: 700;
  white-space: nowrap;
  flex-shrink: 0;
  cursor: pointer;
  transition: all 0.2s ease;

  &:hover {
    border-color: var(--primary);
  }

  &.active {
    border-color: var(--primary);
    background: var(--primary);
    color: var(--primary-foreground);
  }
}

.subtab-icon {
  flex-shrink: 0;
}

.subtab-label-short {
  display: none;
}

@media (max-width: 640px) {
  .subtab-label-full {
    display: none;
  }

  .subtab-label-short {
    display: inline;
  }
}

/* Error banner */
.error-banner {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  padding: 0.75rem 1rem;
  border-radius: 0.9rem;
  border: 1px solid rgba(220, 38, 38, 0.3);
  background: var(--destructive-bg);
  color: var(--destructive-foreground);
  font-size: 0.82rem;
  font-weight: 700;
}

.error-banner-text {
  display: flex;
  align-items: center;
  gap: 0.45rem;
}

.retry-btn {
  padding: 0.35rem 0.75rem;
  border-radius: 0.55rem;
  background: var(--card);
  color: var(--foreground);
  border: 1px solid var(--border);
  font-size: 0.76rem;
  font-weight: 700;
}

/* KPI Grid */
.kpi-grid {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: 0.75rem;

  @media (min-width: 400px) {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  @media (min-width: 960px) {
    grid-template-columns: repeat(4, minmax(0, 1fr));
  }
}

.kpi-card {
  padding: 0.95rem 1.15rem;
  border-radius: 1rem;
  background: var(--card);
  border: 1px solid var(--border);
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
}

.kpi-label {
  font-size: 0.77rem;
  font-weight: 600;
  color: var(--muted-foreground);
}

.kpi-value {
  font-size: clamp(1.15rem, 2.5vw, 1.42rem);
  font-weight: 900;

  &.tone-blue { color: #2563eb; }
  &.tone-amber { color: #d97706; }
  &.tone-orange { color: #ea580c; }
  &.tone-purple { color: #7c3aed; }
  &.tone-emerald { color: #059669; }
  &.tone-red { color: #dc2626; }
  &.tone-teal { color: #0d9488; }
}

.report-body-card {
  padding: 1.15rem;
  border-radius: 1.2rem;
  background: var(--card);
  border: 1px solid var(--border);

  @media (max-width: 640px) {
    padding: 0.85rem;
    border-radius: 1rem;
  }
}

@media print {
  .no-print {
    display: none !important;
  }

  .print-only-header {
    display: block;
    padding: 0.75rem 1rem;
    margin-bottom: 1rem;
    border: 1px solid #cbd5e1;
    border-radius: 0.5rem;
  }

  .print-org-title {
    font-size: 1rem;
    font-weight: 800;
    margin-bottom: 0.35rem;
  }

  .print-meta-row {
    display: flex;
    justify-content: space-between;
    font-size: 0.82rem;
    color: #334155;
  }

  .report-body-card,
  .kpi-card {
    box-shadow: none !important;
    border: 1px solid #cbd5e1 !important;
  }
}
</style>
