<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useQuasar } from 'quasar';
import {
  AlertTriangle,
  Building2,
  ChevronLeft,
  ChevronRight,
  Layers,
  Lock,
  MapPin,
  Pencil,
  Phone,
  Plus,
  RefreshCw,
  Search,
  Trash2,
  UserCheck,
  UserPlus,
  Users,
  X,
} from 'lucide-vue-next';
import BaseButton from 'src/components/common/BaseButton.vue';
import BaseInput from 'src/components/common/BaseInput.vue';
import PageHeader from 'src/components/gov/PageHeader.vue';
import StatCard from 'src/components/gov/StatCard.vue';
import DeleteUnionConfirmDialog from 'src/components/unions/DeleteUnionConfirmDialog.vue';
import EditUnionInfoDialog from 'src/components/unions/EditUnionInfoDialog.vue';
import UnionUserManageDialog from 'src/components/unions/UnionUserManageDialog.vue';
import { useSessionStore } from 'src/stores/session';
import { useUnionsStore } from 'src/stores/unions';
import type { UnionRegistryItem, UnionUserAccount } from 'src/types/asnaf';
import { fa, faNum } from 'src/utils/fa';

const $q = useQuasar();
const sessionStore = useSessionStore();
const unionsStore = useUnionsStore();

const PAGE_SIZE = 12;
const currentPage = ref(1);

const showDetailDialog = ref(false);
const selectedUnionId = ref<string | null>(null);

const showEditUnionDialog = ref(false);
const unionToEdit = ref<UnionRegistryItem | null>(null);

const showDeleteUnionDialog = ref(false);
const unionToDelete = ref<UnionRegistryItem | null>(null);

const showUserDialog = ref(false);
const userTargetUnionId = ref<string | null>(null);
const userToEdit = ref<UnionUserAccount | null>(null);

const togglingUserId = ref<string | null>(null);
const deletingUserId = ref<string | null>(null);

const currentRole = computed(() => sessionStore.session?.role);

const canManageUnions = computed(
  () =>
    currentRole.value === 'admin' ||
    currentRole.value === 'bossRoom' ||
    currentRole.value === 'room'
);

const canDeleteUnion = computed(
  () => currentRole.value === 'admin' || currentRole.value === 'bossRoom'
);

const myUnionId = computed<string | null>(() => {
  if (currentRole.value !== 'union') return null;
  const currentFusionUserId = sessionStore.session?.userId?.toLowerCase();
  if (!currentFusionUserId) return null;
  const ownRecord = unionsStore.unionUsers.find(
    (u) => u.fusionUserId.toLowerCase() === currentFusionUserId
  );
  return ownRecord?.unionId ?? null;
});

function canManageUnionUsers(unionId: string): boolean {
  if (canManageUnions.value) return true;
  return currentRole.value === 'union' && myUnionId.value === unionId;
}

const selectedUnion = computed<UnionRegistryItem | null>(() => {
  if (!selectedUnionId.value) return null;
  return unionsStore.getUnionById(selectedUnionId.value) ?? null;
});

const selectedUnionUsers = computed<UnionUserAccount[]>(() => {
  if (!selectedUnionId.value) return [];
  return unionsStore.getUsersForUnion(selectedUnionId.value);
});

const totalPages = computed(() =>
  Math.max(1, Math.ceil(unionsStore.filteredUnions.length / PAGE_SIZE))
);

const paginatedUnions = computed<UnionRegistryItem[]>(() => {
  const start = (currentPage.value - 1) * PAGE_SIZE;
  return unionsStore.filteredUnions.slice(start, start + PAGE_SIZE);
});

watch(
  () => [unionsStore.searchQuery, unionsStore.selectedCategoryId, unionsStore.filteredUnions.length],
  () => {
    if (currentPage.value > totalPages.value) {
      currentPage.value = 1;
    } else if (unionsStore.searchQuery || unionsStore.selectedCategoryId) {
      currentPage.value = 1;
    }
  }
);

async function loadInitialData(): Promise<void> {
  await Promise.all([
    unionsStore.fetchLookups(),
    unionsStore.fetchUnions(),
    unionsStore.fetchUnionUsers(),
  ]);
}

