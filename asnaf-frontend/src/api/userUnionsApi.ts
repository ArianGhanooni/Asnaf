import { api } from 'src/boot/axios';
import type {
  UserUnionDTO,
  CreateUserUnionPayload,
  UpdateUserUnionPayload,
  UserUnionStatusResult,
} from 'src/types/asnaf';

export const userUnionsApi = {
  async getAll(unionId?: string, signal?: AbortSignal): Promise<UserUnionDTO[]> {
    const params: Record<string, string> = {};
    if (unionId) params.unionId = unionId;

    const response = await api.get<UserUnionDTO[]>('/UserUnions', {
      params,
      ...(signal ? { signal } : {}),
    });
    return response.data || [];
  },

  async create(payload: CreateUserUnionPayload): Promise<UserUnionDTO> {
    const response = await api.post<UserUnionDTO>('/UserUnions', payload);
    return response.data;
  },

  async update(payload: UpdateUserUnionPayload): Promise<UserUnionDTO> {
    const response = await api.put<UserUnionDTO>('/UserUnions', payload);
    return response.data;
  },

  async toggleStatus(id: string): Promise<UserUnionStatusResult> {
    const response = await api.patch<UserUnionStatusResult>(`/UserUnions/ToggleStatus/${id}`);
    return response.data;
  },

  async remove(id: string): Promise<void> {
    await api.delete(`/UserUnions/${id}`);
  },
};

