<script setup lang="ts">
import { ref, computed, watch, onMounted } from 'vue';
import { useSessionStore } from 'src/stores/session';
import { useUnionsStore } from 'src/stores/unions';
import {
  useChamberUsersStore,
  type ChamberUserAccount,
  type RoleMatrixItem,
  systemSections,
} from 'src/stores/chamberUsers';
import ChamberUserManageDialog from 'src/components/settings/ChamberUserManageDialog.vue';
import DeleteUserConfirmDialog from 'src/components/settings/DeleteUserConfirmDialog.vue';
import RoleManageDialog from 'src/components/settings/RoleManageDialog.vue';
import RolesPermissionsMatrixCard from 'src/components/settings/RolesPermissionsMatrixCard.vue';
import ConstantsManagementTab from 'src/components/settings/ConstantsManagementTab.vue';
import { roleLabels, type Role } from 'src/types/auth';
import { useQuasar } from 'quasar';
import { fa } from 'src/utils/fa';
import {
  ShieldAlert,
  ShieldCheck,
  ShieldPlus,
  Building2,
  Store,
  Layers,
  Check,
  Sparkles,
  UserPlus,
  UserCog,
  Users,
  Search,
  ExternalLink,
  Unlock,
  Lock,
  Trash2,
  Edit3,
  Plus,
  UserCheck,
} from 'lucide-vue-next';

const $q = useQuasar();
const sessionStore = useSessionStore();
const unionsStore = useUnionsStore();
const chamberUsersStore = useChamberUsersStore();

const activeTab = ref<'permissions' | 'constants'>('permissions');

// Sub-tabs in "مدیریت کاربران و نقش‌ها"
const subTab = ref<'users' | 'matrix'>('users');
const userRoleFilter = ref<'all' | 'chamber' | 'union' | 'inspector'>('all');
const userSearchQuery = ref('');

// Modals
const showChamberUserModal = ref(false);
const selectedChamberUserForEdit = ref<ChamberUserAccount | UnifiedUserItem | null>(null);

const showRoleModal = ref(false);
const selectedRoleForEdit = ref<RoleMatrixItem | null>(null);

function openCreateChamberUser(): void {
  selectedChamberUserForEdit.value = null;
  showChamberUserModal.value = true;
}

function onUserSaved(): void {
  void chamberUsersStore.fetchUnifiedUsers();
}

function openEditChamberUser(chamberUser: ChamberUserAccount): void {
  selectedChamberUserForEdit.value = chamberUser;
  showChamberUserModal.value = true;
}

function openCreateRole(): void {
  selectedRoleForEdit.value = null;
  showRoleModal.value = true;
}

function openEditRole(role: RoleMatrixItem): void {
  selectedRoleForEdit.value = role;
  showRoleModal.value = true;
}

function confirmDeleteRole(role: RoleMatrixItem): void {
  $q.dialog({
    title: 'حذف نقش از سامانه',
    message: `آیا از حذف نقش «${role.title}» و کلیه اختیارات تعیین‌شده برای آن اطمینان دارید؟`,
    ok: { label: 'حذف نقش', color: 'negative' },
    cancel: { label: 'انصراف', flat: true },
    persistent: true,
  }).onOk(() => {
    chamberUsersStore.deleteRole(role.id);
    $q.notify({
      type: 'positive',
      message: `نقش «${role.title}» با موفقیت حذف گردید.`,
      position: 'top',
    });
  });
}

export interface UnifiedUserItem {
  id: string;
  rawId: string;
  type: 'chamber' | 'union' | 'inspector';
  fullName: string;
  firstName?: string;
  lastName?: string;
  username: string;
  nationalId: string;
  mobile: string;
  role: string;
  roleTitle: string;
  org: string;
  unionId?: string | null | undefined;
  unionIds?: string[] | undefined;
  isAllUnions?: boolean | undefined;
  isActive: boolean;
  permissionsSummary: string;
  rawChamberUser?: ChamberUserAccount;
}

const showDeleteUserModal = ref(false);
const userPendingDelete = ref<UnifiedUserItem | null>(null);
const deleteModalRef = ref<{ resetLoading: () => void } | null>(null);
const isDeletingUser = ref(false);

const userRole = computed<Role>(() => sessionStore.session?.role ?? 'inspector');
const isUnion = computed(() => userRole.value === 'union');
const isGeneral = computed(() => userRole.value === 'general');
const isAdmin = computed(() => userRole.value === 'admin');
const isBossRoom = computed(() => userRole.value === 'bossRoom');
const isRoom = computed(() => userRole.value === 'room');
const canAccessUsersAndRoles = computed(() => isAdmin.value || isBossRoom.value || isRoom.value);
const canManageConstants = computed(() => isAdmin.value || isBossRoom.value || isGeneral.value || isRoom.value);

