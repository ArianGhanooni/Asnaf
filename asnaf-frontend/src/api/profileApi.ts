import { api } from 'src/boot/axios';
import type { UpdateMyProfilePayload, UserProfileDTO } from 'src/types/auth';

export const profileApi = {
  async getMe(signal?: AbortSignal): Promise<UserProfileDTO> {
    const response = await api.get<UserProfileDTO>('/Profile/Me', {
      ...(signal ? { signal } : {}),
    });
    return response.data;
  },

  async updateMe(payload: UpdateMyProfilePayload): Promise<UserProfileDTO> {
    const response = await api.put<UserProfileDTO>('/Profile/Me', payload);
    return response.data;
  },
};

