<script setup lang="ts">
import { Receipt, FileWarning, History } from 'lucide-vue-next';
import type {
  AuditTraceReportItemDTO,
  FinancialResolutionReportItemDTO,
  VoidedMissionReportItemDTO,
} from 'src/api/dashboardApi';
import type { ReportTabKey, StageLabelResolver } from 'src/types/reports';
import { fa } from 'src/utils/fa';
import ReportPaginationBar from 'src/components/reports/ReportPaginationBar.vue';
import { useServerReportTable, type ReportTableFilters } from 'src/composables/useServerReportTable';

interface Props {
  readonly activeTab: ReportTabKey;
  readonly filters?: ReportTableFilters;
  readonly financialResolutions: FinancialResolutionReportItemDTO[];
  readonly voidedMissions: VoidedMissionReportItemDTO[];
  readonly auditTraces: AuditTraceReportItemDTO[];
  readonly voidedPage?: number;
  readonly voidedPageSize?: number;
  readonly voidedTotalCount?: number;
  readonly voidedTotalPages?: number;
  readonly voidedSearchEngineUsed?: boolean;
  readonly tracesPage?: number;
  readonly tracesPageSize?: number;
  readonly tracesTotalCount?: number;
  readonly tracesTotalPages?: number;
  readonly tracesSearchEngineUsed?: boolean;
  readonly loadingPagedAudit?: boolean;
  readonly getStageLabel: StageLabelResolver;
}

const props = withDefaults(defineProps<Props>(), {
  voidedPage: 1,
  voidedPageSize: 15,
  voidedTotalCount: 0,
  voidedTotalPages: 1,
  voidedSearchEngineUsed: false,
  tracesPage: 1,
  tracesPageSize: 20,
  tracesTotalCount: 0,
  tracesTotalPages: 1,
  tracesSearchEngineUsed: false,
  loadingPagedAudit: false,
});

const emit = defineEmits<{
  (e: 'update:voidedPage', val: number): void;
  (e: 'update:voidedPageSize', val: number): void;
  (e: 'update:tracesPage', val: number): void;
  (e: 'update:tracesPageSize', val: number): void;
}>();

const financialTable = useServerReportTable<FinancialResolutionReportItemDTO>(
  'financial_resolutions',
  () => props.filters ?? {},
  10,
  () => props.activeTab === 'financial_resolutions',
);
</script>

