import { api } from 'src/boot/axios';
import type { ConstantDTO } from 'src/types/constants';
import type {
  UnionDTO,
  UnionLookupItemDTO,
  CreateUnionPayload,
  UpdateUnionPayload,
} from 'src/types/asnaf';

export interface FetchUnionsParams {
  search?: string | undefined;
  categoryId?: string | undefined;
}

export const unionsApi = {
  async getAll(params?: FetchUnionsParams, signal?: AbortSignal): Promise<UnionDTO[]> {
    const query: Record<string, string> = {};
    if (params?.search?.trim()) query.search = params.search.trim();
    if (params?.categoryId?.trim()) query.categoryId = params.categoryId.trim();

    const response = await api.get<UnionDTO[]>('/Unions', {
      params: query,
      ...(signal ? { signal } : {}),
    });
    return response.data || [];
  },

  async getById(id: string, signal?: AbortSignal): Promise<UnionDTO> {
    const response = await api.get<UnionDTO>(`/Unions/${id}`, {
      ...(signal ? { signal } : {}),
    });
    return response.data;
  },

  async getCategoriesLookup(signal?: AbortSignal): Promise<UnionLookupItemDTO[]> {
    try {
      const roots = await api.get<ConstantDTO[]>('/Constant', { ...(signal ? { signal } : {}) });
      const root = (roots.data || []).find((c) => c.constantValue === 'UNION_CATEGORIES');
      if (!root?.id) return [];
      const children = await api.get<ConstantDTO[]>(`/Constant/ChildsByRootId/${root.id}`, {
        ...(signal ? { signal } : {}),
      });
      return (children.data || []).map((c) => ({
        id: c.id,
        title: c.title,
        constantValue: c.constantValue || '',
        priority: c.priority ?? 0,
        color: c.color ?? null,
        icon: c.icon ?? null,
      }));
    } catch {
      return [];
    }
  },

  async getRoleTitlesLookup(signal?: AbortSignal): Promise<UnionLookupItemDTO[]> {
    try {
      const roots = await api.get<ConstantDTO[]>('/Constant', { ...(signal ? { signal } : {}) });
      const root = (roots.data || []).find((c) => c.constantValue === 'UNION_USER_ROLE_TITLES');
      if (!root?.id) return [];
      const children = await api.get<ConstantDTO[]>(`/Constant/ChildsByRootId/${root.id}`, {
        ...(signal ? { signal } : {}),
      });
      return (children.data || []).map((c) => ({
        id: c.id,
        title: c.title,
        constantValue: c.constantValue || '',
        priority: c.priority ?? 0,
        color: c.color ?? null,
        icon: c.icon ?? null,
      }));
    } catch {
      return [];
    }
  },

  async create(payload: CreateUnionPayload): Promise<UnionDTO> {
    const response = await api.post<UnionDTO>('/Unions', payload);
    return response.data;
  },

  async update(payload: UpdateUnionPayload): Promise<UnionDTO> {
    const response = await api.put<UnionDTO>('/Unions', payload);
    return response.data;
  },

  async remove(id: string): Promise<void> {
    await api.delete(`/Unions/${id}`);
  },
};

