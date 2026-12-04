import { api, baseURL } from 'src/boot/axios';

export interface InspectorMonitoringDTO {
  readonly inspectorId: string;
  readonly baseProfileId: string;
  readonly fusionUserId: string;
  readonly fullName: string;
  readonly phoneNumber: string;
  readonly nationalCode: string;
  readonly unionId?: string | null;
  readonly unionName?: string | null;
  readonly score: number;
  readonly isActive: boolean;
  readonly activeMissionsCount: number;
  readonly assignedNeighborhoodIds: string[];
  readonly lastLatitude?: number | null;
  readonly lastLongitude?: number | null;
  readonly lastLocationAt?: string | null;
  readonly isOnline?: boolean;
  readonly hasActiveLocation?: boolean;
}

export interface FetchInspectorsParams {
  unionId?: string | undefined;
  onlyActive?: boolean | undefined;
  activeOnly?: boolean | undefined;
  search?: string | undefined;
}

export const inspectorsApi = {
  async getAll(
    params?: FetchInspectorsParams,
    signal?: AbortSignal,
  ): Promise<InspectorMonitoringDTO[]> {
    const query: Record<string, string | boolean> = {};
    if (params?.unionId?.trim()) query.unionId = params.unionId.trim();
    if (typeof params?.onlyActive === 'boolean') query.onlyActive = params.onlyActive;
    else if (typeof params?.activeOnly === 'boolean') query.onlyActive = params.activeOnly;
    if (params?.search?.trim()) query.search = params.search.trim();

    const response = await api.get<InspectorMonitoringDTO[]>('/Inspectors', {
      params: query,
      ...(signal ? { signal } : {}),
    });
    return response.data || [];
  },

  async updateLocation(coords: { latitude: number; longitude: number }): Promise<boolean> {
    const response = await api.post<boolean>('/Inspectors/location', coords);
    return response.data;
  },

  async clearLocation(): Promise<boolean> {
    const response = await api.delete<boolean>('/Inspectors/location');
    return response.data;
  },

  clearLocationKeepalive(token: string): void {
    if (typeof fetch === 'undefined' || !token) return;
    const url = `${baseURL.replace(/\/$/, '')}/Inspectors/location`;
    try {
      void fetch(url, {
        method: 'DELETE',
        headers: { Authorization: `Bearer ${token}` },
        keepalive: true,
      });
    } catch {
      // ignore unload network errors
    }
  },
};