<template>
  <div class="report-section-wrap">
    <!-- TAB 11: FINANCIAL RESOLUTIONS & PAYMENT CODES -->
    <template v-if="activeTab === 'financial_resolutions'">
      <div class="section-heading">
        <div class="section-heading-main">
          <Receipt class="w-4 h-4 text-emerald" />
          <h2>ممیزی مالی، شناسه‌های فیش واریزی و نامه‌های فک پلمپ / منع پیگیری ({{ fa(financialTable.totalCount.value) }} فقره)</h2>
        </div>
      </div>

      <div class="table-wrap" tabindex="0" role="region" aria-label="جدول ممیزی مالی">
        <table class="report-table" data-testid="table-financial-resolutions">
          <thead>
            <tr>
              <th>نوع اقدام</th>
              <th>واحد صنفی</th>
              <th>متصدی / کد ملی</th>
              <th>اتحادیه</th>
              <th>شناسه فیش واریزی</th>
              <th>شماره نامه اداری</th>
              <th>مهلت مقرر</th>
              <th>کاربر ثبت‌کننده</th>
              <th>تاریخ و ساعت</th>
            </tr>
          </thead>
          <tbody>
            <tr v-if="financialTable.items.value.length === 0">
              <td colspan="9" class="empty-cell">پرونده مختومه با فیش واریزی در این بازه ثبت نشده است.</td>
            </tr>
            <tr
              v-for="(item, idx) in financialTable.items.value"
              :key="`${item.missionId}-${idx}`"
              :data-testid="`row-financial-${item.missionId}`"
            >
              <td data-label="نوع اقدام">
                <span
                  class="stage-pill"
                  :class="item.resolutionType === 'unsealed' ? 'emerald' : 'purple'"
                >
                  {{ item.resolutionTitle }}
                </span>
              </td>
              <td data-label="واحد صنفی" class="font-bold">{{ item.shopName }}</td>
              <td data-label="متصدی / کد ملی">
                <div>{{ item.operatorFullName }}</div>
                <div v-if="item.operatorNationalCode" class="sub-code mono-code">
                  {{ item.operatorNationalCode }}
                </div>
              </td>
              <td data-label="اتحادیه">{{ item.unionName }}</td>
              <td data-label="شناسه فیش">
                <span class="payment-badge mono-code">{{ item.paymentCode || 'ثبت نشده' }}</span>
              </td>
              <td data-label="شماره نامه" class="mono-code">{{ item.letterNo || '—' }}</td>
              <td data-label="مهلت مقرر">{{ fa(item.graceEndDate || '—') }}</td>
              <td data-label="ثبت‌کننده">{{ item.resolvedByUserName }}</td>
              <td data-label="تاریخ اقدام">{{ fa(item.resolvedAtPersian) }}</td>
            </tr>
          </tbody>
        </table>
      </div>

      <ReportPaginationBar
        :page="financialTable.page.value"
        :page-size="financialTable.pageSize.value"
        :total-count="financialTable.totalCount.value"
        :total-pages="financialTable.totalPages.value"
        :loading="financialTable.loading.value"
        test-id="financial-pagination-bar"
        @update:page="(v) => { financialTable.page.value = v; }"
        @update:page-size="(v) => { financialTable.pageSize.value = v; }"
      />
    </template>

    <!-- TAB 12: VOIDED MISSIONS & SYSTEM AUDIT TRACES -->
    <template v-else-if="activeTab === 'system_audit_errors'">
      <div class="sub-cards-split">
        <!-- Voided Missions (Human Errors) -->
        <div class="sub-block-card">
          <div class="section-heading">
            <div class="section-heading-main">
              <FileWarning class="w-4 h-4 text-red" />
              <h2>مأموریت‌های ابطال‌شده و خطاهای انسانی ثبت‌شده ({{ fa(voidedTotalCount || voidedMissions.length) }} مورد)</h2>
              <span v-if="voidedSearchEngineUsed" class="elastic-pill">جستجوی Elasticsearch</span>
            </div>
          </div>

          <div class="table-wrap">
            <table class="report-table" data-testid="table-voided-missions">
              <thead>
                <tr>
                  <th>واحد / مأموریت</th>
                  <th>متصدی</th>
                  <th>اتحادیه</th>
                  <th>بازرس</th>
                  <th>محله</th>
                  <th>علت ابطال</th>
                  <th>کاربر ابطال‌کننده</th>
                  <th>تاریخ ابطال</th>
                </tr>
              </thead>
              <tbody>
                <tr v-if="voidedMissions.length === 0">
                  <td colspan="8" class="empty-cell">هیچ مأموریت ابطال‌شده یا خطای انسانی ثبت نشده است.</td>
                </tr>
                <tr
                  v-for="v in voidedMissions"
                  :key="v.missionId"
                  :data-testid="`row-voided-${v.missionId}`"
                >
                  <td data-label="واحد / مأموریت" class="font-bold">{{ v.shopName }}</td>
                  <td data-label="متصدی">{{ v.operatorFullName }}</td>
                  <td data-label="اتحادیه">{{ v.unionName }}</td>
                  <td data-label="بازرس">{{ v.inspectorName }}</td>
                  <td data-label="محله">{{ v.neighborhoodName }}</td>
                  <td data-label="علت ابطال">
                    <span class="stage-pill danger">{{ v.voidReason }}</span>
                  </td>
                  <td data-label="کاربر ابطال‌کننده">{{ v.voidedByInfo }}</td>
                  <td data-label="تاریخ ابطال">{{ fa(v.voidedAtPersian) }}</td>
                </tr>
              </tbody>
            </table>
          </div>

          <div class="audit-pagination-bar" data-testid="voided-pagination-bar">
            <span class="pagination-summary">
              صفحه {{ fa(props.voidedPage) }} از {{ fa(props.voidedTotalPages) }} — مجموع {{ fa(props.voidedTotalCount) }} رکورد
            </span>
            <div class="pagination-controls">
              <select
                :value="props.voidedPageSize"
                class="page-size-select"
                @change="emit('update:voidedPageSize', Number(($event.target as HTMLSelectElement).value))"
              >
                <option :value="10">{{ fa(10) }}</option>
                <option :value="15">{{ fa(15) }}</option>
                <option :value="30">{{ fa(30) }}</option>
                <option :value="50">{{ fa(50) }}</option>
              </select>
              <q-pagination
                :model-value="props.voidedPage"
                :max="props.voidedTotalPages"
                :max-pages="6"
                direction-links
                boundary-links
                color="primary"
                active-design="unelevated"
                active-color="primary"
                active-text-color="white"
                size="sm"
                @update:model-value="(val) => emit('update:voidedPage', val)"
              />
            </div>
          </div>
        </div>

        <!-- Recent Audit Traces -->
        <div class="sub-block-card">
          <div class="section-heading">
            <div class="section-heading-main">
              <History class="w-4 h-4 text-primary" />
              <h2>تاریخچه زنجیره اقدامات و تغییرات وضعیت پرونده‌ها ({{ fa(tracesTotalCount || auditTraces.length) }} رویداد)</h2>
              <span v-if="tracesSearchEngineUsed" class="elastic-pill">جستجوی Elasticsearch</span>
            </div>
          </div>

          <div class="table-wrap">
            <table class="report-table table-traces-stacked" data-testid="table-audit-traces">
              <thead>
                <tr>
                  <th>وضعیت ثبت‌شده</th>
                  <th>واحد / مأموریت</th>
                  <th>اتحادیه</th>
                  <th>بازرس</th>
                  <th>کاربر اقدام‌کننده</th>
                  <th>زمان ثبت</th>
                </tr>
              </thead>
              <tbody>
                <tr v-if="auditTraces.length === 0">
                  <td colspan="6" class="empty-cell">رویدادی در تاریخچه اقدامات یافت نشد.</td>
                </tr>
                <template
                  v-for="t in auditTraces"
                  :key="t.traceId"
                >
                  <tr
                    class="tr-trace-main"
                    :data-testid="`row-trace-${t.traceId}`"
                  >
                    <td data-label="وضعیت ثبت‌شده">
                      <span class="stage-pill">{{ getStageLabel(t.missionStatus) }}</span>
                    </td>
                    <td data-label="واحد / مأموریت" class="font-bold">{{ t.shopName }}</td>
                    <td data-label="اتحادیه">{{ t.unionName }}</td>
                    <td data-label="بازرس">{{ t.inspectorName }}</td>
                    <td data-label="اقدام‌کننده">{{ t.userCreatedName }}</td>
                    <td data-label="زمان ثبت" class="col-nowrap">{{ fa(t.createdAtPersian) }}</td>
                  </tr>
                  <tr
                    class="tr-trace-desc-sub"
                    :data-testid="`row-trace-desc-${t.traceId}`"
                  >
                    <td colspan="6" data-label="توضیحات و شرح اقدام" class="td-trace-desc-sub">
                      <div class="trace-desc-sub-box">
                        <span class="trace-desc-sub-label">شرح اقدام و توضیحات:</span>
                        <span class="trace-desc-sub-text">{{ t.description || t.title || '—' }}</span>
                      </div>
                    </td>
                  </tr>
                </template>
              </tbody>
            </table>
          </div>

          <div class="audit-pagination-bar" data-testid="traces-pagination-bar">
            <span class="pagination-summary">
              صفحه {{ fa(props.tracesPage) }} از {{ fa(props.tracesTotalPages) }} — مجموع {{ fa(props.tracesTotalCount) }} رویداد
            </span>
            <div class="pagination-controls">
              <select
                :value="props.tracesPageSize"
                class="page-size-select"
                @change="emit('update:tracesPageSize', Number(($event.target as HTMLSelectElement).value))"
              >
                <option :value="10">{{ fa(10) }}</option>
                <option :value="20">{{ fa(20) }}</option>
                <option :value="50">{{ fa(50) }}</option>
                <option :value="100">{{ fa(100) }}</option>
              </select>
              <q-pagination
                :model-value="props.tracesPage"
                :max="props.tracesTotalPages"
                :max-pages="6"
                direction-links
                boundary-links
                color="primary"
                active-design="unelevated"
                active-color="primary"
                active-text-color="white"
                size="sm"
                @update:model-value="(val) => emit('update:tracesPage', val)"
              />
            </div>
          </div>
        </div>
      </div>
    </template>
  </div>
