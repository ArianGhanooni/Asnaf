import { defineStore } from 'pinia';
import { ref, computed } from 'vue';
import { api } from 'src/boot/axios';
import type { AhvazNeighborhood } from 'src/utils/ahvazNeighborhoods';
import { REGIONS_ROOT_ID, AHVAZ_CENTER } from 'src/utils/ahvazNeighborhoods';

export type TargetMapType = 'monitoring' | 'heatmap' | 'regional';

export interface CustomZone {
  readonly id: string;
  readonly name: string;
  readonly region: string;
  readonly color: string;
  readonly description: string;
  readonly polygon: [number, number][]; // [[lat, lng], ...]
  readonly center: [number, number]; // [lat, lng]
  readonly targetMaps: TargetMapType[];
  readonly createdAt: string;
  readonly updatedAt?: string | undefined;
}

export interface CreateCustomZoneInput {
  name: string;
  region: string;
  color: string;
  description?: string | undefined;
  polygon: [number, number][];
  targetMaps: TargetMapType[];
}

const STORAGE_KEY = 'asnaf_custom_zones_v1';
const CONSTANT_NODE_TYPE = 'CUSTOM_ZONES_GEOJSON';

export function calculatePolygonCenter(polygon: [number, number][]): [number, number] {
  if (!polygon || polygon.length === 0) return [...AHVAZ_CENTER];
  // Exclude closing duplicate vertex if present
  const pts =
    polygon.length > 1 &&
    polygon[0]?.[0] === polygon[polygon.length - 1]?.[0] &&
    polygon[0]?.[1] === polygon[polygon.length - 1]?.[1]
      ? polygon.slice(0, -1)
      : polygon;

  if (pts.length === 0) return [...AHVAZ_CENTER];

  let latSum = 0;
  let lngSum = 0;
  for (const pt of pts) {
    latSum += pt[0];
    lngSum += pt[1];
  }
  return [latSum / pts.length, lngSum / pts.length];
}

export function ensureClosedRing(polygon: [number, number][]): [number, number][] {
  if (polygon.length < 3) return polygon;
  const first = polygon[0];
  const last = polygon[polygon.length - 1];
  if (first && last && (first[0] !== last[0] || first[1] !== last[1])) {
    return [...polygon, [first[0], first[1]]];
  }
  return [...polygon];
}

export function customZoneToNeighborhood(zone: CustomZone): AhvazNeighborhood {
  return {
    id: zone.id,
    constantId: zone.id,
    constantValue: `CUSTOM_ZONE_${zone.id}`,
    name: zone.name,
    aliases: [],
    region: zone.region || 'اهواز',
    regionConstantId: REGIONS_ROOT_ID,
    center: zone.center,
    polygon: ensureClosedRing(zone.polygon),
    description: zone.description || `حریم اختصاصی ${zone.name}`,
  };
}

function readFromLocalStorage(): CustomZone[] {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return [];
    const parsed: unknown = JSON.parse(raw);
    if (!Array.isArray(parsed)) return [];
    return parsed.filter(
      (item): item is CustomZone =>
        typeof item === 'object' &&
        item !== null &&
        typeof (item as CustomZone).id === 'string' &&
        typeof (item as CustomZone).name === 'string' &&
        Array.isArray((item as CustomZone).polygon),
    );
  } catch {
    return [];
  }
}

function writeToLocalStorage(zones: CustomZone[]): void {
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(zones));
  } catch (err) {
    console.warn('[ZonesStore] Failed to write localStorage:', err);
  }
}