onMounted(() => {
  void loadInitialData();
});

async function handleRefresh(): Promise<void> {
  await loadInitialData();
}

function selectCategoryFilter(categoryId: string): void {
  unionsStore.selectedCategoryId = categoryId;
  currentPage.value = 1;
}

function openCreateUnionDialog(): void {
  if (!canManageUnions.value) return;
  unionToEdit.value = null;
  showEditUnionDialog.value = true;
}

function openEditUnionDialog(union: UnionRegistryItem): void {
  if (!canManageUnions.value) return;
  unionToEdit.value = union;
  showEditUnionDialog.value = true;
}

function openDeleteUnionDialog(union: UnionRegistryItem): void {
  if (!canDeleteUnion.value) return;
  unionToDelete.value = union;
  showDeleteUnionDialog.value = true;
}

function openUnionDetail(union: UnionRegistryItem): void {
  selectedUnionId.value = union.id;
  showDetailDialog.value = true;
  void unionsStore.fetchUnionUsers(union.id);
}

function openAddUserDialog(unionId: string): void {
  if (!canManageUnionUsers(unionId)) return;
  userTargetUnionId.value = unionId;
  userToEdit.value = null;
  showUserDialog.value = true;
}

function openEditUserDialog(usr: UnionUserAccount): void {
  if (!canManageUnionUsers(usr.unionId)) return;
  userTargetUnionId.value = usr.unionId;
  userToEdit.value = usr;
  showUserDialog.value = true;
}

async function handleToggleUserStatus(usr: UnionUserAccount): Promise<void> {
  if (!canManageUnionUsers(usr.unionId) || togglingUserId.value) return;
  togglingUserId.value = usr.id;
  try {
    await unionsStore.toggleUnionUserStatus(usr.id);
    $q.notify({
      type: 'positive',
      message: `وضعیت حساب «${usr.fullName}» به ${usr.isActive ? 'غیرفعال' : 'فعال'} تغییر یافت.`,
      position: 'top',
    });
  } catch (err) {
    $q.notify({
      type: 'negative',
      message: err instanceof Error ? err.message : 'خطا در تغییر وضعیت کاربر اتحادیه',
      position: 'top',
    });
  } finally {
    togglingUserId.value = null;
  }
}

function handleQuickDeleteUser(usr: UnionUserAccount): void {
  if (!canManageUnionUsers(usr.unionId) || deletingUserId.value) return;

  $q.dialog({
    title: 'تایید حذف کاربر اتحادیه',
    message: `آیا از حذف دائمی حساب کاربری «${usr.fullName}» (${usr.username}) اطمینان دارید؟`,
    ok: {
      label: 'حذف کاربر',
      color: 'negative',
      unelevated: true,
    },
    cancel: {
      label: 'انصراف',
      flat: true,
    },
    persistent: true,
  }).onOk(() => {
    void executeDeleteUser(usr);
  });
}

async function executeDeleteUser(usr: UnionUserAccount): Promise<void> {
  deletingUserId.value = usr.id;
  try {
    await unionsStore.deleteUnionUser(usr.id);
    $q.notify({
      type: 'positive',
      message: `کاربر «${usr.fullName}» با موفقیت حذف شد.`,
      position: 'top',
    });
  } catch (err) {
    $q.notify({
      type: 'negative',
      message: err instanceof Error ? err.message : 'خطا در حذف کاربر اتحادیه',
      position: 'top',
    });
  } finally {
    deletingUserId.value = null;
  }
}

function handleUnionDeleted(deletedId: string): void {
  if (selectedUnionId.value === deletedId) {
    showDetailDialog.value = false;
    selectedUnionId.value = null;
  }
}

function goToPage(page: number): void {
  if (page < 1 || page > totalPages.value) return;
  currentPage.value = page;
}
</script>

