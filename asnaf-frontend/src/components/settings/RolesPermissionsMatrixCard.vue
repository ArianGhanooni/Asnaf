<script setup lang="ts">
import { onMounted } from 'vue';
import { usePermissionsMatrixStore } from 'src/stores/permissionsMatrix';
import MatrixTreeRow from './MatrixTreeRow.vue';
import {
  ShieldCheck,
  Search,
  Save,
  Maximize2,
  Minimize2,
  Filter,
  CheckCircle2,
  AlertCircle,
} from 'lucide-vue-next';

const matrixStore = usePermissionsMatrixStore();

onMounted(() => {
  if (matrixStore.tree.length === 0) {
    void matrixStore.fetchMatrix();
  }
});
</script>

<template>
  <div class="roles-matrix-card" dir="rtl" data-testid="roles-permissions-matrix-card">
    <!-- Header Section -->
    <div class="matrix-header">
      <div class="header-main-info">
        <div class="matrix-header-badge">
          <ShieldCheck class="w-5 h-5 text-primary" />
        </div>
        <div>
          <h2 class="matrix-title">ماتریس نقش‌ها و سطوح دسترسی</h2>
        </div>
      </div>

      <div class="header-actions">
        <button
          type="button"
          class="btn-save-matrix"
          :disabled="matrixStore.saving || !matrixStore.hasUnsavedChanges"
          data-testid="btn-save-matrix"
          @click="matrixStore.saveMatrix"
        >
          <q-spinner v-if="matrixStore.saving" size="18px" class="ml-1" />
          <Save v-else class="w-4 h-4 ml-1" />
          <span>{{ matrixStore.saving ? 'در حال ذخیره‌سازی...' : 'ذخیره تغییرات ماتریس' }}</span>
          <span v-if="matrixStore.hasUnsavedChanges && !matrixStore.saving" class="unsaved-dot" title="تغییرات ذخیره‌نشده" />
        </button>
      </div>
    </div>

    <!-- Filter & Search Toolbar -->
    <div class="matrix-toolbar">
      <div class="search-box">
        <Search class="search-icon w-4 h-4" />
        <input
          v-model="matrixStore.searchQuery"
          type="text"
          placeholder="جستجو در عناوین منو، کدها یا ثوابت..."
          class="search-input"
          data-testid="matrix-search-input"
        />
      </div>

      <div class="toolbar-controls">
        <div class="filter-type-group">
          <Filter class="w-3.5 h-3.5 text-muted-foreground ml-1" />
          <button
            type="button"
            class="filter-pill"
            :class="{ 'is-active': matrixStore.filterType === 'all' }"
            @click="matrixStore.filterType = 'all'"
          >
            همه
          </button>
          <button
            type="button"
            class="filter-pill"
            :class="{ 'is-active': matrixStore.filterType === 'menu' }"
            @click="matrixStore.filterType = 'menu'"
          >
            منوها و صفحات
          </button>
          <button
            type="button"
            class="filter-pill"
            :class="{ 'is-active': matrixStore.filterType === 'constant' }"
            @click="matrixStore.filterType = 'constant'"
          >
            تعاریف و ثوابت
          </button>
        </div>

        <div class="tree-controls">
          <button
            type="button"
            class="btn-tool"
            title="باز کردن تمام شاخه‌ها"
            @click="matrixStore.expandAll"
          >
            <Maximize2 class="w-3.5 h-3.5 ml-1" />
            <span>گسترش همه</span>
          </button>
          <button
            type="button"
            class="btn-tool"
            title="بستن تمام شاخه‌ها"
            @click="matrixStore.collapseAll"
          >
            <Minimize2 class="w-3.5 h-3.5 ml-1" />
            <span>جمع‌کردن</span>
          </button>
        </div>
      </div>
    </div>

    <!-- Loading State -->
    <div v-if="matrixStore.loading" class="matrix-loading-box">
      <q-spinner-dots size="48px" color="primary" />
      <span class="mt-2 text-sm text-muted">در حال بارگذاری ساختار درختی و دسترسی‌ها...</span>
    </div>

    <!-- Error State -->
    <div v-else-if="matrixStore.error" class="matrix-error-box">
      <AlertCircle class="w-6 h-6 text-destructive ml-2" />
      <span>{{ matrixStore.error }}</span>
      <button type="button" class="btn-retry ml-4" @click="matrixStore.fetchMatrix">تلاش مجدد</button>
    </div>

    <!-- Tree Table View -->
    <div v-else class="matrix-table-container" role="region" aria-label="ماتریس سطوح دسترسی" tabindex="0">
      <table class="matrix-table">
        <thead>
          <tr>
            <th class="th-node text-right">ساختار درختی منوها، صفحات و ثوابت پایه</th>
            <th class="th-role text-center">
              <div class="th-role-content">
                <span class="role-name">مدیر ارشد سامانه</span>
                <span class="role-tag tag-admin">Admin</span>
              </div>
            </th>
            <th class="th-role text-center">
              <div class="th-role-content">
                <span class="role-name">کاربر اتاق اصناف</span>
                <span class="role-tag tag-room">Room</span>
              </div>
            </th>
            <th class="th-role text-center">
              <div class="th-role-content">
                <span class="role-name">کاربر اتحادیه صنفی</span>
                <span class="role-tag tag-union">Union</span>
              </div>
            </th>
            <th class="th-role text-center">
              <div class="th-role-content">
                <span class="role-name">بازرس میدانی</span>
                <span class="role-tag tag-inspector">Inspector</span>
              </div>
            </th>
          </tr>
        </thead>
        <tbody>
          <MatrixTreeRow
            v-for="row in matrixStore.flattenedRows"
            :key="row.node.id"
            :row="row"
            @toggle-expand="matrixStore.toggleExpand"
            @toggle-permission="matrixStore.togglePermission"
          />
          <tr v-if="matrixStore.flattenedRows.length === 0">
            <td colspan="5" class="empty-state-cell">
              <CheckCircle2 class="w-8 h-8 text-muted mb-2" />
              <p>هیچ بخشی مطابق با عبارت جستجو یا فیلتر انتخابی یافت نشد.</p>
            </td>
          </tr>
        </tbody>
      </table>
    </div>
  </div>
