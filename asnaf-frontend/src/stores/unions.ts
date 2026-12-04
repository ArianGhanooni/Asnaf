import { defineStore } from 'pinia';
import { ref, computed } from 'vue';
import axios from 'axios';
import { unionsApi } from 'src/api/unionsApi';
import { userUnionsApi } from 'src/api/userUnionsApi';
import type {
  UnionDTO,
  UnionRegistryItem,
  UnionUserAccount,
  UserUnionDTO,
  UnionLookupItemDTO,
  CreateUnionPayload,
  UpdateUnionPayload,
  CreateUserUnionPayload,
  UpdateUserUnionPayload,
} from 'src/types/asnaf';
import { cleanPersianText, extractApiErrorMessage, normalizeDigits } from 'src/utils/sharedValidators';

export { extractApiErrorMessage };

function mapUnionDtoToItem(dto: UnionDTO): UnionRegistryItem {
  return {
    id: dto.id,
    name: dto.officialName,
    officialName: dto.officialName,
    unionCategoryConstantId: dto.unionCategoryConstantId,
    categoryTitle: dto.categoryTitle || 'نامشخص',
    categoryCode: dto.categoryCode || '',
    presidentName: dto.presidentName || '',
    phone: dto.phoneNumber || '',
    address: dto.address || '',
    activeMembersCount: dto.activeMembersCount ?? 0,
    activeWarningsCount: dto.activeWarningsCount ?? 0,
    sealedCount: dto.sealedCount ?? 0,
    usersCount: dto.usersCount ?? 0,
    disabled: Boolean(dto.disabled),
  };
}

const systemRoleLabels: Record<string, string> = {
  admin: 'مدیر سامانه',
  bossRoom: 'مدیر اتاق اصناف',
  bossroom: 'مدیر اتاق اصناف',
  room: 'کاربر اتاق اصناف',
  roomInspector: 'بازرس اتاق اصناف',
  roominspector: 'بازرس اتاق اصناف',
  union: 'کاربر اتحادیه',
  inspector: 'بازرسان افتخاری',
};

function mapUserUnionDtoToAccount(dto: UserUnionDTO): UnionUserAccount {
  const roleKey = dto.roleKey || (dto.roleTitle === 'بازرس' ? 'inspector' : 'union');
  const roleTitle =
    dto.roleTitle ||
    systemRoleLabels[roleKey] ||
    systemRoleLabels[roleKey.toLowerCase()] ||
    'کاربر سامانه';
  return {
    id: dto.id,
    unionId: dto.unionId,
    unionName: dto.unionName,
    unionCategoryTitle: dto.unionCategoryTitle,
    baseProfileId: dto.baseProfileId,
    fusionUserId: dto.fusionUserId,
    firstName: dto.firstName,
    lastName: dto.lastName,
    fullName: dto.fullName,
    username: dto.username,
    nationalCode: dto.nationalCode,
    phoneNumber: dto.phoneNumber,
    roleKey: roleKey,
    roleTitle: roleTitle,
    isActive: dto.isActive,
    isAllUnions: Boolean(dto.isAllUnions),
  };
}