function openEditUser(u: UnifiedUserItem): void {
  if (!isAdmin.value && u.role === 'admin') {
    $q.notify({
      type: 'negative',
      message: 'کاربران اتاق اصناف اجازه ویرایش حساب مدیر سامانه را ندارند.',
      position: 'top',
    });
    return;
  }
  if (isRoom.value && (u.role === 'bossRoom' || u.role === 'bossroom')) {
    $q.notify({
      type: 'negative',
      message: 'کاربر اتاق اصناف اجازه ویرایش حساب مدیر اتاق اصناف را ندارد.',
      position: 'top',
    });
    return;
  }
  selectedChamberUserForEdit.value = u;
  showChamberUserModal.value = true;
}

function confirmDeleteUser(u: UnifiedUserItem): void {
  if (!isAdmin.value && !isBossRoom.value) {
    $q.notify({
      type: 'negative',
      message: 'تنها مدیر سامانه و مدیر اتاق اصناف مجاز به حذف کاربران می‌باشند.',
      position: 'top',
    });
    return;
  }
  if (!isAdmin.value && u.role === 'admin') {
    $q.notify({
      type: 'negative',
      message: 'مدیر اتاق اصناف اجازه حذف حساب مدیر سامانه را ندارد.',
      position: 'top',
    });
    return;
  }
  isDeletingUser.value = false;
  deleteModalRef.value?.resetLoading();
  userPendingDelete.value = u;
  showDeleteUserModal.value = true;
}

async function handleExecuteDeleteUser(u: UnifiedUserItem): Promise<void> {
  if (isDeletingUser.value) return;
  isDeletingUser.value = true;
  try {
    await chamberUsersStore.deleteUnifiedUser(u.id);
    $q.notify({
      type: 'positive',
      message: `حساب کاربری «${u.fullName || u.username}» با موفقیت حذف گردید.`,
      position: 'top',
    });
    showDeleteUserModal.value = false;
    userPendingDelete.value = null;
  } catch (err: unknown) {
    const errorMsg =
      err && typeof err === 'object' && 'response' in err
        ? ((err as { response?: { data?: string } }).response?.data ?? 'خطا در حذف حساب کاربری.')
        : 'خطا در ارتباط با سرور هنگام حذف حساب کاربری.';
    $q.notify({
      type: 'negative',
      message: String(errorMsg),
      position: 'top',
    });
  } finally {
    isDeletingUser.value = false;
    deleteModalRef.value?.resetLoading();
  }
}

onMounted(() => {
  if (activeTab.value === 'permissions') {
    void chamberUsersStore.fetchUnifiedUsers();
  }
});

const unifiedUsers = computed<UnifiedUserItem[]>(() => {
  return chamberUsersStore.unifiedUsers
    .filter((u) => {
      // Admin accounts are strictly isolated and visible only to system admins
      if (!isAdmin.value && (u.role === 'admin' || u.id === 'admin')) {
        return false;
      }
      return true;
    })
    .map((u) => ({
      id: u.id,
      rawId: u.id,
      type: u.type,
      fullName: u.fullName,
      firstName: u.firstName,
      lastName: u.lastName,
      username: u.username,
      nationalId: u.nationalId,
      mobile: u.mobile,
      role: u.role,
      roleTitle: u.roleTitle,
      org: u.org,
      unionId: u.unionId,
      unionIds: u.unionIds,
      isAllUnions: u.isAllUnions,
      isActive: u.isActive,
      permissionsSummary: u.permissionsSummary,
    }));
});

const totalUsersCount = computed(() => unifiedUsers.value.length);
const chamberUsersCount = computed(() => unifiedUsers.value.filter((u) => u.type === 'chamber').length);
const unionUsersCount = computed(() => unifiedUsers.value.filter((u) => u.type === 'union').length);
const inspectorsCount = computed(() => unifiedUsers.value.filter((u) => u.type === 'inspector').length);

const filteredUsers = computed(() => {
  const q = userSearchQuery.value.trim().toLowerCase();
  return unifiedUsers.value.filter((u) => {
    if (userRoleFilter.value !== 'all' && u.type !== userRoleFilter.value) {
      return false;
    }
    if (!q) return true;
    return (
      u.fullName.toLowerCase().includes(q) ||
      u.username.toLowerCase().includes(q) ||
      u.nationalId.includes(q) ||
      u.mobile.includes(q) ||
      u.roleTitle.toLowerCase().includes(q) ||
      u.org.toLowerCase().includes(q)
    );
  });
});

