import { ref, watch, onBeforeUnmount, type Ref } from 'vue';
import axios from 'axios';
import { dashboardApi } from 'src/api/dashboardApi';

export interface ReportTableFilters {
  searchQuery?: string | undefined;
  fromDate?: string | undefined;
  toDate?: string | undefined;
  selectedUnion?: string | undefined;
  selectedInspector?: string | undefined;
  selectedRegion?: string | undefined;
}

export function useServerReportTable<T>(
  tableKey: string,
  filtersSource: () => ReportTableFilters,
  initialPageSize = 10,
  enabledSource: () => boolean = () => true,
) {
  const items = ref<T[]>([]) as Ref<T[]>;
  const page = ref(1);
  const pageSize = ref(initialPageSize);
  const totalCount = ref(0);
  const totalPages = ref(1);
  const loading = ref(false);
  let abortController: AbortController | null = null;
  let searchTimer: ReturnType<typeof setTimeout> | null = null;

  async function load(): Promise<void> {
    if (!enabledSource()) return;
    if (abortController) abortController.abort();
    abortController = new AbortController();
    loading.value = true;
    try {
      const f = filtersSource();
      const res = await dashboardApi.getPagedReportTable<T>(
        {
          tableKey,
          page: page.value,
          pageSize: pageSize.value,
          search: f.searchQuery,
          fromDatePersian: f.fromDate,
          toDatePersian: f.toDate,
          unionName: f.selectedUnion,
          inspectorName: f.selectedInspector,
          regionName: f.selectedRegion,
        },
        abortController.signal,
      );
      items.value = res.items || [];
      totalCount.value = res.totalCount ?? 0;
      totalPages.value = res.totalPages ?? 1;
      page.value = res.page ?? page.value;
    } catch (err) {
      if (!axios.isCancel(err)) {
        // Keep current items on transient errors
      }
    } finally {
      loading.value = false;
    }
  }

  watch(enabledSource, (isEnabled) => {
    if (isEnabled) {
      void load();
    }
  });

  watch([page, pageSize], ([newP, newS], [oldP, oldS]) => {
    if (!enabledSource()) return;
    if (newS !== oldS && newP !== 1) {
      page.value = 1;
      return;
    }
    if (newP !== oldP || newS !== oldS) {
      void load();
    }
  });

  watch(
    () => {
      const f = filtersSource();
      return [f.fromDate, f.toDate, f.selectedUnion, f.selectedInspector, f.selectedRegion];
    },
    () => {
      if (!enabledSource()) return;
      if (page.value !== 1) {
        page.value = 1;
      } else {
        void load();
      }
    },
  );

  watch(
    () => filtersSource().searchQuery,
    () => {
      if (!enabledSource()) return;
      if (searchTimer !== null) clearTimeout(searchTimer);
      searchTimer = setTimeout(() => {
        if (page.value !== 1) {
          page.value = 1;
        } else {
          void load();
        }
      }, 350);
    },
  );

  onBeforeUnmount(() => {
    if (abortController) abortController.abort();
    if (searchTimer !== null) clearTimeout(searchTimer);
  });

  if (enabledSource()) {
    void load();
  }

  return {
    items,
    page,
    pageSize,
    totalCount,
    totalPages,
    loading,
    reload: load,
  };
}