<template>
  <div class="unions-page" data-testid="unions-management-page">
    <PageHeader title="مدیریت اتحادیه‌های صنفی اهواز">
      <div class="header-actions">
        <BaseButton
          variant="secondary"
          :icon="RefreshCw"
          label="به‌روزرسانی"
          :loading="unionsStore.loadingUnions"
          test-id="btn-refresh-unions"
          @click="handleRefresh"
        />
        <BaseButton
          v-if="canManageUnions"
          variant="primary"
          :icon="Plus"
          label="تعریف اتحادیه جدید"
          test-id="btn-create-union-header"
          @click="openCreateUnionDialog"
        />
      </div>
    </PageHeader>

    <!-- Dynamic KPI Overview -->
    <div class="kpi-grid" data-testid="unions-kpi-grid">
      <StatCard
        label="کل اتحادیه‌های ثبت‌شده"
        :value="unionsStore.totalUnions"
        :icon="Building2"
        tone="primary"
      />
      <StatCard
        v-for="cat in unionsStore.categoryCounts"
        :key="cat.lookup.id"
        :label="cat.lookup.title"
        :value="cat.count"
        :icon="Layers"
        tone="success"
      />
      <StatCard
        label="کاربران فعال و ثبت‌شده"
        :value="unionsStore.totalUsers"
        :icon="Users"
        tone="accent"
      />
    </div>

    <!-- Filter & Search Bar -->
    <div class="toolbar-card shadow-card">
      <div class="category-pills" role="tablist" aria-label="فیلتر بر اساس رسته صنفی">
        <button
          type="button"
          class="filter-pill"
          :class="{ active: unionsStore.selectedCategoryId === 'all' }"
          data-testid="filter-category-all"
          @click="selectCategoryFilter('all')"
        >
          <span>همه اتحادیه‌ها</span>
          <span class="pill-count">{{ fa(unionsStore.totalUnions) }}</span>
        </button>

        <button
          v-for="cat in unionsStore.categoryCounts"
          :key="cat.lookup.id"
          type="button"
          class="filter-pill"
          :class="{ active: unionsStore.selectedCategoryId === cat.lookup.id }"
          :data-testid="`filter-category-${cat.lookup.id}`"
          @click="selectCategoryFilter(cat.lookup.id)"
        >
          <span>{{ cat.lookup.title }}</span>
          <span class="pill-count">{{ fa(cat.count) }}</span>
        </button>
      </div>

      <div class="search-box-wrap">
        <BaseInput
          v-model="unionsStore.searchQuery"
          normalize-mode="persian"
          :prefix-icon="Search"
          test-id="input-search-unions"
        />
      </div>
    </div>

    <!-- Loading / Error / Empty / Data States -->
    <div
      v-if="unionsStore.loadingUnions && unionsStore.unions.length === 0"
      class="state-box shadow-card"
      data-testid="unions-loading-state"
    >
      <q-spinner-dots color="primary" size="2.5rem" />
      <p class="state-title">در حال دریافت اطلاعات اتحادیه‌ها از سرور...</p>
    </div>

    <div
      v-else-if="unionsStore.fetchError && unionsStore.unions.length === 0"
      class="state-box error shadow-card"
      data-testid="unions-error-state"
    >
      <AlertTriangle class="state-icon" />
      <p class="state-title">{{ unionsStore.fetchError }}</p>
      <BaseButton
        variant="primary"
        :icon="RefreshCw"
        label="تلاش مجدد"
        test-id="btn-retry-unions"
        @click="handleRefresh"
      />
    </div>

    <div
      v-else-if="paginatedUnions.length === 0"
      class="state-box shadow-card"
      data-testid="unions-empty-state"
    >
      <Building2 class="state-icon muted" />
      <p class="state-title">هیچ اتحادیه‌ای با فیلترهای انتخاب‌شده یافت نشد.</p>
      <BaseButton
        v-if="canManageUnions && unionsStore.unions.length === 0"
        variant="primary"
        :icon="Plus"
        label="ثبت اولین اتحادیه"
        test-id="btn-empty-create-union"
        @click="openCreateUnionDialog"
      />
    </div>

    <template v-else>
      <div class="unions-grid" data-testid="unions-cards-grid">
        <article
          v-for="union in paginatedUnions"
          :key="union.id"
          class="union-card shadow-card"
          :class="{ 'is-disabled': union.disabled }"
          :data-testid="`union-card-${union.id}`"
        >
          <div class="card-top">
            <div class="union-title-row">
              <div class="union-avatar">
                <Building2 class="avatar-icon" />
              </div>
              <div class="title-meta">
                <h2 class="union-name">{{ union.name }}</h2>
                <div class="badges-row">
                  <span class="category-badge">
                    {{ union.categoryTitle || 'بدون رسته' }}
                  </span>
                  <span v-if="union.disabled" class="status-badge disabled">غیرفعال</span>
                </div>
              </div>
            </div>
          </div>

          <div class="union-details-list">
            <div class="detail-row">
              <UserCheck class="detail-icon" />
              <span class="detail-label">رئیس اتحادیه:</span>
              <span class="detail-value">{{ union.presidentName || 'ثبت نشده' }}</span>
            </div>
            <div class="detail-row">
              <Phone class="detail-icon" />
              <span class="detail-label">تلفن تماس:</span>
              <span class="detail-value ltr-value">{{ union.phone || 'ثبت نشده' }}</span>
            </div>
            <div class="detail-row detail-row--address">
              <MapPin class="detail-icon" />
              <span class="detail-label">نشانی:</span>
              <span class="detail-value address-full">
                {{ union.address || 'ثبت نشده' }}
              </span>
            </div>
          </div>

          <div class="metrics-strip">
            <div class="metric-cell">
              <span class="metric-value">{{ faNum(union.activeMembersCount) }}</span>
              <span class="metric-label">واحد صنفی</span>
            </div>
            <div class="metric-cell warning">
              <span class="metric-value">{{ faNum(union.activeWarningsCount) }}</span>
              <span class="metric-label">اخطار فعال</span>
            </div>
            <div class="metric-cell danger">
              <span class="metric-value">{{ faNum(union.sealedCount) }}</span>
              <span class="metric-label">پلمب‌شده</span>
            </div>
            <div class="metric-cell accent">
              <span class="metric-value">{{ faNum(union.usersCount) }}</span>
              <span class="metric-label">کاربر سامانه</span>
            </div>
          </div>

          <div class="card-actions">
            <BaseButton
              variant="soft-primary"
              size="sm"
              :icon="Users"
              label="جزئیات و کاربران"
              :test-id="`btn-detail-${union.id}`"
              @click="openUnionDetail(union)"
            />

            <div v-if="canManageUnions" class="icon-actions">
              <BaseButton
                variant="secondary"
                size="sm"
                :icon="Pencil"
                title="ویرایش مشخصات اتحادیه"
                :test-id="`btn-edit-union-${union.id}`"
                @click="openEditUnionDialog(union)"
              />
              <BaseButton
                v-if="canDeleteUnion"
                variant="soft-danger"
                size="sm"
                :icon="Trash2"
                title="حذف اتحادیه"
                :test-id="`btn-delete-union-${union.id}`"
                @click="openDeleteUnionDialog(union)"
              />
            </div>
          </div>
        </article>
      </div>

      <!-- Pagination -->
      <div v-if="totalPages > 1" class="pagination-bar" data-testid="unions-pagination">
        <BaseButton
          variant="secondary"
          size="sm"
          :icon="ChevronRight"
          label="صفحه قبل"
          :disable="currentPage <= 1"
          test-id="btn-prev-page"
          @click="goToPage(currentPage - 1)"
        />
        <span class="page-indicator">
          صفحه {{ fa(currentPage) }} از {{ fa(totalPages) }}
        </span>
        <BaseButton
          variant="secondary"
          size="sm"
          :icon="ChevronLeft"
          label="صفحه بعد"
          :disable="currentPage >= totalPages"
          test-id="btn-next-page"
          @click="goToPage(currentPage + 1)"
        />
      </div>
    </template>

    <!-- Union Detail & Users Modal -->
    <q-dialog v-model="showDetailDialog">
      <div v-if="selectedUnion" class="detail-modal-card" data-testid="union-detail-dialog">
        <div class="detail-header">
          <div class="detail-title-group">
            <div class="detail-icon-wrap">
              <Building2 class="detail-header-icon" />
            </div>
            <div>
              <h2 class="detail-title">{{ selectedUnion.name }}</h2>
              <div class="detail-badges">
                <span class="category-badge">
                  {{ selectedUnion.categoryTitle || 'بدون رسته' }}
                </span>
                <span v-if="selectedUnion.disabled" class="status-badge disabled">غیرفعال</span>
              </div>
            </div>
          </div>

          <div class="detail-header-actions">
            <BaseButton
              v-if="canManageUnions"
              variant="secondary"
              size="sm"
              :icon="Pencil"
              label="ویرایش اتحادیه"
              test-id="btn-detail-edit-union"
              @click="openEditUnionDialog(selectedUnion)"
            />
            <BaseButton
              variant="ghost"
              size="xs"
              :icon="X"
              test-id="btn-close-union-detail"
              @click="showDetailDialog = false"
            />
          </div>
        </div>

        <div class="detail-body">
          <div class="info-summary-grid">
            <div class="info-tile">
              <span class="tile-label">رئیس اتحادیه</span>
              <span class="tile-value">{{ selectedUnion.presidentName || 'ثبت نشده' }}</span>
            </div>
            <div class="info-tile">
              <span class="tile-label">تلفن تماس</span>
              <span class="tile-value ltr-value">{{ selectedUnion.phone || 'ثبت نشده' }}</span>
            </div>
            <div class="info-tile">
              <span class="tile-label">واحدهای صنفی</span>
              <span class="tile-value">{{ faNum(selectedUnion.activeMembersCount) }} واحد</span>
            </div>
            <div class="info-tile">
              <span class="tile-label">اخطارها / پلمب‌ها</span>
              <span class="tile-value">
                {{ faNum(selectedUnion.activeWarningsCount) }} اخطار /
                {{ faNum(selectedUnion.sealedCount) }} پلمب
              </span>
            </div>
            <div class="info-tile full-width">
              <span class="tile-label">نشانی دفتر اتحادیه</span>
              <span class="tile-value">{{ selectedUnion.address || 'ثبت نشده' }}</span>
            </div>
          </div>

          <div class="users-section">
            <div class="users-section-header">
              <div>
                <h3 class="users-section-title">کاربران و اپراتورهای اتحادیه</h3>
              </div>
              <BaseButton
                v-if="canManageUnionUsers(selectedUnion.id)"
                variant="primary"
                size="sm"
                :icon="UserPlus"
                label="افزودن کاربر جدید"
                test-id="btn-add-union-user"
                @click="openAddUserDialog(selectedUnion.id)"
              />
            </div>

            <div v-if="unionsStore.loadingUsers && selectedUnionUsers.length === 0" class="users-loading">
              <q-spinner-dots color="primary" size="1.8rem" />
              <span>در حال بارگذاری لیست کاربران...</span>
            </div>

            <div v-else-if="selectedUnionUsers.length === 0" class="users-empty" data-testid="union-users-empty">
              <Lock class="empty-lock-icon" />
              <span>هنوز هیچ کاربری برای این اتحادیه تعریف نشده است.</span>
            </div>

            <div v-else class="users-list" data-testid="union-users-list">
              <div
                v-for="usr in selectedUnionUsers"
                :key="usr.id"
                class="user-row-card"
                :data-testid="`union-user-row-${usr.id}`"
              >
                <div class="user-main-info">
                  <div class="user-name-line">
                    <span class="user-full-name">{{ usr.fullName }}</span>
                    <span class="user-role-badge" :class="{ 'badge-all-unions': usr.isAllUnions }">
                      {{ usr.isAllUnions ? 'بازرس کلیه اتحادیه‌ها' : usr.roleTitle }}
                    </span>
                    <span
                      class="user-status-badge"
                      :class="usr.isActive ? 'active' : 'inactive'"
                    >
                      {{ usr.isActive ? 'فعال' : 'غیرفعال' }}
                    </span>
                  </div>

                  <div class="user-meta-line">
                    <span class="meta-chip ltr-value">@{{ usr.username }}</span>
                    <span class="meta-chip ltr-value">{{ usr.phoneNumber }}</span>
                    <span class="meta-chip ltr-value">کد ملی: {{ usr.nationalCode }}</span>
                  </div>
                </div>

                <div v-if="canManageUnionUsers(selectedUnion.id)" class="user-row-actions">
                  <BaseButton
                    v-if="canManageUnions || !usr.isAllUnions"
                    :variant="usr.isActive ? 'success-pill' : 'neutral-pill'"
                    size="xs"
                    :loading="togglingUserId === usr.id"
                    :label="usr.isActive ? 'فعال' : 'غیرفعال'"
                    :test-id="`btn-toggle-union-user-${usr.id}`"
                    @click="handleToggleUserStatus(usr)"
                  />
                  <BaseButton
                    v-if="canManageUnions || !usr.isAllUnions"
                    variant="secondary"
                    size="xs"
                    :icon="Pencil"
                    label="ویرایش"
                    :test-id="`btn-edit-union-user-${usr.id}`"
                    @click="openEditUserDialog(usr)"
                  />
                  <BaseButton
                    v-if="canManageUnions || !usr.isAllUnions"
                    variant="soft-danger"
                    size="xs"
                    :icon="Trash2"
                    title="حذف کاربر"
                    :loading="deletingUserId === usr.id"
                    :test-id="`btn-delete-union-user-${usr.id}`"
                    @click="handleQuickDeleteUser(usr)"
                  />
                  <span v-else class="global-inspector-tag">
                    بازرس سراسری سامانه
                  </span>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </q-dialog>

    <!-- Modals -->
    <EditUnionInfoDialog
      v-model="showEditUnionDialog"
      :union="unionToEdit"
    />

    <DeleteUnionConfirmDialog
      v-model="showDeleteUnionDialog"
      :union="unionToDelete"
      @deleted="handleUnionDeleted"
    />

    <UnionUserManageDialog
      v-model="showUserDialog"
      :union-id="userTargetUnionId"
      :union-name="userTargetUnionId ? unionsStore.getUnionById(userTargetUnionId)?.name : undefined"
      :editing-user="userToEdit"
    />
  </div>