</template>

<style scoped lang="scss">
@use './_reports-shared.scss';

.font-bold {
  font-weight: 700;
}

.text-emerald {
  color: #059669;
}

.text-red {
  color: #dc2626;
}

.sub-code {
  font-size: 0.72rem;
  color: var(--muted-foreground);
  margin-top: 0.15rem;
}

.payment-badge {
  display: inline-block;
  padding: 0.2rem 0.55rem;
  border-radius: 0.5rem;
  background: rgba(5, 150, 105, 0.12);
  color: #047857;
}

.table-traces-stacked {
  .tr-trace-main td {
    border-bottom: none;
    padding-bottom: 0.45rem;
  }

  .tr-trace-desc-sub td.td-trace-desc-sub {
    padding-top: 0;
    padding-bottom: 0.85rem;
    border-bottom: 1px solid var(--border);
  }

  .col-nowrap {
    white-space: nowrap;
  }
}

.trace-desc-sub-box {
  display: flex;
  flex-wrap: wrap;
  align-items: baseline;
  gap: 0.4rem;
  padding: 0.48rem 0.7rem;
  border-radius: 0.5rem;
  background-color: var(--muted);
  border: 1px dashed var(--border);
  font-size: 0.78rem;
  line-height: 1.65;
  text-align: start;
}

.trace-desc-sub-label {
  font-weight: 700;
  color: var(--muted-foreground);
  flex-shrink: 0;
}

.trace-desc-sub-text {
  color: var(--foreground);
  white-space: normal;
  overflow-wrap: anywhere;
}

.elastic-pill {
  font-size: 0.7rem;
  font-weight: 600;
  padding: 0.15rem 0.55rem;
  border-radius: 9999px;
  background: rgba(14, 165, 233, 0.12);
  color: #0284c7;
  border: 1px solid rgba(14, 165, 233, 0.25);
}

.audit-pagination-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  padding-top: 0.85rem;
  margin-top: 0.5rem;
  border-top: 1px solid var(--border);
}

.pagination-summary {
  font-size: 0.78rem;
  color: var(--muted-foreground);
  font-weight: 500;
}

.pagination-controls {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  flex-wrap: wrap;
}

.page-size-select {
  padding: 0.22rem 0.45rem;
  border-radius: var(--radius-sm);
  border: 1px solid var(--border);
  background: var(--card);
  color: var(--foreground);
  font-size: 0.78rem;
}
</style>