async function toggleUserStatus(u: UnifiedUserItem): Promise<void> {
  if (!isAdmin.value && u.role === 'admin') {
    $q.notify({
      type: 'negative',
      message: 'کاربران اتاق اصناف اجازه تغییر وضعیت حساب مدیر سامانه را ندارند.',
      position: 'top',
    });
    return;
  }
  if (isRoom.value && (u.role === 'bossRoom' || u.role === 'bossroom')) {
    $q.notify({
      type: 'negative',
      message: 'کاربر اتاق اصناف اجازه تغییر وضعیت حساب مدیر اتاق اصناف را ندارد.',
      position: 'top',
    });
    return;
  }

  if (isAdmin.value && u.role === 'admin' && u.isActive) {
    const activeAdmins = chamberUsersStore.unifiedUsers.filter((usr) => usr.role === 'admin' && usr.isActive);
    if (activeAdmins.length <= 1) {
      $q.notify({
        type: 'warning',
        message: 'همواره باید حداقل یک مدیر فعال در سامانه وجود داشته باشد.',
        position: 'top',
      });
      return;
    }
  }

  try {
    const res = await chamberUsersStore.toggleUnifiedUserStatus(u.id);
    const newStatusText = res?.isActive ? 'فعال' : 'غیرفعال';
    $q.notify({
      type: 'info',
      message: `وضعیت حساب کاربری «${u.fullName}» به «${newStatusText}» تغییر یافت.`,
      position: 'top',
    });
  } catch (err: any) {
    const errorMsg = err?.response?.data?.message || err?.response?.data || 'خطا در تغییر وضعیت حساب کاربری';
    $q.notify({
      type: 'negative',
      message: String(errorMsg),
      position: 'top',
    });
  }
}

watch(
  userRole,
  () => {
    if (!canAccessUsersAndRoles.value && activeTab.value === 'permissions') {
      activeTab.value = 'constants';
    }
  },
  { immediate: true }
);
</script>

