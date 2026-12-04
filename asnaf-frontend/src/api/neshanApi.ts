import { api } from 'src/boot/axios';
import type { Coordinate } from '@neshan-maps-platform/ol/coordinate';
import type {
  PrimaryReverseResult,
  SearchResult,
} from '@neshan-maps-platform/vue3-openlayers/dist/types/store/markers/markers.model';
import type { RouteTypes } from '@neshan-maps-platform/vue3-openlayers/dist/types/static/index.model';
import type { Api as NeshanOlApi } from '@neshan-maps-platform/vue3-openlayers/dist/types/apis/apis.model';

export interface NeshanReverseResultDTO {
  readonly formattedAddress?: string | null;
  readonly neighbourhood?: string | null;
  readonly municipalityZone?: string | null;
  readonly city?: string | null;
  readonly state?: string | null;
  readonly routeName?: string | null;
  readonly matchedConstantNeighborhoodId?: string | null;
}

export interface NeshanSearchItemDTO {
  readonly title?: string | null;
  readonly address?: string | null;
  readonly neighbourhood?: string | null;
  readonly category?: string | null;
  readonly type?: string | null;
  readonly region?: string | null;
  readonly latitude: number;
  readonly longitude: number;
}

export interface NeshanSearchResultDTO {
  readonly count: number;
  readonly items: NeshanSearchItemDTO[];
}

export interface NeshanDirectionStepDTO {
  readonly name: string;
  readonly instruction: string;
  readonly type: string;
  readonly modifier?: string | null;
  readonly bearingAfter?: number | null;
  readonly distanceMeters: number;
  readonly distanceText: string;
  readonly durationSeconds: number;
  readonly durationText: string;
  readonly encodedPolyline: string;
  readonly startLatitude: number;
  readonly startLongitude: number;
}

export interface NeshanDirectionRouteDTO {
  readonly summary: string;
  readonly distanceMeters: number;
  readonly distanceText: string;
  readonly durationSeconds: number;
  readonly durationText: string;
  readonly encodedPolyline: string;
  readonly coordinates: [number, number][];
  readonly steps: NeshanDirectionStepDTO[];
}

export interface NeshanDirectionResultDTO {
  readonly status: string;
  readonly routes: NeshanDirectionRouteDTO[];
}

export function decodeEncodedPolyline(encoded: string): [number, number][] {
  const coords: [number, number][] = [];
  if (!encoded) return coords;

  let index = 0;
  const len = encoded.length;
  let lat = 0;
  let lng = 0;

  while (index < len) {
    let b = 0;
    let shift = 0;
    let result = 0;
    do {
      b = encoded.charCodeAt(index++) - 63;
      result |= (b & 0x1f) << shift;
      shift += 5;
    } while (b >= 0x20 && index < len);
    const dlat = (result & 1) !== 0 ? ~(result >> 1) : result >> 1;
    lat += dlat;

    shift = 0;
    result = 0;
    do {
      if (index >= len) break;
      b = encoded.charCodeAt(index++) - 63;
      result |= (b & 0x1f) << shift;
      shift += 5;
    } while (b >= 0x20 && index < len);
    const dlng = (result & 1) !== 0 ? ~(result >> 1) : result >> 1;
    lng += dlng;

    coords.push([Number((lat / 1e5).toFixed(6)), Number((lng / 1e5).toFixed(6))]);
  }

  return coords;
}

function asRouteType(val: string | null | undefined): RouteTypes {
  return (val || 'neighborhood_landmark') as RouteTypes;
}

export const neshanApi = {
  async reverse(
    lat: number,
    lng: number,
    signal?: AbortSignal,
  ): Promise<NeshanReverseResultDTO> {
    const response = await api.get<NeshanReverseResultDTO>('/api/v1/neshan/reverse', {
      params: { lat, lng },
      ...(signal ? { signal } : {}),
    });
    return response.data;
  },

  async search(
    term: string,
    lat?: number,
    lng?: number,
    signal?: AbortSignal,
  ): Promise<NeshanSearchResultDTO> {
    const query: Record<string, string | number> = { term: term.trim() };
    if (typeof lat === 'number' && Number.isFinite(lat)) query.lat = lat;
    if (typeof lng === 'number' && Number.isFinite(lng)) query.lng = lng;

    const response = await api.get<NeshanSearchResultDTO>('/api/v1/neshan/search', {
      params: query,
      ...(signal ? { signal } : {}),
    });
    return response.data || { count: 0, items: [] };
  },

  async direction(
    params: {
      originLat: number;
      originLng: number;
      destLat: number;
      destLng: number;
      type?: 'car' | 'motorcycle';
      traffic?: boolean;
      alternative?: boolean;
    },
    signal?: AbortSignal,
  ): Promise<NeshanDirectionResultDTO> {
    const response = await api.get<NeshanDirectionResultDTO>('/api/v1/neshan/direction', {
      params: {
        originLat: params.originLat,
        originLng: params.originLng,
        destLat: params.destLat,
        destLng: params.destLng,
        type: params.type ?? 'car',
        traffic: params.traffic ?? true,
        alternative: params.alternative ?? true,
      },
      ...(signal ? { signal } : {}),
    });
    const data = response.data || { status: 'OK', routes: [] };
    return {
      status: data.status || 'OK',
      routes: (data.routes || []).map((route) => ({
        ...route,
        coordinates:
          Array.isArray(route.coordinates) && route.coordinates.length > 0
            ? route.coordinates
            : decodeEncodedPolyline(route.encodedPolyline || ''),
      })),
    };
  },

  createAuthenticatedOlApi(): NeshanOlApi {
    return {
      REVERSE: async (lng: number, lat: number): Promise<PrimaryReverseResult> => {
        const res = await neshanApi.reverse(lat, lng);
        return {
          city: res.city ?? null,
          district: null,
          formatted_address: res.formattedAddress ?? null,
          in_odd_even_zone: false,
          in_traffic_zone: false,
          municipality_zone: res.municipalityZone ?? null,
          neighbourhood: res.neighbourhood ?? null,
          place: res.neighbourhood ?? null,
          route_name: res.routeName ?? null,
          route_type: null,
          state: res.state ?? null,
          status: 'OK',
          village: null,
        };
      },
      SEARCH: async (term: string, coords: Coordinate): Promise<SearchResult> => {
        const lng = coords?.[0];
        const lat = coords?.[1];
        const res = await neshanApi.search(term, lat, lng);
        return {
          count: res.count,
          items: (res.items || []).map((item) => ({
            category: item.category || 'place',
            location: {
              x: item.longitude,
              y: item.latitude,
            },
            neighbourhood: item.neighbourhood || '',
            region: item.region || '',
            title: item.title || item.address || '',
            type: asRouteType(item.type),
            address: item.address || '',
          })),
        };
      },
    };
  },
};