</template>

<style scoped>
.roles-matrix-card {
  display: flex;
  flex-direction: column;
  gap: 1.25rem;
  width: 100%;
  background-color: var(--card, #111827);
  border: 1px solid var(--border, #1e293b);
  border-radius: var(--radius-xl, 1rem);
  padding: 1.5rem;
  box-shadow: var(--shadow-sm, 0 1px 2px 0 rgba(0, 0, 0, 0.05));
}

.matrix-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  flex-wrap: wrap;
}

.header-main-info {
  display: flex;
  align-items: center;
  gap: 0.75rem;
}

.matrix-header-badge {
  display: grid;
  place-items: center;
  width: 2.75rem;
  height: 2.75rem;
  border-radius: var(--radius-lg, 0.75rem);
  background-color: rgba(59, 130, 246, 0.12);
}

.matrix-title {
  margin: 0;
  font-size: 1.125rem;
  font-weight: 700;
  color: var(--foreground, #f8fafc);
}

.btn-save-matrix {
  position: relative;
  display: inline-flex;
  align-items: center;
  gap: 0.375rem;
  padding: 0.55rem 1.25rem;
  border-radius: var(--radius-md, 0.5rem);
  border: none;
  background-color: var(--primary, #3b82f6);
  color: #ffffff;
  font-size: 0.84375rem;
  font-weight: 600;
  cursor: pointer;
  transition: opacity 0.15s ease;

  &:hover:not(:disabled) {
    opacity: 0.9;
  }

  &:disabled {
    opacity: 0.45;
    cursor: not-allowed;
  }
}

.unsaved-dot {
  position: absolute;
  top: -3px;
  right: -3px;
  width: 10px;
  height: 10px;
  border-radius: 50%;
  background-color: #ef4444;
  border: 2px solid var(--card, #111827);
  animation: pulse 1.5s infinite;
}

@keyframes pulse {
  0%, 100% { transform: scale(1); opacity: 1; }
  50% { transform: scale(1.3); opacity: 0.75; }
}

.matrix-toolbar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  flex-wrap: wrap;
  padding: 0.75rem 1rem;
  background-color: var(--muted, #1e293b);
  border-radius: var(--radius-lg, 0.75rem);
  border: 1px solid var(--border, #1e293b);
}

.search-box {
  position: relative;
  display: flex;
  align-items: center;
  flex: 1 1 16rem;
  max-width: 24rem;
}

.search-icon {
  position: absolute;
  right: 0.75rem;
  color: var(--muted-foreground, #94a3b8);
  pointer-events: none;
}

.search-input {
  width: 100%;
  padding-block: 0.45rem;
  padding-inline-start: 1rem;
  padding-inline-end: 2.25rem;
  border-radius: var(--radius-md, 0.375rem);
  border: 1px solid var(--border, #1e293b);
  background-color: var(--background, #090d16);
  color: var(--foreground, #f8fafc);
  font-size: 0.8125rem;
  outline: none;

  &:focus {
    border-color: var(--primary, #3b82f6);
  }
}

.toolbar-controls {
  display: flex;
  align-items: center;
  gap: 1rem;
  flex-wrap: wrap;
}

.filter-type-group {
  display: flex;
  align-items: center;
  gap: 0.25rem;
  background-color: var(--background, #090d16);
  padding: 0.2rem;
  border-radius: var(--radius-md, 0.375rem);
  border: 1px solid var(--border, #1e293b);
}

.filter-pill {
  padding: 0.3rem 0.65rem;
  font-size: 0.75rem;
  font-weight: 500;
  border-radius: var(--radius-sm, 0.25rem);
  color: var(--muted-foreground, #94a3b8);
  background: transparent;
  border: none;
  cursor: pointer;
  transition: all 0.15s ease;

  &.is-active {
    background-color: var(--primary, #3b82f6);
    color: #ffffff;
    font-weight: 600;
  }
}

.tree-controls {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.btn-tool {
  display: inline-flex;
  align-items: center;
  gap: 0.25rem;
  padding: 0.35rem 0.65rem;
  border-radius: var(--radius-md, 0.375rem);
  border: 1px solid var(--border, #1e293b);
  background-color: var(--card, #111827);
  color: var(--foreground, #f8fafc);
  font-size: 0.75rem;
  font-weight: 500;
  cursor: pointer;

  &:hover {
    background-color: rgba(255, 255, 255, 0.05);
  }
}

.matrix-loading-box,
.matrix-error-box {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  padding: 3rem 1rem;
}

.matrix-error-box {
  color: var(--destructive, #ef4444);
  flex-direction: row;
}

.btn-retry {
  padding: 0.35rem 0.85rem;
  border-radius: var(--radius-md, 0.375rem);
  background-color: var(--primary, #3b82f6);
  color: #fff;
  border: none;
  font-size: 0.8125rem;
  cursor: pointer;
}

.matrix-table-container {
  width: 100%;
  overflow-x: auto;
  border: 1px solid var(--border, #1e293b);
  border-radius: var(--radius-lg, 0.75rem);
  background-color: var(--card, #111827);
}

.matrix-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 0.8125rem;

  thead tr {
    background-color: var(--muted, #1e293b);
    border-bottom: 2px solid var(--border, #1e293b);
  }

  th {
    padding: 0.875rem 1rem;
    font-weight: 600;
    color: var(--foreground, #f8fafc);
    white-space: nowrap;
    position: sticky;
    top: 0;
    z-index: 1;
  }
}

.th-node {
  min-width: 22rem;
}

.th-role {
  min-width: 8rem;
  width: 15%;
}

.th-role-content {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 0.25rem;
}

.role-name {
  font-size: 0.8125rem;
  font-weight: 700;
}

.role-tag {
  font-size: 0.65rem;
  font-family: monospace;
  padding: 0.1rem 0.4rem;
  border-radius: 9999px;

  &.tag-admin { background-color: rgba(59, 130, 246, 0.15); color: #60a5fa; }
  &.tag-room { background-color: rgba(16, 185, 129, 0.15); color: #34d399; }
  &.tag-union { background-color: rgba(245, 158, 11, 0.15); color: #fbbf24; }
  &.tag-inspector { background-color: rgba(239, 68, 68, 0.15); color: #f87171; }
}

.empty-state-cell {
  text-align: center;
  padding: 3rem 1rem;
  color: var(--muted-foreground, #94a3b8);
}
</style>