<template>
  <div class="settings-page-container" data-testid="settings-page">
    <!-- Main Settings Panel Card -->
    <div class="settings-main-card">
      <div class="tab-pane-content">
        <div class="tab-content-panel users-roles-panel">
          <!-- فهرست یکپارچه کاربران سامانه -->
          <div v-if="subTab === 'users'" class="users-directory-subview">
            <!-- Header Action Row -->
            <div class="directory-top-row">
              <div class="directory-info">
                <h4 class="subview-title">مدیریت کاربران سامانه</h4>
              </div>
              <button
                type="button"
                class="btn-add-chamber-user"
                @click="openCreateChamberUser"
                data-testid="btn-add-chamber-user"
              >
                <UserPlus class="icon-sm" />
                <span>تعریف کاربر جدید</span>
              </button>
            </div>

            <!-- Filters Bar: Search & Role Pills -->
            <div class="users-filter-bar">
              <div class="user-search-wrap">
                <Search class="search-icon" />
                <input
                  v-model="userSearchQuery"
                  type="text"
                  placeholder=""
                  class="user-search-input"
                  data-testid="input-search-system-users"
                />
              </div>

              <div class="role-pills-group">
                <button
                  type="button"
                  :class="['role-pill-btn', { 'is-active': userRoleFilter === 'all' }]"
                  @click="userRoleFilter = 'all'"
                >
                  همه ({{ fa(totalUsersCount) }})
                </button>
                <button
                  type="button"
                  :class="['role-pill-btn', { 'is-active': userRoleFilter === 'chamber' }]"
                  @click="userRoleFilter = 'chamber'"
                >
                  اتاق اصناف ({{ fa(chamberUsersCount) }})
                </button>
                <button
                  type="button"
                  :class="['role-pill-btn', { 'is-active': userRoleFilter === 'union' }]"
                  @click="userRoleFilter = 'union'"
                >
                  اتحادیه‌ها ({{ fa(unionUsersCount) }})
                </button>
                <button
                  type="button"
                  :class="['role-pill-btn', { 'is-active': userRoleFilter === 'inspector' }]"
                  @click="userRoleFilter = 'inspector'"
                >
                  بازرسان ({{ fa(inspectorsCount) }})
                </button>
              </div>
            </div>

            <!-- Users List Table / Cards -->
            <div class="users-table-container">
              <table class="users-data-table" dir="rtl">
                <thead>
                  <tr>
                    <th class="text-right">کاربر، نام کاربری و کد ملی</th>
                    <th class="text-center">نقش / سمت سازمانی</th>
                    <th class="text-center">سازمان / اتحادیه متبوع</th>
                    <th class="text-center">شماره تماس</th>
                    <th class="text-center">وضعیت</th>
                    <th class="text-center">عملیات</th>
                  </tr>
                </thead>
                <tbody>
                  <tr v-for="u in filteredUsers" :key="u.id" class="user-table-row">
                    <!-- نام، نام کاربری و کد ملی (راست چین) -->
                    <td class="text-right">
                      <div class="user-name-cell">
                        <div :class="['user-avatar-wrap', `tone-${u.type}`]">
                          <Building2 v-if="u.type === 'chamber'" class="icon-sm" />
                          <Store v-else-if="u.type === 'union'" class="icon-sm" />
                          <UserCheck v-else class="icon-sm" />
                        </div>
                        <div class="user-name-info">
                          <span class="user-full-name font-bold">{{ u.fullName }}</span>
                          <div class="user-meta-details">
                            <span v-if="u.username" class="user-username-badge ltr-inline font-mono">{{ u.username }}</span>
                            <span v-if="u.username" class="user-separator">·</span>
                            <span class="user-nat-id-badge ltr-inline font-mono">کدملی: {{ u.nationalId }}</span>
                          </div>
                        </div>
                      </div>
                    </td>

                    <!-- سمت (وسط چین) -->
                    <td class="text-center">
                      <span :class="['user-type-badge', `badge-${u.type}`]">
                        {{ u.roleTitle }}
                      </span>
                    </td>

                    <!-- سازمان / اتحادیه (وسط چین) -->
                    <td class="text-center">
                      <div class="user-org-info text-center">
                        <span class="org-title">{{ u.org }}</span>
                        <span class="org-sub text-muted font-xs">{{ u.permissionsSummary }}</span>
                      </div>
                    </td>

                    <!-- شماره همراه (وسط چین) -->
                    <td class="text-center">
                      <span class="user-mobile-text font-mono ltr-inline">{{ u.mobile }}</span>
                    </td>

                    <!-- وضعیت فعال / غیرفعال (وسط چین) -->
                    <td class="text-center">
                      <button
                        v-if="!(isRoom && (u.role === 'bossRoom' || u.role === 'bossroom'))"
                        type="button"
                        :class="['user-status-btn', { 'is-active': u.isActive, 'opacity-40 cursor-not-allowed': !isAdmin && u.role === 'admin' }]"
                        :disabled="!isAdmin && u.role === 'admin'"
                        @click="toggleUserStatus(u)"
                        :title="!isAdmin && u.role === 'admin' ? 'تنها مدیر ارشد سامانه مجاز به تغییر وضعیت حساب مدیر می‌باشد' : (u.isActive ? 'کلیک جهت غیرفعال‌سازی' : 'کلیک جهت فعال‌سازی')"
                      >
                        <component :is="u.isActive ? Unlock : Lock" class="icon-xxs" />
                        <span>{{ u.isActive ? 'فعال' : 'غیرفعال' }}</span>
                      </button>
                      <span v-else class="text-xs text-muted font-normal">--</span>
                    </td>

                    <!-- عملیات (وسط چین) -->
                    <td class="text-center">
                      <div class="user-actions-cell-wrap">
                        <template v-if="!(isRoom && (u.role === 'bossRoom' || u.role === 'bossroom'))">
                          <!-- دکمه ویرایش برای تمام ردیف‌ها با بررسی دسترسی -->
                          <button
                            type="button"
                            class="btn-edit-chamber-user"
                            :class="{ 'opacity-40 cursor-not-allowed': !isAdmin && u.role === 'admin' }"
                            :disabled="!isAdmin && u.role === 'admin'"
                            @click="openEditUser(u)"
                            :title="!isAdmin && u.role === 'admin' ? 'کاربران اتاق اصناف اجازه ویرایش حساب مدیر را ندارند' : 'ویرایش مشخصات و بازیابی رمز عبور'"
                          >
                            <Edit3 class="icon-xs" />
                          </button>

                          <!-- دکمه حذف حساب کاربر: منحصراً برای مدیر سامانه و مدیر اتاق اصناف -->
                          <button
                            v-if="isAdmin || isBossRoom"
                            type="button"
                            class="btn-delete-table-user"
                            :class="{ 'opacity-40 cursor-not-allowed': !isAdmin && u.role === 'admin' }"
                            :disabled="!isAdmin && u.role === 'admin'"
                            @click="confirmDeleteUser(u)"
                            :title="!isAdmin && u.role === 'admin' ? 'مدیر اتاق اصناف اجازه حذف حساب مدیر سامانه را ندارد' : 'حذف حساب کاربر'"
                          >
                            <Trash2 class="icon-xs" />
                          </button>
                        </template>
                        <span v-else class="text-xs text-muted font-normal">--</span>
                      </div>
                    </td>
                  </tr>

                  <tr v-if="chamberUsersStore.loadingUsers">
                    <td colspan="6" class="empty-users-cell text-center py-6">
                      <q-spinner color="primary" size="28px" />
                      <div class="text-xs text-muted mt-2">در حال بارگذاری کاربران از پایگاه‌داده...</div>
                    </td>
                  </tr>
                  <tr v-else-if="filteredUsers.length === 0">
                    <td colspan="6" class="empty-users-cell">
                      هیچ کاربری با فیلتر یا عبارت جستجوی واردشده یافت نشد.
                    </td>
                  </tr>
                </tbody>
              </table>

              <!-- Mobile Cards View (< 768px) -->
              <div class="user-mobile-cards" dir="rtl">
                <div v-if="chamberUsersStore.loadingUsers" class="empty-users-cell text-center py-6">
                  <q-spinner color="primary" size="28px" />
                  <div class="text-xs text-muted mt-2">در حال بارگذاری کاربران از پایگاه‌داده...</div>
                </div>
                <div v-else-if="filteredUsers.length === 0" class="empty-users-cell text-center py-6">
                  هیچ کاربری با فیلتر یا عبارت جستجوی واردشده یافت نشد.
                </div>
                <div
                  v-else
                  v-for="u in filteredUsers"
                  :key="`card-${u.id}`"
                  class="user-mobile-card"
                >
                  <div class="user-card-header">
                    <div class="user-card-person">
                      <div :class="['user-avatar-wrap', `tone-${u.type}`]">
                        <Building2 v-if="u.type === 'chamber'" class="icon-sm" />
                        <Store v-else-if="u.type === 'union'" class="icon-sm" />
                        <UserCheck v-else class="icon-sm" />
                      </div>
                      <div class="user-card-identity">
                        <span class="user-full-name font-bold">{{ u.fullName }}</span>
                        <div class="user-meta-details">
                          <span v-if="u.username" class="user-username-badge ltr-inline font-mono">{{ u.username }}</span>
                          <span v-if="u.username" class="user-separator">·</span>
                          <span class="user-nat-id-badge ltr-inline font-mono">کدملی: {{ u.nationalId }}</span>
                        </div>
                      </div>
                    </div>
                    <span :class="['user-type-badge', `badge-${u.type}`]">
                      {{ u.roleTitle }}
                    </span>
                  </div>

                  <div class="user-card-body">
                    <div class="user-card-row">
                      <span class="user-card-label">سازمان / اتحادیه:</span>
                      <div class="user-org-info text-right">
                        <span class="org-title font-bold">{{ u.org }}</span>
                        <span v-if="u.permissionsSummary" class="org-sub text-muted font-xs block">{{ u.permissionsSummary }}</span>
                      </div>
                    </div>

                    <div class="user-card-row">
                      <span class="user-card-label">شماره همراه:</span>
                      <span class="user-mobile-text font-mono ltr-inline">{{ u.mobile }}</span>
                    </div>

                    <div class="user-card-row">
                      <span class="user-card-label">وضعیت حساب:</span>
                      <button
                        v-if="!(isRoom && (u.role === 'bossRoom' || u.role === 'bossroom'))"
                        type="button"
                        :class="['user-status-btn', { 'is-active': u.isActive, 'opacity-40 cursor-not-allowed': !isAdmin && u.role === 'admin' }]"
                        :disabled="!isAdmin && u.role === 'admin'"
                        @click="toggleUserStatus(u)"
                        :title="!isAdmin && u.role === 'admin' ? 'تنها مدیر ارشد سامانه مجاز به تغییر وضعیت حساب مدیر می‌باشد' : (u.isActive ? 'کلیک جهت غیرفعال‌سازی' : 'کلیک جهت فعال‌سازی')"
                      >
                        <component :is="u.isActive ? Unlock : Lock" class="icon-xxs" />
                        <span>{{ u.isActive ? 'فعال' : 'غیرفعال' }}</span>
                      </button>
                      <span v-else class="text-xs text-muted font-normal">--</span>
                    </div>
                  </div>

                  <div class="user-card-footer">
                    <div class="user-actions-cell-wrap">
                      <template v-if="!(isRoom && (u.role === 'bossRoom' || u.role === 'bossroom'))">
                        <button
                          type="button"
                          class="btn-edit-chamber-user"
                          :class="{ 'opacity-40 cursor-not-allowed': !isAdmin && u.role === 'admin' }"
                          :disabled="!isAdmin && u.role === 'admin'"
                          @click="openEditUser(u)"
                          :title="!isAdmin && u.role === 'admin' ? 'کاربران اتاق اصناف اجازه ویرایش حساب مدیر را ندارند' : 'ویرایش مشخصات و بازیابی رمز عبور'"
                        >
                          <Edit3 class="icon-xs" />
                        </button>

                        <button
                          v-if="isAdmin || isBossRoom"
                          type="button"
                          class="btn-delete-table-user"
                          :class="{ 'opacity-40 cursor-not-allowed': !isAdmin && u.role === 'admin' }"
                          :disabled="!isAdmin && u.role === 'admin'"
                          @click="confirmDeleteUser(u)"
                          :title="!isAdmin && u.role === 'admin' ? 'مدیر اتاق اصناف اجازه حذف حساب مدیر سامانه را ندارد' : 'حذف حساب کاربر'"
                        >
                          <Trash2 class="icon-xs" />
                        </button>
                      </template>
                      <span v-else class="text-xs text-muted font-normal">--</span>
                    </div>
                  </div>
                </div>
              </div>
            </div>
          </div>

        </div>
      </div>
    </div>

    <!-- Modal: تعریف / ویرایش کاربر -->
    <ChamberUserManageDialog
      v-model="showChamberUserModal"
      :user="selectedChamberUserForEdit"
      @saved="onUserSaved"
    />

    <!-- Modal: حذف کاربر -->
    <DeleteUserConfirmDialog
      ref="deleteModalRef"
      v-model="showDeleteUserModal"
      :user="userPendingDelete"
      :loading="isDeletingUser"
      @confirm="handleExecuteDeleteUser"
      @hide="userPendingDelete = null"
    />

    <!-- Modal: تعریف / ویرایش سطح دسترسی نقش -->
    <RoleManageDialog
      v-model="showRoleModal"
      :role="selectedRoleForEdit"
    />
  </div>