</template>

<style scoped lang="scss">
.unions-page {
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
  max-width: 80rem;
  margin-inline: auto;
  width: 100%;
}

.header-actions {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  flex-wrap: wrap;
}

.kpi-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(210px, 1fr));
  gap: 0.875rem;
}

.toolbar-card {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 0.875rem;
  padding: 0.875rem 1rem;
  border-radius: var(--radius-xl);
  border: 1px solid var(--border);
  background-color: var(--card);
}

.category-pills {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.5rem;
}

.filter-pill {
  display: inline-flex;
  align-items: center;
  gap: 0.45rem;
  padding: 0.42rem 0.85rem;
  border-radius: 9999px;
  border: 1px solid var(--border);
  background-color: var(--background);
  color: var(--foreground);
  font-family: inherit;
  font-size: 0.8rem;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover {
    border-color: var(--primary);
  }

  &.active {
    background-color: var(--primary);
    border-color: var(--primary);
    color: var(--primary-foreground);

    .pill-count {
      background-color: rgba(255, 255, 255, 0.22);
      color: var(--primary-foreground);
    }
  }

  .pill-count {
    padding: 0.08rem 0.45rem;
    border-radius: 9999px;
    background-color: var(--muted);
    color: var(--muted-foreground);
    font-size: 0.72rem;
    font-weight: 700;
  }
}

