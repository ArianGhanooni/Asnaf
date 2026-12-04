import { defineStore } from 'pinia';
import { ref } from 'vue';
import axios from 'axios';
import { api } from 'src/boot/axios';
import type { ConstantDTO, ConstantTreeNode, ConstantFormPayload } from 'src/types/constants';

function extractErrorMsg(err: unknown, defaultMsg: string): string {
  if (axios.isAxiosError(err)) {
    if (err.response?.status === 401) {
      return 'نشست کاربری شما نامعتبر یا منقضی شده است. لطفاً یک‌بار خارج شده و مجدداً وارد سامانه شوید.';
    }
    if (err.response?.status === 403) {
      return 'شما مجوز لازم برای انجام این عملیات را ندارید.';
    }
  }
  return err instanceof Error ? err.message : defaultMsg;
}

function mapDtoToTreeNode(dto: ConstantDTO): ConstantTreeNode {
  return {
    id: dto.id,
    label: dto.title || '(بدون عنوان)',
    icon: dto.icon || 'folder',
    iconColor: dto.color || (dto.disabled ? 'grey' : 'primary'),
    disabled: !!dto.disabled,
    data: dto,
    children: [],
    lazy: true,
  };
}

export const useConstantsStore = defineStore('constants', () => {
  const rootConstants = ref<ConstantDTO[]>([]);
  const treeNodes = ref<ConstantTreeNode[]>([]);
  const selectedNode = ref<ConstantDTO | null>(null);
  const loading = ref<boolean>(false);
  const saving = ref<boolean>(false);
  const deleting = ref<boolean>(false);
  const error = ref<string | null>(null);

  function findAndSetChildren(
    nodes: ConstantTreeNode[],
    parentId: string,
    children: ConstantTreeNode[],
  ): boolean {
    for (const node of nodes) {
      if (node.id === parentId) {
        node.children = children;
        node.lazy = false;
        return true;
      }
      if (node.children && node.children.length > 0) {
        if (findAndSetChildren(node.children, parentId, children)) {
          return true;
        }
      }
    }
    return false;
  }

  function findAndUpdate(nodes: ConstantTreeNode[], updated: ConstantDTO): boolean {
    for (const node of nodes) {
      if (node.id === updated.id) {
        node.label = updated.title || '(بدون عنوان)';
        if (updated.icon) node.icon = updated.icon;
        if (updated.color) node.iconColor = updated.color;
        node.disabled = !!updated.disabled;
        node.data = updated;
        return true;
      }
      if (node.children && node.children.length > 0) {
        if (findAndUpdate(node.children, updated)) {
          return true;
        }
      }
    }
    return false;
  }

  function findAndRemove(nodes: ConstantTreeNode[], id: string): boolean {
    const idx = nodes.findIndex((n) => n.id === id);
    if (idx !== -1) {
      nodes.splice(idx, 1);
      return true;
    }
    for (const node of nodes) {
      if (node.children && node.children.length > 0) {
        if (findAndRemove(node.children, id)) {
          return true;
        }
      }
    }
    return false;
  }

  async function fetchRoots(): Promise<void> {
    loading.value = true;
    error.value = null;
    try {
      const response = await api.get<ConstantDTO[]>('/Constant');
      const data = response.data || [];
      rootConstants.value = data;
      treeNodes.value = data.map(mapDtoToTreeNode);
      if (selectedNode.value) {
        const stillExists = data.find((d) => d.id === selectedNode.value?.id);
        if (!stillExists) selectedNode.value = null;
      }
    } catch (err) {
      const msg = extractErrorMsg(err, 'خطا در واکشی تعاریف پایه از سرور');
      error.value = msg;
    } finally {
      loading.value = false;
    }
  }

  async function fetchChildren(parentId: string): Promise<ConstantTreeNode[]> {
    try {
      const response = await api.get<ConstantDTO[]>(`/Constant/ChildsByRootId/${parentId}`);
      const data = response.data || [];
      const childNodes = data.map(mapDtoToTreeNode);
      findAndSetChildren(treeNodes.value, parentId, childNodes);
      return childNodes;
    } catch (err) {
      const msg = extractErrorMsg(err, 'خطا در واکشی زیرشاخه‌ها');
      error.value = msg;
      return [];
    }
  }

  async function fetchChildrenByRootCode(rootCode: string): Promise<ConstantDTO[]> {
    try {
      if (rootConstants.value.length === 0) {
        await fetchRoots();
      }
      const root = rootConstants.value.find(
        (c) => (c.constantValue || '').trim().toUpperCase() === rootCode.trim().toUpperCase() && !c.hidden && !c.disabled,
      );
      if (!root) return [];

      const response = await api.get<ConstantDTO[]>(`/Constant/ChildsByRootId/${root.id}`);
      const list = Array.isArray(response.data) ? response.data : [];
      return list
        .filter((item) => !item.hidden && !item.disabled)
        .sort((a, b) => (a.priority ?? 0) - (b.priority ?? 0));
    } catch (err) {
      const msg = extractErrorMsg(err, 'خطا در واکشی زیرشاخه‌های ثابت');
      error.value = msg;
      return [];
    }
  }

  async function createConstant(payload: ConstantFormPayload): Promise<ConstantDTO | null> {
    saving.value = true;
    error.value = null;
    try {
      const dtoPayload: Partial<ConstantDTO> = {
        parentId: payload.parentId || null,
        title: payload.title.trim(),
        constantValue: payload.constantValue ? payload.constantValue.trim() : null,
        desc: payload.desc ? payload.desc.trim() : null,
        priority: payload.priority ?? 0,
        color: payload.color || null,
        icon: payload.icon || null,
        disabled: !!payload.disabled,
      };

      const response = await api.post<ConstantDTO>('/Constant', dtoPayload);
      const created = response.data;

      if (!created.parentId) {
        // Root node
        rootConstants.value.push(created);
        treeNodes.value.push(mapDtoToTreeNode(created));
      } else {
        // Child node: re-fetch parent's children
        await fetchChildren(created.parentId);
      }

      selectedNode.value = created;
      return created;
    } catch (err) {
      const msg = extractErrorMsg(err, 'خطا در ثبت اطلاعات ثابت');
      error.value = msg;
      throw new Error(msg);
    } finally {
      saving.value = false;
    }
  }

  async function updateConstant(payload: ConstantFormPayload): Promise<ConstantDTO | null> {
    if (!payload.id) throw new Error('شناسه ثابت برای ویرایش مشخص نیست');
    saving.value = true;
    error.value = null;
    try {
      const dtoPayload: Partial<ConstantDTO> = {
        id: payload.id,
        parentId: payload.parentId || null,
        title: payload.title.trim(),
        constantValue: payload.constantValue ? payload.constantValue.trim() : null,
        desc: payload.desc ? payload.desc.trim() : null,
        priority: payload.priority ?? 0,
        color: payload.color || null,
        icon: payload.icon || null,
        disabled: !!payload.disabled,
      };

      const response = await api.put<ConstantDTO>('/Constant', dtoPayload);
      const updated = response.data || (dtoPayload as ConstantDTO);

      findAndUpdate(treeNodes.value, updated);
      if (selectedNode.value?.id === updated.id) {
        selectedNode.value = { ...selectedNode.value, ...updated };
      }

      return updated;
    } catch (err) {
      const msg = extractErrorMsg(err, 'خطا در به‌روزرسانی ثابت');
      error.value = msg;
      throw new Error(msg);
    } finally {
      saving.value = false;
    }
  }

  async function deleteConstant(id: string): Promise<boolean> {
    deleting.value = true;
    error.value = null;
    try {
      await api.delete(`/Constant/${id}`);
      findAndRemove(treeNodes.value, id);
      rootConstants.value = rootConstants.value.filter((r) => r.id !== id);
      if (selectedNode.value?.id === id) {
        selectedNode.value = null;
      }
      return true;
    } catch (err) {
      const msg = extractErrorMsg(err, 'خطا در حذف ثابت');
      error.value = msg;
      throw new Error(msg);
    } finally {
      deleting.value = false;
    }
  }

  function selectNode(node: ConstantDTO | null): void {
    selectedNode.value = node;
  }

  return {
    rootConstants,
    treeNodes,
    selectedNode,
    loading,
    saving,
    deleting,
    error,
    fetchRoots,
    fetchChildren,
    fetchChildrenByRootCode,
    createConstant,
    updateConstant,
    deleteConstant,
    selectNode,
  };
});