</template>

<style scoped lang="scss">
.settings-page-container {
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
  max-width: 80rem;
  margin: 0 auto;
  width: 100%;
}

.settings-header {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
}

.title-wrap {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}

.page-title {
  font-size: 1.45rem;
  font-weight: 800;
  color: var(--foreground);
  margin: 0;
}

/* 2. Main Settings Card */
.settings-main-card {
  display: flex;
  flex-direction: column;
  gap: 1.75rem;
  padding: 1.75rem;
  border-radius: var(--radius-xl, 1rem);
  background-color: var(--card);
  border: 1px solid var(--border);
  box-shadow: 0 4px 20px -2px rgba(0, 0, 0, 0.05);

  @media (max-width: 640px) {
    padding: 1.25rem;
    gap: 1.25rem;
  }
}

/* Segmented Tabs Bar */
.settings-tabs-bar {
  display: flex;
  gap: 0.35rem;
  background-color: var(--muted);
  padding: 0.35rem;
  border-radius: var(--radius-lg, 0.75rem);
  overflow-x: auto;

  @media (max-width: 768px) {
    flex-wrap: wrap;
  }
}

.tab-nav-btn {
  flex: 1;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 0.5rem;
  border: none;
  background: none;
  color: var(--muted-foreground);
  padding: 0.65rem 0.9rem;
  font-size: 0.825rem;
  font-weight: 600;
  border-radius: var(--radius-md, 0.5rem);
  cursor: pointer;
  white-space: nowrap;
  transition: all 0.15s ease;

  &:hover {
    color: var(--foreground);
  }

  &.is-active {
    background-color: var(--card);
    color: var(--primary);
    font-weight: 700;
    box-shadow: 0 2px 6px rgba(0, 0, 0, 0.08);
  }
}

