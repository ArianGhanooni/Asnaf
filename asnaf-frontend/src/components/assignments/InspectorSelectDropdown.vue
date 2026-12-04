<script setup lang="ts">
import { ref, computed, onMounted, onBeforeUnmount } from 'vue';
import { useChamberUsersStore } from 'src/stores/chamberUsers';
import type { InspectorAssignmentItem } from 'src/types/asnaf';
import { Search, ChevronDown, UserCheck, Check } from 'lucide-vue-next';

interface Props {
  readonly modelValue: string;
  readonly label?: string;
  readonly placeholder?: string;
  readonly roleFilter?: 'all' | 'room' | 'union';
}

const props = withDefaults(defineProps<Props>(), {
  label: 'بازرس مسئول مأموریت',
  placeholder: '',
  roleFilter: 'all',
});

const emit = defineEmits<{
  (e: 'update:modelValue', value: string): void;
  (e: 'select', inspector: InspectorAssignmentItem): void;
}>();

const chamberUsersStore = useChamberUsersStore();

const isOpen = ref(false);
const searchQuery = ref('');
const activeCategory = ref<'all' | 'room' | 'union'>('all');
const containerRef = ref<HTMLDivElement | null>(null);

const allInspectors = computed<InspectorAssignmentItem[]>(() => {
  const users = chamberUsersStore.unifiedUsers || [];
  return users
    .filter((u) => {
      const role = (u.role || '').toLowerCase();
      return (role === 'roominspector' || role === 'inspector') && u.isActive !== false;
    })
    .map((u) => {
      const isRoom = (u.role || '').toLowerCase() === 'roominspector';
      return {
        id: u.id,
        name: u.fullName,
        orgType: isRoom ? ('room' as const) : ('union' as const),
        orgLabel: u.org || (isRoom ? 'اتاق اصناف اهواز' : 'اتحادیه صنفی'),
        mobile: u.mobile || '',
        defaultRegion: 'اهواز',
        rank: isRoom ? 'بازرس اتاق اصناف' : 'بازرس افتخاری',
      };
    });
});

const filteredInspectors = computed(() => {
  let res = allInspectors.value;
  if (props.roleFilter !== 'all') {
    res = res.filter((i) => i.orgType === props.roleFilter);
  } else if (activeCategory.value !== 'all') {
    res = res.filter((i) => i.orgType === activeCategory.value);
  }

  const q = searchQuery.value.trim().toLowerCase();
  if (q) {
    res = res.filter(
      (i) =>
        i.name.toLowerCase().includes(q) ||
        i.orgLabel.toLowerCase().includes(q) ||
        i.mobile.includes(q) ||
        (i.defaultRegion && i.defaultRegion.toLowerCase().includes(q))
    );
  }
  return res;
});

const selectedInspector = computed(() => allInspectors.value.find((i) => i.name === props.modelValue));

function toggleDropdown(): void {
  isOpen.value = !isOpen.value;
  if (isOpen.value) searchQuery.value = '';
}

function handleSelect(inspector: InspectorAssignmentItem): void {
  emit('update:modelValue', inspector.name);
  emit('select', inspector);
  isOpen.value = false;
}

function handleClickOutside(event: MouseEvent): void {
  if (containerRef.value && !containerRef.value.contains(event.target as Node)) {
    isOpen.value = false;
  }
}

onMounted(() => {
  document.addEventListener('click', handleClickOutside);
  if (chamberUsersStore.unifiedUsers.length === 0 && !chamberUsersStore.loadingUsers) {
    void chamberUsersStore.fetchUnifiedUsers();
  }
});
onBeforeUnmount(() => document.removeEventListener('click', handleClickOutside));
</script>

