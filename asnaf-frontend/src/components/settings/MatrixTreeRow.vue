<script setup lang="ts">
import { computed } from 'vue';
import {
  ChevronDown,
  ChevronLeft,
  LayoutGrid,
  Database,
  Lock,
  Check,
  X,
  FileCode,
  Folder,
} from 'lucide-vue-next';
import type { FlatMatrixRow, MatrixTargetRole } from 'src/stores/permissionsMatrix';

const props = defineProps<{
  row: FlatMatrixRow;
}>();

const emit = defineEmits<{
  (e: 'toggle-expand', id: string): void;
  (e: 'toggle-permission', nodeId: string, role: MatrixTargetRole, val?: boolean): void;
}>();

const indentStyle = computed(() => ({
  paddingInlineStart: `${props.row.level * 1.5 + 0.75}rem`,
}));

const isMenu = computed(() => props.row.node.type === 'menu');
</script>

<template>
  <tr
    class="matrix-tree-row"
    :class="{
      'is-root-level': row.level === 0,
      'is-section-level': row.level === 1,
      'is-leaf-level': !row.hasChildren,
    }"
  >
    <!-- Node Name & Tree Hierarchy (Sticky Right in RTL) -->
    <td class="node-cell" :style="indentStyle">
      <div class="node-cell-content">
        <button
          v-if="row.hasChildren"
          type="button"
          class="btn-expand"
          :aria-expanded="row.isExpanded"
          @click="emit('toggle-expand', row.node.id)"
        >
          <ChevronDown v-if="row.isExpanded" class="w-4 h-4" />
          <ChevronLeft v-else class="w-4 h-4" />
        </button>
        <span v-else class="expand-spacer" />

        <div class="node-icon-wrap" :class="isMenu ? 'icon-menu' : 'icon-constant'">
          <component
            :is="row.hasChildren ? (isMenu ? LayoutGrid : Database) : (isMenu ? Folder : FileCode)"
            class="w-4 h-4"
          />
        </div>

        <div class="node-meta">
          <div class="node-title-line">
            <span class="node-title">{{ row.node.title }}</span>
            <span class="type-pill" :class="isMenu ? 'pill-menu' : 'pill-constant'">
              {{ isMenu ? 'صفحه / منو' : 'تعریف پایه' }}
            </span>
          </div>
          <span v-if="row.node.code" class="node-code font-mono text-xs">{{ row.node.code }}</span>
        </div>
      </div>
    </td>

    <!-- Role 1: Admin (Always Full Access & Locked) -->
    <td class="role-cell cell-admin">
      <div class="role-locked-badge" title="مدیر ارشد سامانه همواره دسترسی حاکمیتی و کامل دارد">
        <Lock class="w-3.5 h-3.5 text-primary ml-1" />
        <span class="text-xs font-semibold text-primary">دسترسی کامل</span>
      </div>
    </td>

    <!-- Role 2: Room (کاربر اتاق اصناف) -->
    <td class="role-cell">
      <button
        type="button"
        role="switch"
        :aria-checked="row.node.permissions.room"
        class="perm-switch"
        :class="{ 'is-active': row.node.permissions.room }"
        @click="emit('toggle-permission', row.node.id, 'room')"
      >
        <span class="switch-handle">
          <Check v-if="row.node.permissions.room" class="w-3 h-3 text-white" />
          <X v-else class="w-3 h-3 text-muted" />
        </span>
      </button>
    </td>

    <!-- Role 3: Union (کاربر اتحادیه صنفی) -->
    <td class="role-cell">
      <button
        type="button"
        role="switch"
        :aria-checked="row.node.permissions.union"
        class="perm-switch"
        :class="{ 'is-active': row.node.permissions.union }"
        @click="emit('toggle-permission', row.node.id, 'union')"
      >
        <span class="switch-handle">
          <Check v-if="row.node.permissions.union" class="w-3 h-3 text-white" />
          <X v-else class="w-3 h-3 text-muted" />
        </span>
      </button>
    </td>

    <!-- Role 4: Inspector (بازرس میدانی) -->
    <td class="role-cell">
      <button
        type="button"
        role="switch"
        :aria-checked="row.node.permissions.inspector"
        class="perm-switch"
        :class="{ 'is-active': row.node.permissions.inspector }"
        @click="emit('toggle-permission', row.node.id, 'inspector')"
      >
        <span class="switch-handle">
          <Check v-if="row.node.permissions.inspector" class="w-3 h-3 text-white" />
          <X v-else class="w-3 h-3 text-muted" />
        </span>
      </button>
    </td>
  </tr>