.tab-icon {
  width: 1.05rem;
  height: 1.05rem;
}

/* Tab Pane Content */
.tab-pane-content {
  display: flex;
  flex-direction: column;
  gap: 1.25rem;
}

.tab-content-panel {
  display: flex;
  flex-direction: column;
  gap: 1.25rem;
}

/* Permissions Tab */
.role-permissions-view {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

/* Notifications Tab */
.toggles-list {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
}

.toggle-row-item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  padding: 1rem 1.25rem;
  border-radius: var(--radius-lg, 0.75rem);
  background-color: var(--card);
  border: 1px solid var(--border);
}

.toggle-text {
  flex: 1;
}

.toggle-title {
  font-size: 0.875rem;
  font-weight: 700;
  color: var(--foreground);
  margin: 0;
}

.toggle-desc {
  font-size: 0.775rem;
  color: var(--muted-foreground);
  margin: 0.25rem 0 0;
  line-height: 1.5;
}

.icon-xs {
  width: 0.75rem;
  height: 0.75rem;
}

.icon-sm {
  width: 1rem;
  height: 1rem;
}

.icon-md {
  width: 1.25rem;
  height: 1.25rem;
}

/* Users & Roles Panel & Subtabs */
.users-roles-panel {
  display: flex;
  flex-direction: column;
  gap: 1.25rem;
}