.search-box-wrap {
  width: min(360px, 100%);
}

.state-box {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 0.75rem;
  padding: 3rem 1.5rem;
  border-radius: var(--radius-xl);
  border: 1px solid var(--border);
  background-color: var(--card);
  text-align: center;

  &.error {
    border-color: oklch(from var(--destructive) l c h / 40%);
    color: var(--destructive);
  }

  .state-icon {
    width: 2.5rem;
    height: 2.5rem;

    &.muted {
      color: var(--muted-foreground);
    }
  }

  .state-title {
    margin: 0;
    font-size: 0.92rem;
    font-weight: 600;
  }
}

.unions-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(330px, 1fr));
  gap: 1rem;
}

.union-card {
  display: flex;
  flex-direction: column;
  gap: 0.875rem;
  padding: 1.05rem;
  border-radius: var(--radius-xl);
  border: 1px solid var(--border);
  background-color: var(--card);
  transition: transform 0.15s ease, box-shadow 0.15s ease, border-color 0.15s ease;

  &:hover {
    border-color: oklch(from var(--primary) l c h / 45%);
    transform: translateY(-2px);
  }

  &.is-disabled {
    opacity: 0.75;
  }
}

.union-title-row {
  display: flex;
  align-items: flex-start;
  gap: 0.75rem;
}