export const useZonesStore = defineStore('zones', () => {
  const zones = ref<CustomZone[]>(readFromLocalStorage());
  const loading = ref(false);
  const syncing = ref(false);
  const lastSyncError = ref<string | null>(null);
  const hasLoadedFromServer = ref(false);

  const monitoringZones = computed<CustomZone[]>(() =>
    zones.value.filter((z) => z.targetMaps.includes('monitoring')),
  );

  const heatmapZones = computed<CustomZone[]>(() =>
    zones.value.filter((z) => z.targetMaps.includes('heatmap')),
  );

  const regionalZones = computed<CustomZone[]>(() =>
    zones.value.filter((z) => z.targetMaps.includes('regional')),
  );

  const monitoringNeighborhoods = computed<AhvazNeighborhood[]>(() =>
    monitoringZones.value.map(customZoneToNeighborhood),
  );

  const heatmapNeighborhoods = computed<AhvazNeighborhood[]>(() =>
    heatmapZones.value.map(customZoneToNeighborhood),
  );

  const regionalNeighborhoods = computed<AhvazNeighborhood[]>(() =>
    regionalZones.value.map(customZoneToNeighborhood),
  );

  async function syncToServer(): Promise<boolean> {
    syncing.value = true;
    lastSyncError.value = null;
    try {
      const payloadJson = JSON.stringify(zones.value);
      await api.put(
        `/Constant/StoreJsonData/${REGIONS_ROOT_ID}`,
        JSON.stringify(payloadJson),
        {
          params: { nodeType: CONSTANT_NODE_TYPE },
          headers: { 'Content-Type': 'application/json' },
        },
      );
      return true;
    } catch (err) {
      lastSyncError.value = 'ذخیره در کش محلی انجام شد (عدم دسترسی موقت به سرویس ثوابت دیتابیس)';
      console.warn('[ZonesStore] Server sync fallback to local cache:', err);
      return false;
    } finally {
      syncing.value = false;
    }
  }

  async function loadZones(force = false): Promise<void> {
    if (hasLoadedFromServer.value && !force) return;
    loading.value = true;
    lastSyncError.value = null;
    try {
      const resp = await api.get<unknown>(`/Constant/RetrieveJsonData/${REGIONS_ROOT_ID}`, {
        params: { nodeType: CONSTANT_NODE_TYPE },
      });
      const rawData = resp.data;
      let parsed: unknown = null;
      if (typeof rawData === 'string' && rawData.trim().length > 0) {
        parsed = JSON.parse(rawData);
      } else if (Array.isArray(rawData)) {
        parsed = rawData;
      }

      if (Array.isArray(parsed)) {
        const validZones = parsed.filter(
          (item): item is CustomZone =>
            typeof item === 'object' &&
            item !== null &&
            typeof (item as CustomZone).id === 'string' &&
            typeof (item as CustomZone).name === 'string' &&
            Array.isArray((item as CustomZone).polygon),
        );
        zones.value = validZones;
        writeToLocalStorage(validZones);
      }
      hasLoadedFromServer.value = true;
    } catch (err) {
      // Fall back smoothly to localStorage cache
      zones.value = readFromLocalStorage();
      console.warn('[ZonesStore] Loaded zones from local cache (server unavailable):', err);
    } finally {
      loading.value = false;
    }
  }

  async function addZone(input: CreateCustomZoneInput): Promise<CustomZone> {
    const closedPoly = ensureClosedRing(input.polygon);
    const newZone: CustomZone = {
      id: `zone_${Date.now()}_${Math.random().toString(36).slice(2, 7)}`,
      name: input.name.trim(),
      region: input.region.trim() || 'منطقه ۱',
      color: input.color || '#2563eb',
      description: input.description?.trim() || '',
      polygon: closedPoly,
      center: calculatePolygonCenter(closedPoly),
      targetMaps: input.targetMaps.length > 0 ? [...input.targetMaps] : ['monitoring', 'heatmap'],
      createdAt: new Date().toISOString(),
    };

    zones.value = [newZone, ...zones.value];
    writeToLocalStorage(zones.value);
    await syncToServer();
    return newZone;
  }

  async function updateZone(
    id: string,
    patch: Partial<Omit<CustomZone, 'id' | 'createdAt'>>,
  ): Promise<CustomZone | null> {
    const idx = zones.value.findIndex((z) => z.id === id);
    if (idx === -1) return null;

    const existing = zones.value[idx]!;
    const updatedPoly = patch.polygon ? ensureClosedRing(patch.polygon) : existing.polygon;
    const updated: CustomZone = {
      ...existing,
      ...patch,
      polygon: updatedPoly,
      center: patch.polygon ? calculatePolygonCenter(updatedPoly) : existing.center,
      updatedAt: new Date().toISOString(),
    };

    const next = [...zones.value];
    next[idx] = updated;
    zones.value = next;
    writeToLocalStorage(zones.value);
    await syncToServer();
    return updated;
  }

  async function removeZone(id: string): Promise<void> {
    zones.value = zones.value.filter((z) => z.id !== id);
    writeToLocalStorage(zones.value);
    await syncToServer();
  }

  async function clearAllZones(): Promise<void> {
    zones.value = [];
    writeToLocalStorage([]);
    await syncToServer();
  }

  return {
    zones,
    loading,
    syncing,
    lastSyncError,
    monitoringZones,
    heatmapZones,
    regionalZones,
    monitoringNeighborhoods,
    heatmapNeighborhoods,
    regionalNeighborhoods,
    loadZones,
    addZone,
    updateZone,
    removeZone,
    clearAllZones,
    syncToServer,
  };
});