export const useUnionsStore = defineStore('unions', () => {
  const unions = ref<UnionRegistryItem[]>([]);
  const unionUsers = ref<UnionUserAccount[]>([]);
  const categoryLookups = ref<UnionLookupItemDTO[]>([]);
  const roleTitleLookups = ref<UnionLookupItemDTO[]>([]);

  const loadingUnions = ref(false);
  const loadingUsers = ref(false);
  const loadingLookups = ref(false);
  const saving = ref(false);
  const fetchError = ref<string | null>(null);

  const searchQuery = ref('');
  const selectedCategoryId = ref<'all' | string>('all');

  let unionsAbortController: AbortController | null = null;
  let usersAbortController: AbortController | null = null;

  const totalUnions = computed(() => unions.value.length);

  function isInspectorRole(u: UnionUserAccount): boolean {
    const r = (u.roleKey || '').toLowerCase();
    return r === 'inspector' || (Boolean(u.roleTitle) && u.roleTitle.includes('بازرس'));
  }

  function isUnionRole(u: UnionUserAccount): boolean {
    const r = (u.roleKey || '').toLowerCase();
    return r === 'union' || (Boolean(u.roleTitle) && u.roleTitle.includes('اتحادیه'));
  }

  function resolveUserDeduplicationKey(u: UnionUserAccount): string {
    if (u.fusionUserId && u.fusionUserId !== '00000000-0000-0000-0000-000000000000') {
      return u.fusionUserId;
    }
    return u.nationalCode || u.username || u.id;
  }

  const totalInspectorsCount = computed(() => {
    const seen = new Set<string>();
    for (const u of unionUsers.value) {
      if (!u.isActive) continue;
      if (isInspectorRole(u)) {
        seen.add(resolveUserDeduplicationKey(u));
      }
    }
    return seen.size;
  });

  const totalUnionUsersCount = computed(() => {
    const seen = new Set<string>();
    for (const u of unionUsers.value) {
      if (!u.isActive) continue;
      if (isUnionRole(u)) {
        seen.add(resolveUserDeduplicationKey(u));
      }
    }
    return seen.size;
  });

  const totalUsers = computed(() => {
    const seen = new Set<string>();
    for (const u of unionUsers.value) {
      if (!u.isActive) continue;
      if (isInspectorRole(u) || isUnionRole(u)) {
        seen.add(resolveUserDeduplicationKey(u));
      }
    }
    return seen.size;
  });
  const totalMembers = computed(() =>
    unions.value.reduce((acc, u) => acc + u.activeMembersCount, 0)
  );
  const totalWarnings = computed(() =>
    unions.value.reduce((acc, u) => acc + u.activeWarningsCount, 0)
  );
  const totalSealed = computed(() =>
    unions.value.reduce((acc, u) => acc + u.sealedCount, 0)
  );

  const categoryCounts = computed<Array<{ lookup: UnionLookupItemDTO; count: number }>>(() =>
    categoryLookups.value.map((lookup) => ({
      lookup,
      count: unions.value.filter((u) => u.unionCategoryConstantId === lookup.id).length,
    }))
  );

  const filteredUnions = computed(() => {
    const q = normalizeDigits(cleanPersianText(searchQuery.value)).toLowerCase();
    return unions.value.filter((u) => {
      if (selectedCategoryId.value !== 'all' && u.unionCategoryConstantId !== selectedCategoryId.value) {
        return false;
      }
      if (!q) return true;
      return (
        u.name.toLowerCase().includes(q) ||
        u.presidentName.toLowerCase().includes(q) ||
        u.phone.toLowerCase().includes(q) ||
        u.address.toLowerCase().includes(q) ||
        u.categoryTitle.toLowerCase().includes(q)
      );
    });
  });

  function getUnionById(id: string): UnionRegistryItem | undefined {
    return unions.value.find((u) => u.id === id);
  }

  function getUnionByName(name: string): UnionRegistryItem | undefined {
    const clean = cleanPersianText(name);
    return unions.value.find(
      (u) => u.name.includes(clean) || clean.includes(u.name.replace('اتحادیه صنف ', ''))
    );
  }

  function getUsersForUnion(unionId: string): UnionUserAccount[] {
    return unionUsers.value.filter((u) => u.unionId === unionId || u.isAllUnions);
  }

  async function fetchLookups(): Promise<void> {
    loadingLookups.value = true;
    try {
      const [categories, roles] = await Promise.all([
        unionsApi.getCategoriesLookup(),
        unionsApi.getRoleTitlesLookup(),
      ]);
      categoryLookups.value = categories;
      roleTitleLookups.value = roles;
    } catch (err) {
      fetchError.value = extractApiErrorMessage(err, 'خطا در دریافت لیست ثوابت رسته و سمت از سرور');
    } finally {
      loadingLookups.value = false;
    }
  }

  async function fetchUnions(): Promise<void> {
    if (unionsAbortController) {
      unionsAbortController.abort();
    }
    unionsAbortController = new AbortController();
    loadingUnions.value = true;
    fetchError.value = null;

    try {
      const list = await unionsApi.getAll(undefined, unionsAbortController.signal);
      unions.value = list.map(mapUnionDtoToItem);
    } catch (err) {
      if (axios.isCancel(err)) return;
      fetchError.value = extractApiErrorMessage(err, 'خطا در دریافت اطلاعات اتحادیه‌ها از سرور');
    } finally {
      loadingUnions.value = false;
    }
  }

  async function fetchUnionUsers(unionId?: string): Promise<void> {
    if (usersAbortController) {
      usersAbortController.abort();
    }
    usersAbortController = new AbortController();
    loadingUsers.value = true;

    try {
      const list = await userUnionsApi.getAll(unionId, usersAbortController.signal);
      const mapped = list.map(mapUserUnionDtoToAccount);
      if (unionId) {
        const map = new Map(unionUsers.value.map((u) => [u.id, u]));
        for (const item of mapped) {
          map.set(item.id, item);
        }
        unionUsers.value = Array.from(map.values());
      } else {
        unionUsers.value = mapped;
      }
    } catch (err) {
      if (axios.isCancel(err)) return;
      throw new Error(extractApiErrorMessage(err, 'خطا در دریافت لیست کاربران اتحادیه'));
    } finally {
      loadingUsers.value = false;
    }
  }

  async function createUnion(payload: CreateUnionPayload): Promise<UnionRegistryItem> {
    saving.value = true;
    try {
      const created = await unionsApi.create(payload);
      const item = mapUnionDtoToItem(created);
      unions.value = [item, ...unions.value.filter((u) => u.id !== item.id)];
      return item;
    } catch (err) {
      throw new Error(extractApiErrorMessage(err, 'خطا در ثبت اتحادیه جدید'));
    } finally {
      saving.value = false;
    }
  }

  async function updateUnion(payload: UpdateUnionPayload): Promise<UnionRegistryItem> {
    saving.value = true;
    try {
      const updated = await unionsApi.update(payload);
      const item = mapUnionDtoToItem(updated);
      unions.value = unions.value.map((u) => (u.id === item.id ? item : u));
      return item;
    } catch (err) {
      throw new Error(extractApiErrorMessage(err, 'خطا در ویرایش اطلاعات اتحادیه'));
    } finally {
      saving.value = false;
    }
  }

  async function deleteUnion(id: string): Promise<void> {
    saving.value = true;
    try {
      await unionsApi.remove(id);
      unions.value = unions.value.filter((u) => u.id !== id);
      unionUsers.value = unionUsers.value.filter((u) => u.unionId !== id);
    } catch (err) {
      throw new Error(extractApiErrorMessage(err, 'خطا در حذف اتحادیه'));
    } finally {
      saving.value = false;
    }
  }

  async function createUnionUser(payload: CreateUserUnionPayload): Promise<UnionUserAccount> {
    saving.value = true;
    try {
      const created = await userUnionsApi.create(payload);
      const item = mapUserUnionDtoToAccount(created);
      unionUsers.value = [item, ...unionUsers.value.filter((u) => u.id !== item.id)];
      unions.value = unions.value.map((u) =>
        u.id === item.unionId ? { ...u, usersCount: u.usersCount + (item.isActive ? 1 : 0) } : u
      );
      return item;
    } catch (err) {
      throw new Error(extractApiErrorMessage(err, 'خطا در ایجاد کاربر اتحادیه'));
    } finally {
      saving.value = false;
    }
  }

  async function updateUnionUser(payload: UpdateUserUnionPayload): Promise<UnionUserAccount> {
    saving.value = true;
    try {
      const previous = unionUsers.value.find((u) => u.id === payload.id);
      const updated = await userUnionsApi.update(payload);
      const item = mapUserUnionDtoToAccount(updated);
      unionUsers.value = unionUsers.value.map((u) => (u.id === item.id ? item : u));

      if (previous && previous.unionId !== item.unionId) {
        await fetchUnions();
      } else if (previous && previous.isActive !== item.isActive) {
        const delta = item.isActive ? 1 : -1;
        unions.value = unions.value.map((u) =>
          u.id === item.unionId ? { ...u, usersCount: Math.max(0, u.usersCount + delta) } : u
        );
      }
      return item;
    } catch (err) {
      throw new Error(extractApiErrorMessage(err, 'خطا در ویرایش کاربر اتحادیه'));
    } finally {
      saving.value = false;
    }
  }

  async function toggleUnionUserStatus(id: string): Promise<void> {
    const existing = unionUsers.value.find((u) => u.id === id);
    try {
      const res = await userUnionsApi.toggleStatus(id);
      unionUsers.value = unionUsers.value.map((u) =>
        u.id === id ? { ...u, isActive: res.isActive } : u
      );
      if (existing && existing.isActive !== res.isActive) {
        const delta = res.isActive ? 1 : -1;
        unions.value = unions.value.map((u) =>
          u.id === existing.unionId ? { ...u, usersCount: Math.max(0, u.usersCount + delta) } : u
        );
      }
    } catch (err) {
      throw new Error(extractApiErrorMessage(err, 'خطا در تغییر وضعیت کاربر اتحادیه'));
    }
  }

  async function deleteUnionUser(id: string): Promise<void> {
    saving.value = true;
    try {
      const existing = unionUsers.value.find((u) => u.id === id);
      await userUnionsApi.remove(id);
      unionUsers.value = unionUsers.value.filter((u) => u.id !== id);
      if (existing && existing.isActive) {
        unions.value = unions.value.map((u) =>
          u.id === existing.unionId ? { ...u, usersCount: Math.max(0, u.usersCount - 1) } : u
        );
      }
    } catch (err) {
      throw new Error(extractApiErrorMessage(err, 'خطا در حذف کاربر اتحادیه'));
    } finally {
      saving.value = false;
    }
  }

  function resetState(): void {
    unions.value = [];
    unionUsers.value = [];
    categoryLookups.value = [];
    roleTitleLookups.value = [];
    searchQuery.value = '';
    selectedCategoryId.value = 'all';
    fetchError.value = null;
  }

  return {
    unions,
    unionUsers,
    categoryLookups,
    roleTitleLookups,
    categoryCounts,
    loadingUnions,
    loadingUsers,
    loadingLookups,
    saving,
    fetchError,
    searchQuery,
    selectedCategoryId,
    totalUnions,
    totalMembers,
    totalWarnings,
    totalSealed,
    totalUsers,
    totalInspectorsCount,
    totalUnionUsersCount,
    filteredUnions,
    getUnionById,
    getUnionByName,
    getUsersForUnion,
    fetchLookups,
    fetchUnions,
    fetchUnionUsers,
    createUnion,
    updateUnion,
    deleteUnion,
    createUnionUser,
    updateUnionUser,
    deleteUnionUser,
    toggleUnionUserStatus,
    resetState,
  };
});