.union-avatar {
  display: grid;
  place-items: center;
  width: 2.5rem;
  height: 2.5rem;
  border-radius: var(--radius-md);
  background-color: oklch(from var(--primary) l c h / 12%);
  color: var(--primary);
  flex-shrink: 0;

  .avatar-icon {
    width: 1.25rem;
    height: 1.25rem;
  }
}

.title-meta {
  flex: 1 1 auto;
  min-width: 0;
}

.union-name {
  margin: 0 0 0.35rem;
  font-size: 0.95rem;
  font-weight: 700;
  line-height: 1.4;
  color: var(--foreground);
}

.badges-row,
.detail-badges {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.35rem;
}

.category-badge {
  display: inline-flex;
  align-items: center;
  padding: 0.15rem 0.55rem;
  border-radius: 9999px;
  font-size: 0.72rem;
  font-weight: 700;
  background-color: oklch(from var(--primary) l c h / 12%);
  color: var(--primary);
}

.status-badge.disabled {
  display: inline-flex;
  align-items: center;
  padding: 0.15rem 0.55rem;
  border-radius: 9999px;
  font-size: 0.72rem;
  font-weight: 700;
  background-color: oklch(from var(--destructive) l c h / 12%);
  color: var(--destructive);
}

.union-details-list {
  display: flex;
  flex-direction: column;
  gap: 0.45rem;
  font-size: 0.8rem;
}