<template>
  <div ref="containerRef" class="inspector-dropdown-root" data-testid="inspector-select-dropdown">
    <label v-if="label" class="field-label">{{ label }}</label>

    <div
      type="button"
      class="select-trigger"
      :class="{ 'is-active': isOpen }"
      @click="toggleDropdown"
      data-testid="inspector-dropdown-trigger"
    >
      <div v-if="selectedInspector" class="selected-meta">
        <span class="org-badge" :class="selectedInspector.orgType === 'room' ? 'badge-room' : 'badge-union'">
          {{ selectedInspector.orgType === 'room' ? 'اتاق اصناف' : 'اتحادیه' }}
        </span>
        <span class="inspector-name">{{ selectedInspector.name }}</span>
        <span class="inspector-sub">({{ selectedInspector.orgLabel }})</span>
      </div>
      <div v-else class="placeholder-text">
        <UserCheck class="w-4 h-4 text-slate-400" />
        <span>{{ placeholder }}</span>
      </div>

      <ChevronDown class="w-4 h-4 chevron-icon" :class="{ 'rotate-180': isOpen }" />
    </div>

    <!-- منوی بازشونده -->
    <div v-if="isOpen" class="dropdown-pane">
      <div class="pane-header">
        <div class="search-wrap">
          <Search class="w-4 h-4 search-icon" />
          <input
            v-model="searchQuery"
            type="text"
            placeholder=""
            class="search-input"
            data-testid="inspector-search-input"
            @click.stop
          />
        </div>

        <div v-if="roleFilter === 'all'" class="filter-pills" @click.stop>
          <button type="button" class="filter-pill" :class="{ 'is-active': activeCategory === 'all' }" @click="activeCategory = 'all'">همه</button>
          <button type="button" class="filter-pill" :class="{ 'is-active': activeCategory === 'room' }" @click="activeCategory = 'room'">اتاق اصناف</button>
          <button type="button" class="filter-pill" :class="{ 'is-active': activeCategory === 'union' }" @click="activeCategory = 'union'">اتحادیه‌ها</button>
        </div>
      </div>

      <div class="items-list">
        <div
          v-for="item in filteredInspectors"
          :key="item.id"
          class="inspector-item"
          :class="{ 'is-selected': item.name === modelValue }"
          @click="handleSelect(item)"
          data-testid="inspector-item"
        >
          <div class="item-info">
            <div class="item-title-row">
              <span class="item-name">{{ item.name }}</span>
              <span class="org-badge" :class="item.orgType === 'room' ? 'badge-room' : 'badge-union'">
                {{ item.orgType === 'room' ? 'اتاق اصناف' : item.orgLabel }}
              </span>
            </div>
            <div class="item-details">
              <span>{{ item.mobile }}</span>
              <span v-if="item.defaultRegion" class="region-text">· {{ item.defaultRegion }}</span>
              <span v-if="item.rank" class="rank-text">· {{ item.rank }}</span>
            </div>
          </div>
          <Check v-if="item.name === modelValue" class="w-4 h-4 check-icon" />
        </div>

        <div v-if="filteredInspectors.length === 0" class="no-data">
          بازرسی با این مشخصات یافت نشد.
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped lang="scss">
.inspector-dropdown-root { position: relative; width: 100%; }
.field-label { display: block; font-size: 0.8125rem; font-weight: 600; color: var(--foreground, #334155); margin-block-end: 0.375rem; }
.select-trigger {
  display: flex; align-items: center; justify-content: space-between; width: 100%; min-height: 2.625rem;
  padding: 0.375rem 0.75rem; background-color: var(--card, #ffffff); border: 1px solid var(--border, #cbd5e1);
  border-radius: 0.5rem; cursor: pointer; transition: all 0.2s ease;
  &:hover { border-color: var(--primary, #2563eb); }
  &.is-active { border-color: var(--primary, #2563eb); box-shadow: 0 0 0 3px rgba(37, 99, 235, 0.15); }
}
.selected-meta { display: flex; align-items: center; gap: 0.5rem; flex-wrap: wrap; }
.inspector-name { font-weight: 700; font-size: 0.875rem; color: var(--foreground, #0f172a); }
.inspector-sub { font-size: 0.75rem; color: var(--muted-foreground, #64748b); }
.placeholder-text { display: flex; align-items: center; gap: 0.5rem; font-size: 0.875rem; color: var(--muted-foreground, #94a3b8); }
.chevron-icon { color: var(--muted-foreground, #64748b); transition: transform 0.2s ease; }
.rotate-180 { transform: rotate(180deg); }
.dropdown-pane {
  position: absolute; inset-inline-start: 0; inset-inline-end: 0; top: calc(100% + 0.375rem);
  background-color: var(--card, #ffffff); border: 1px solid var(--border, #e2e8f0);
  border-radius: 0.75rem; box-shadow: 0 10px 25px -5px rgba(0, 0, 0, 0.2); z-index: 50; overflow: hidden;
}
.pane-header { padding: 0.625rem; background-color: var(--secondary, #f8fafc); border-block-end: 1px solid var(--border, #e2e8f0); }
.search-wrap { position: relative; display: flex; align-items: center; }
.search-icon { position: absolute; inset-inline-start: 0.625rem; color: var(--muted-foreground, #94a3b8); }
.search-input {
  width: 100%; height: 2.25rem; padding: 0.25rem 0.625rem; padding-inline-start: 2rem; font-size: 0.8125rem;
  background-color: var(--card, #ffffff); color: var(--foreground, #0f172a);
  border: 1px solid var(--border, #cbd5e1); border-radius: 0.375rem; outline: none;
  &:focus { border-color: var(--primary, #2563eb); }
}
.filter-pills { display: flex; gap: 0.375rem; margin-block-start: 0.375rem; }
.filter-pill {
  padding: 0.25rem 0.5rem; font-size: 0.75rem; border-radius: 0.25rem;
  border: 1px solid var(--border, #e2e8f0); background-color: var(--card, #ffffff); color: var(--muted-foreground, #64748b);
  cursor: pointer; transition: all 0.15s ease;
  &.is-active { background-color: var(--primary, #2563eb); color: #ffffff; border-color: var(--primary, #2563eb); }
}
.items-list { max-height: 15rem; overflow-y: auto; padding: 0.25rem; }
.inspector-item {
  display: flex; align-items: center; justify-content: space-between; padding: 0.5rem 0.625rem;
  border-radius: 0.375rem; cursor: pointer; transition: background-color 0.15s ease;
  &:hover { background-color: var(--secondary, #f1f5f9); }
  &.is-selected { background-color: rgba(37, 99, 235, 0.12); }
}
.item-info { display: flex; flex-direction: column; gap: 0.125rem; }
.item-title-row { display: flex; align-items: center; gap: 0.375rem; }
.item-name { font-size: 0.875rem; font-weight: 600; color: var(--foreground, #0f172a); }
.org-badge { font-size: 0.6875rem; font-weight: 600; padding: 0.125rem 0.375rem; border-radius: 0.25rem; }
.badge-room { background-color: #dbeafe; color: #1e40af; }
.badge-union { background-color: #fef3c7; color: #92400e; }
.item-details { font-size: 0.75rem; color: var(--muted-foreground, #64748b); display: flex; gap: 0.375rem; }
.check-icon { color: var(--primary, #2563eb); }
.no-data { padding: 1.5rem; text-align: center; font-size: 0.8125rem; color: var(--muted-foreground, #94a3b8); }

body.body--dark {
  .select-trigger { background-color: var(--secondary); border-color: var(--border); }
  .dropdown-pane { background-color: var(--card); border-color: var(--border); }
  .pane-header { background-color: var(--secondary); border-color: var(--border); }
  .search-input { background-color: var(--card); border-color: var(--border); color: var(--foreground); }
  .filter-pill { background-color: var(--card); border-color: var(--border); color: var(--muted-foreground); }
  .badge-room { background-color: rgba(30, 58, 138, 0.4); color: #93c5fd; }
  .badge-union { background-color: rgba(180, 83, 9, 0.35); color: #fde68a; }
}
</style>