.users-roles-subtabs-bar {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  background-color: var(--muted);
  padding: 0.35rem;
  border-radius: var(--radius-lg, 0.75rem);
  border: 1px solid var(--border);
  flex-wrap: wrap;
}

.subtab-pill-btn {
  display: inline-flex;
  align-items: center;
  gap: 0.5rem;
  padding: 0.6rem 1rem;
  border-radius: var(--radius-md, 0.5rem);
  border: none;
  background: none;
  color: var(--muted-foreground);
  font-size: 0.825rem;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover {
    color: var(--foreground);
    background-color: oklch(from var(--card) l c h / 50%);
  }

  &.is-active {
    background-color: var(--card);
    color: var(--primary);
    font-weight: 700;
    box-shadow: 0 1px 4px rgba(0, 0, 0, 0.08);

    .subtab-counter {
      background-color: oklch(from var(--primary) l c h / 12%);
      color: var(--primary);
    }
  }
}

.subtab-counter {
  font-size: 0.7rem;
  padding: 0.1rem 0.45rem;
  border-radius: 9999px;
  background-color: oklch(from var(--muted-foreground) l c h / 20%);
  color: var(--muted-foreground);
  font-weight: 700;
}

/* Directory Subview */
.users-directory-subview {
  display: flex;
  flex-direction: column;
  gap: 1.25rem;
}

.directory-top-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  flex-wrap: wrap;
}

.subview-title {
  margin: 0;
  font-size: 1.05rem;
  font-weight: 800;
  color: var(--foreground);
}

.btn-add-chamber-user {
  display: inline-flex;
  align-items: center;
  gap: 0.4rem;
  padding: 0.6rem 1.15rem;
  border-radius: var(--radius-md, 0.5rem);
  border: none;
  background-color: var(--primary);
  color: var(--primary-foreground);
  font-size: 0.8125rem;
  font-weight: 700;
  cursor: pointer;
  transition: opacity 0.15s ease, transform 0.15s ease;

  &:hover {
    opacity: 0.92;
    transform: translateY(-1px);
  }
}

.users-filter-bar {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  flex-wrap: wrap;
}

.user-search-wrap {
  flex: 1;
  min-width: 16rem;
  position: relative;
  display: flex;
  align-items: center;

  .search-icon {
    position: absolute;
    right: 0.75rem;
    width: 1.1rem;
    height: 1.1rem;
    color: var(--muted-foreground);
    pointer-events: none;
  }

  .user-search-input {
    width: 100%;
    padding: 0.55rem 0.75rem;
    padding-inline-start: 2.25rem;
    border-radius: var(--radius-md);
    border: 1px solid var(--border);
    background-color: var(--background);
    color: var(--foreground);
    font-family: inherit;
    font-size: 0.85rem;

    &:focus {
      outline: none;
      border-color: var(--primary);
    }
  }
}

.role-pills-group {
  display: flex;
  gap: 0.35rem;
  background-color: var(--muted);
  padding: 0.25rem;
  border-radius: var(--radius-md);
  flex-wrap: wrap;
}

.role-pill-btn {
  padding: 0.35rem 0.75rem;
  border-radius: var(--radius-sm);
  border: none;
  background: none;
  font-size: 0.75rem;
  font-weight: 600;
  color: var(--muted-foreground);
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover {
    color: var(--foreground);
  }

  &.is-active {
    background-color: var(--card);
    color: var(--primary);
    box-shadow: 0 1px 2px rgba(0, 0, 0, 0.08);
  }
}

.users-table-container {
  overflow-x: auto;
  border: 1px solid var(--border);
  border-radius: var(--radius-lg, 0.75rem);
  background-color: var(--card);
}

.users-data-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 0.8125rem;

  thead tr {
    background-color: var(--muted);
    border-bottom: 1px solid var(--border);
  }

  th, td {
    padding: 0.85rem 1rem;
    border-bottom: 1px solid var(--border);
    vertical-align: middle;
    text-align: center;
  }

  th:first-child, td:first-child {
    text-align: right;
  }

  tbody tr:last-child td {
    border-bottom: none;
  }

  tbody tr:hover {
    background-color: oklch(from var(--muted) l c h / 40%);
  }
}

.user-name-cell {
  display: flex;
  align-items: center;
  gap: 0.75rem;
}