.detail-row {
  display: flex;
  align-items: center;
  gap: 0.4rem;
  min-width: 0;

  &.detail-row--address {
    align-items: flex-start;

    .detail-icon,
    .detail-label {
      margin-block-start: 0.15rem;
    }
  }

  .detail-icon {
    width: 0.9rem;
    height: 0.9rem;
    color: var(--muted-foreground);
    flex-shrink: 0;
  }

  .detail-label {
    color: var(--muted-foreground);
    flex-shrink: 0;
  }

  .detail-value {
    color: var(--foreground);
    font-weight: 600;
    min-width: 0;
  }

  .address-full {
    white-space: normal;
    overflow-wrap: anywhere;
    line-height: 1.55;
  }
}

.ltr-value {
  direction: ltr;
  unicode-bidi: plaintext;
}

.metrics-strip {
  display: grid;
  grid-template-columns: repeat(4, 1fr);
  gap: 0.4rem;
  padding: 0.65rem 0.5rem;
  border-radius: var(--radius-md);
  background-color: var(--muted);
  border: 1px solid var(--border);
  text-align: center;

  .metric-cell {
    display: flex;
    flex-direction: column;
    gap: 0.1rem;
  }

  .metric-value {
    font-size: 0.9rem;
    font-weight: 800;
    color: var(--foreground);
  }

  .metric-label {
    font-size: 0.68rem;
    color: var(--muted-foreground);
  }

  .metric-cell.warning .metric-value {
    color: var(--warning);
  }

  .metric-cell.danger .metric-value {
    color: var(--destructive);
  }

  .metric-cell.accent .metric-value {
    color: var(--primary);
  }
}

.card-actions {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.5rem;
  margin-block-start: auto;
  padding-block-start: 0.35rem;
  border-block-start: 1px solid var(--border);

  .icon-actions {
    display: flex;
    align-items: center;
    gap: 0.35rem;
  }
}

.pagination-bar {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 0.875rem;
  padding: 0.5rem 0 1rem;

  .page-indicator {
    font-size: 0.82rem;
    font-weight: 700;
    color: var(--muted-foreground);
  }
}

/* Detail Modal */
.detail-modal-card {
  width: min(820px, 96vw);
  max-height: 90vh;
  background-color: var(--card);
  color: var(--card-foreground);
  border-radius: var(--radius-xl);
  border: 1px solid var(--border);
  box-shadow: 0 24px 60px rgba(0, 0, 0, 0.25);
  overflow: hidden;
  display: flex;
  flex-direction: column;
}