</template>

<style scoped>
.matrix-tree-row {
  border-bottom: 1px solid var(--border, #1e293b);
  transition: background-color 0.15s ease;

  &:hover {
    background-color: rgba(59, 130, 246, 0.04);
  }

  &.is-root-level {
    background-color: var(--muted, #1e293b);
    font-weight: 700;

    .node-title {
      font-size: 0.9375rem;
      color: var(--foreground, #f8fafc);
    }
  }

  &.is-section-level {
    background-color: rgba(30, 41, 59, 0.4);
    font-weight: 600;
  }
}

.node-cell {
  padding-block: 0.75rem;
  padding-inline-end: 1rem;
  vertical-align: middle;
  text-align: start;
}

.node-cell-content {
  display: flex;
  align-items: center;
  gap: 0.625rem;
}

.btn-expand {
  display: grid;
  place-items: center;
  width: 1.5rem;
  height: 1.5rem;
  border-radius: var(--radius-sm, 0.25rem);
  color: var(--muted-foreground, #94a3b8);
  background: transparent;
  border: none;
  cursor: pointer;
  transition: all 0.15s ease;

  &:hover {
    color: var(--foreground, #f8fafc);
    background-color: rgba(255, 255, 255, 0.08);
  }
}

.expand-spacer {
  width: 1.5rem;
  height: 1.5rem;
  flex-shrink: 0;
}

.node-icon-wrap {
  display: grid;
  place-items: center;
  width: 1.85rem;
  height: 1.85rem;
  border-radius: var(--radius-md, 0.375rem);
  flex-shrink: 0;

  &.icon-menu {
    background-color: rgba(59, 130, 246, 0.12);
    color: #3b82f6;
  }

  &.icon-constant {
    background-color: rgba(245, 158, 11, 0.12);
    color: #f59e0b;
  }
}

.node-meta {
  display: flex;
  flex-direction: column;
  gap: 0.15rem;
  min-width: 0;
}

.node-title-line {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  flex-wrap: wrap;
}

.node-title {
  font-size: 0.84375rem;
  color: var(--foreground, #f8fafc);
  white-space: nowrap;
}

.type-pill {
  font-size: 0.6875rem;
  font-weight: 600;
  padding-inline: 0.4rem;
  padding-block: 0.1rem;
  border-radius: 9999px;

  &.pill-menu {
    background-color: rgba(59, 130, 246, 0.15);
    color: #60a5fa;
    border: 1px solid rgba(59, 130, 246, 0.25);
  }

  &.pill-constant {
    background-color: rgba(245, 158, 11, 0.15);
    color: #fbbf24;
    border: 1px solid rgba(245, 158, 11, 0.25);
  }
}

.node-code {
  color: var(--muted-foreground, #94a3b8);
  opacity: 0.75;
}

.role-cell {
  text-align: center;
  vertical-align: middle;
  padding: 0.75rem 1rem;
}

.role-locked-badge {
  display: inline-flex;
  align-items: center;
  gap: 0.25rem;
  padding: 0.25rem 0.625rem;
  border-radius: 9999px;
  background-color: rgba(59, 130, 246, 0.1);
  border: 1px solid rgba(59, 130, 246, 0.2);
}

.perm-switch {
  position: relative;
  display: inline-flex;
  align-items: center;
  width: 2.75rem;
  height: 1.5rem;
  border-radius: 9999px;
  background-color: #334155;
  border: 1px solid var(--border, #1e293b);
  cursor: pointer;
  transition: all 0.2s cubic-bezier(0.4, 0, 0.2, 1);
  padding: 2px;

  &.is-active {
    background-color: #10b981;
    border-color: #059669;

    .switch-handle {
      transform: translateX(-1.25rem);
      background-color: #ffffff;
    }
  }

  .switch-handle {
    display: grid;
    place-items: center;
    width: 1.25rem;
    height: 1.25rem;
    border-radius: 50%;
    background-color: #94a3b8;
    transition: transform 0.2s cubic-bezier(0.4, 0, 0.2, 1);
  }
}
</style>