.user-avatar-wrap {
  display: grid;
  place-items: center;
  width: 2.25rem;
  height: 2.25rem;
  border-radius: 0.5rem;
  flex-shrink: 0;

  &.tone-chamber {
    background-color: oklch(from var(--primary) l c h / 12%);
    color: var(--primary);
  }
  &.tone-union {
    background-color: oklch(from #059669 l c h / 12%);
    color: #059669;
  }
  &.tone-inspector {
    background-color: oklch(from #d97706 l c h / 12%);
    color: #d97706;
  }
}

.user-name-info {
  display: flex;
  flex-direction: column;
  gap: 0.2rem;

  .user-full-name {
    color: var(--foreground);
    font-size: 0.875rem;
  }
}

.user-meta-details {
  display: flex;
  align-items: center;
  gap: 0.4rem;
  font-size: 0.72rem;
  flex-wrap: wrap;

  .user-username-badge {
    color: var(--primary);
    font-weight: 700;
  }

  .user-separator {
    color: var(--border);
  }

  .user-nat-id-badge {
    color: var(--muted-foreground);
    font-weight: 600;
  }
}

.user-type-badge {
  display: inline-flex;
  padding: 0.15rem 0.55rem;
  border-radius: 9999px;
  font-size: 0.72rem;
  font-weight: 700;
  white-space: nowrap;

  &.badge-chamber {
    background-color: oklch(from var(--primary) l c h / 12%);
    color: var(--primary);
    border: 1px solid oklch(from var(--primary) l c h / 25%);
  }
  &.badge-union {
    background-color: oklch(from #059669 l c h / 12%);
    color: #059669;
    border: 1px solid oklch(from #059669 l c h / 25%);
  }
  &.badge-inspector {
    background-color: oklch(from #d97706 l c h / 12%);
    color: #d97706;
    border: 1px solid oklch(from #d97706 l c h / 25%);
  }
}

.user-org-info {
  display: flex;
  flex-direction: column;
  gap: 0.15rem;

  .org-title {
    font-weight: 600;
    color: var(--foreground);
  }
  .org-sub {
    font-size: 0.6875rem;
    color: var(--muted-foreground);
  }
}

.user-status-btn {
  display: inline-flex;
  align-items: center;
  gap: 0.25rem;
  padding: 0.25rem 0.6rem;
  border-radius: 9999px;
  border: 1px solid var(--border);
  background: var(--card);
  font-size: 0.7rem;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.15s ease;

  &.is-active {
    background-color: #dcfce7;
    color: #166534;
    border-color: #86efac;
  }
  &:not(.is-active) {
    background-color: #fee2e2;
    color: #991b1b;
    border-color: #fca5a5;
  }
}

.user-actions-cell-wrap {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 0.4rem;
}

.btn-edit-chamber-user {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 1.85rem;
  height: 1.85rem;
  border-radius: var(--radius-sm);
  border: 1px solid var(--primary);
  background-color: oklch(from var(--primary) l c h / 8%);
  color: var(--primary);
  font-size: 0.72rem;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover {
    background-color: var(--primary);
    color: var(--primary-foreground);
  }
}

.btn-delete-table-user {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 1.85rem;
  height: 1.85rem;
  border-radius: var(--radius-sm);
  border: 1px solid var(--border);
  background: var(--card);
  color: var(--destructive);
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover {
    background-color: var(--destructive);
    color: #ffffff;
    border-color: var(--destructive);
  }
}

.user-mobile-cards {
  display: none;
}

@media (max-width: 768px) {
  .users-data-table {
    display: none !important;
  }

  .user-mobile-cards {
    display: flex !important;
    flex-direction: column;
    gap: 0.85rem;
    padding: 0.5rem 0.25rem;
  }

  .user-mobile-card {
    background: var(--card);
    border: 1px solid var(--border);
    border-radius: var(--radius-md);
    padding: 0.9rem;
    display: flex;
    flex-direction: column;
    gap: 0.75rem;
    box-shadow: 0 1px 3px rgba(0, 0, 0, 0.05);
  }

  .user-card-header {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 0.5rem;
    padding-bottom: 0.6rem;
    border-bottom: 1px solid var(--border);
  }

  .user-card-person {
    display: flex;
    align-items: center;
    gap: 0.6rem;
  }

  .user-card-identity {
    display: flex;
    flex-direction: column;
    gap: 0.2rem;
  }

  .user-card-body {
    display: flex;
    flex-direction: column;
    gap: 0.5rem;
    font-size: 0.82rem;
  }

  .user-card-row {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 0.5rem;
  }

  .user-card-label {
    color: var(--muted-foreground);
    font-size: 0.75rem;
    white-space: nowrap;
  }

  .user-card-footer {
    display: flex;
    align-items: center;
    justify-content: flex-end;
    padding-top: 0.6rem;
    border-top: 1px solid var(--border);
  }
}

.empty-users-cell {
  text-align: center;
  padding: 2.5rem 1rem !important;
  color: var(--muted-foreground);
}

/* Comparative Matrix Card & Table */
.roles-matrix-subview {
  display: flex;
  flex-direction: column;
  gap: 1.25rem;
}
</style>