.detail-header {
  flex-shrink: 0;
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 0.75rem;
  padding: 1rem 1.25rem;
  border-block-end: 1px solid var(--border);

  .detail-title-group {
    display: flex;
    align-items: center;
    gap: 0.75rem;
  }

  .detail-icon-wrap {
    display: grid;
    place-items: center;
    width: 2.5rem;
    height: 2.5rem;
    border-radius: var(--radius-md);
    background-color: oklch(from var(--primary) l c h / 12%);
    color: var(--primary);
    flex-shrink: 0;
  }

  .detail-header-icon {
    width: 1.35rem;
    height: 1.35rem;
  }

  .detail-title {
    margin: 0 0 0.25rem;
    font-size: 1.05rem;
    font-weight: 800;
    color: var(--foreground);
  }

  .detail-header-actions {
    display: flex;
    align-items: center;
    gap: 0.5rem;
  }
}

.detail-body {
  flex: 1 1 auto;
  overflow-y: auto;
  overscroll-behavior: contain;
  padding: 1.25rem;
  display: flex;
  flex-direction: column;
  gap: 1.25rem;
}

.info-summary-grid {
  display: grid;
  grid-template-columns: repeat(2, 1fr);
  gap: 0.75rem;

  @media (max-width: 600px) {
    grid-template-columns: 1fr;
  }

  .info-tile {
    display: flex;
    flex-direction: column;
    gap: 0.25rem;
    padding: 0.75rem 0.9rem;
    border-radius: var(--radius-md);
    background-color: var(--muted);
    border: 1px solid var(--border);

    &.full-width {
      grid-column: 1 / -1;
    }

    .tile-label {
      font-size: 0.72rem;
      color: var(--muted-foreground);
    }

    .tile-value {
      font-size: 0.85rem;
      font-weight: 700;
      color: var(--foreground);
    }
  }
}

.users-section {
  display: flex;
  flex-direction: column;
  gap: 0.875rem;
}

.users-section-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 0.75rem;

  .users-section-title {
    margin: 0;
    font-size: 0.95rem;
    font-weight: 800;
    color: var(--foreground);
  }
}

.users-loading,
.users-empty {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 0.5rem;
  padding: 1.5rem;
  border-radius: var(--radius-md);
  border: 1px dashed var(--border);
  background-color: var(--muted);
  color: var(--muted-foreground);
  font-size: 0.82rem;

  .empty-lock-icon {
    width: 1.1rem;
    height: 1.1rem;
  }
}

.users-list {
  display: flex;
  flex-direction: column;
  gap: 0.65rem;
}

.user-row-card {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 0.75rem;
  padding: 0.85rem 1rem;
  border-radius: var(--radius-md);
  border: 1px solid var(--border);
  background-color: var(--background);
}

.user-main-info {
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
  min-width: 0;
}

.user-name-line {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.4rem;

  .user-full-name {
    font-size: 0.88rem;
    font-weight: 700;
    color: var(--foreground);
  }

  .user-role-badge {
    padding: 0.12rem 0.5rem;
    border-radius: 9999px;
    font-size: 0.72rem;
    font-weight: 700;
    background-color: oklch(from var(--primary) l c h / 12%);
    color: var(--primary);

    &.badge-all-unions {
      background-color: rgba(99, 102, 241, 0.15);
      color: #6366f1;
      border: 1px solid rgba(99, 102, 241, 0.25);
    }
  }

  .user-status-badge {
    padding: 0.12rem 0.5rem;
    border-radius: 9999px;
    font-size: 0.72rem;
    font-weight: 700;

    &.active {
      background-color: var(--success-bg);
      color: var(--success-foreground);
    }

    &.inactive {
      background-color: var(--muted);
      color: var(--muted-foreground);
    }
  }
}

.user-meta-line {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.65rem;
  font-size: 0.76rem;
  color: var(--muted-foreground);

  .meta-chip {
    display: inline-flex;
    align-items: center;
  }
}

.user-row-actions {
  display: flex;
  align-items: center;
  gap: 0.4rem;

  .global-inspector-tag {
    font-size: 0.72rem;
    color: var(--muted-foreground);
    background-color: var(--muted);
    padding: 0.2rem 0.5rem;
    border-radius: 0.375rem;
    font-weight: 600;
  }
}
</style>
