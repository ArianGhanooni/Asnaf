import { defineStore } from 'pinia';
import { ref, computed } from 'vue';
import { api } from 'src/boot/axios';
import { useSessionStore } from 'src/stores/session';
import { Notify } from 'quasar';

export interface MatrixRolePermissions {
  admin: boolean;
  room: boolean;
  union: boolean;
  inspector: boolean;
}

export type MatrixTargetRole = 'room' | 'union' | 'inspector';

export interface MatrixNode {
  id: string;
  parentId: string | null;
  code: string;
  title: string;
  icon?: string;
  type: 'menu' | 'constant';
  priority: number;
  permissions: MatrixRolePermissions;
  children: MatrixNode[];
}

export interface FlatMatrixRow {
  node: MatrixNode;
  level: number;
  hasChildren: boolean;
  isExpanded: boolean;
  isVisible: boolean;
}

export const usePermissionsMatrixStore = defineStore('permissionsMatrix', () => {
  const tree = ref<MatrixNode[]>([]);
  const loading = ref<boolean>(false);
  const saving = ref<boolean>(false);
  const error = ref<string | null>(null);
  const searchQuery = ref<string>('');
  const filterType = ref<'all' | 'menu' | 'constant'>('all');
  const expandedNodeIds = ref<Set<string>>(new Set());
  const initialSnapshot = ref<string>('');
  const hasUnsavedChanges = ref<boolean>(false);

  const sessionStore = useSessionStore();

  function snapshotState(nodes: MatrixNode[]): string {
    return JSON.stringify(nodes);
  }

  function findNodeRecursive(nodes: MatrixNode[], id: string): MatrixNode | null {
    for (const n of nodes) {
      if (n.id === id) return n;
      if (n.children && n.children.length > 0) {
        const found = findNodeRecursive(n.children, id);
        if (found) return found;
      }
    }
    return null;
  }

  function cascadeToggle(node: MatrixNode, role: MatrixTargetRole, val: boolean): void {
    node.permissions[role] = val;
    if (node.children && node.children.length > 0) {
      for (const child of node.children) {
        cascadeToggle(child, role, val);
      }
    }
  }

  function collectGrantedIds(nodes: MatrixNode[], role: MatrixTargetRole, result: string[]): void {
    for (const n of nodes) {
      if (
        n.permissions[role] &&
        n.id !== '00000000-0000-0000-0000-000000000002' &&
        n.code !== 'CONSTANTS_SYSTEM_ROOT'
      ) {
        result.push(n.id);
      }
      if (n.children && n.children.length > 0) {
        collectGrantedIds(n.children, role, result);
      }
    }
  }

  function getAllNodeIds(nodes: MatrixNode[], acc: string[]): void {
    for (const n of nodes) {
      acc.push(n.id);
      if (n.children && n.children.length > 0) {
        getAllNodeIds(n.children, acc);
      }
    }
  }

  async function fetchMatrix(): Promise<void> {
    loading.value = true;
    error.value = null;
    try {
      const response = await api.get<MatrixNode[]>('/ConstantPermission/GetMatrixTree');
      const data = response.data || [];
      tree.value = data;
      initialSnapshot.value = snapshotState(data);
      hasUnsavedChanges.value = false;

      // Expand top-level roots by default
      const defaultExpanded = new Set<string>();
      for (const root of data) {
        defaultExpanded.add(root.id);
        if (root.children) {
          for (const c of root.children) {
            defaultExpanded.add(c.id);
          }
        }
      }
      expandedNodeIds.value = defaultExpanded;
    } catch (err: unknown) {
      const msg = err && typeof err === 'object' && 'message' in err ? String(err.message) : 'خطا در بارگذاری ماتریس';
      error.value = msg;
      Notify.create({ type: 'negative', message: 'خطا در بارگذاری ساختار ماتریس دسترسی‌ها' });
    } finally {
      loading.value = false;
    }
  }

  function togglePermission(nodeId: string, role: MatrixTargetRole, explicitValue?: boolean): void {
    const node = findNodeRecursive(tree.value, nodeId);
    if (!node) return;

    const nextVal = explicitValue !== undefined ? explicitValue : !node.permissions[role];
    cascadeToggle(node, role, nextVal);

    hasUnsavedChanges.value = snapshotState(tree.value) !== initialSnapshot.value;
  }

  function toggleExpand(nodeId: string): void {
    const next = new Set(expandedNodeIds.value);
    if (next.has(nodeId)) {
      next.delete(nodeId);
    } else {
      next.add(nodeId);
    }
    expandedNodeIds.value = next;
  }

  function expandAll(): void {
    const allIds: string[] = [];
    getAllNodeIds(tree.value, allIds);
    expandedNodeIds.value = new Set(allIds);
  }

  function collapseAll(): void {
    expandedNodeIds.value = new Set();
  }

  async function saveMatrix(): Promise<boolean> {
    saving.value = true;
    try {
      const roomIds: string[] = [];
      const unionIds: string[] = [];
      const inspectorIds: string[] = [];

      collectGrantedIds(tree.value, 'room', roomIds);
      collectGrantedIds(tree.value, 'union', unionIds);
      collectGrantedIds(tree.value, 'inspector', inspectorIds);

      await api.post('/ConstantPermission/BatchUpdateMatrix', {
        roomConstantIds: roomIds,
        unionConstantIds: unionIds,
        inspectorConstantIds: inspectorIds,
      });

      initialSnapshot.value = snapshotState(tree.value);
      hasUnsavedChanges.value = false;

      Notify.create({
        type: 'positive',
        message: 'ماتریس سطوح دسترسی با موفقیت در پایگاه‌داده ذخیره شد.',
        position: 'top',
      });

      // Synchronize active session permissions immediately
      await sessionStore.loadActivePermissions();

      return true;
    } catch (err: unknown) {
      const msg =
        err && typeof err === 'object' && 'response' in err
          ? String((err as { response?: { data?: string } }).response?.data ?? 'خطا در ذخیره ماتریس')
          : 'خطا در ذخیره ماتریس دسترسی‌ها';
      Notify.create({ type: 'negative', message: msg, position: 'top' });
      return false;
    } finally {
      saving.value = false;
    }
  }

  const flattenedRows = computed<FlatMatrixRow[]>(() => {
    const rows: FlatMatrixRow[] = [];
    const query = searchQuery.value.trim().toLowerCase();
    const fType = filterType.value;

    function traverse(nodes: MatrixNode[], level: number, parentVisible: boolean): void {
      for (const node of nodes) {
        const matchesQuery = !query || node.title.toLowerCase().includes(query) || node.code.toLowerCase().includes(query);
        const matchesType = fType === 'all' || node.type === fType;
        const isSelfVisible = parentVisible && matchesType && (matchesQuery || !query);
        const hasChildren = Boolean(node.children && node.children.length > 0);
        const isExpanded = expandedNodeIds.value.has(node.id);

        rows.push({
          node,
          level,
          hasChildren,
          isExpanded,
          isVisible: parentVisible,
        });

        if (hasChildren && (isExpanded || query)) {
          traverse(node.children, level + 1, parentVisible && isExpanded);
        }
      }
    }

    traverse(tree.value, 0, true);
    return rows;
  });

  return {
    tree,
    loading,
    saving,
    error,
    searchQuery,
    filterType,
    expandedNodeIds,
    hasUnsavedChanges,
    flattenedRows,
    fetchMatrix,
    togglePermission,
    toggleExpand,
    expandAll,
    collapseAll,
    saveMatrix,
  };
});

