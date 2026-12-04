import Feature from '@neshan-maps-platform/ol/Feature';
import type OlMap from '@neshan-maps-platform/ol/Map';
import type { Coordinate } from '@neshan-maps-platform/ol/coordinate';
import { boundingExtent } from '@neshan-maps-platform/ol/extent';
import Point from '@neshan-maps-platform/ol/geom/Point';
import Polygon from '@neshan-maps-platform/ol/geom/Polygon';
import { fromLonLat, toLonLat } from '@neshan-maps-platform/ol/proj';
import CircleStyle from '@neshan-maps-platform/ol/style/Circle';
import Fill from '@neshan-maps-platform/ol/style/Fill';
import Stroke from '@neshan-maps-platform/ol/style/Stroke';
import Style from '@neshan-maps-platform/ol/style/Style';
import Text from '@neshan-maps-platform/ol/style/Text';
import {
  AHVAZ_BOUNDS,
  AHVAZ_CENTER,
  AHVAZ_DEFAULT_ZOOM,
  isInAhvazBounds,
  isValidCoordinate,
  matchNeighborhoodByName,
  type AhvazNeighborhood,
} from 'src/utils/ahvazNeighborhoods';

export function toOlCoord(lat: number, lng: number): Coordinate {
  return fromLonLat([lng, lat]);
}

export function fromOlCoord(coord: Coordinate): [number, number] {
  const [lng = AHVAZ_CENTER[1], lat = AHVAZ_CENTER[0]] = toLonLat(coord);
  return [Number(lat.toFixed(6)), Number(lng.toFixed(6))];
}

export function toOlPolygonCoords(polygon: [number, number][]): Coordinate[][] {
  return [polygon.map(([lat, lng]) => fromLonLat([lng, lat]))];
}

export function hexWithAlpha(hex: string, alpha: number): string {
  const clean = hex.replace('#', '');
  if (clean.length !== 6) return hex;
  const num = parseInt(clean, 16);
  const r = (num >> 16) & 255;
  const g = (num >> 8) & 255;
  const b = num & 255;
  return `rgba(${r}, ${g}, ${b}, ${Math.max(0, Math.min(1, alpha))})`;
}

export function fitAhvazExtent(map: OlMap): void {
  const [[minLat, minLng], [maxLat, maxLng]] = AHVAZ_BOUNDS;
  const extent = boundingExtent([fromLonLat([minLng, minLat]), fromLonLat([maxLng, maxLat])]);
  map.getView().fit(extent, {
    padding: [20, 20, 20, 20],
    maxZoom: 13,
    duration: 400,
  });
}

export function resetAhvazView(map: OlMap): void {
  map.getView().animate({
    center: toOlCoord(AHVAZ_CENTER[0], AHVAZ_CENTER[1]),
    zoom: AHVAZ_DEFAULT_ZOOM,
    duration: 450,
  });
}

export function flyToLatLng(map: OlMap, lat: number, lng: number, zoom = 15): void {
  if (!isValidCoordinate(lat, lng)) return;
  map.getView().animate({
    center: toOlCoord(lat, lng),
    zoom,
    duration: 500,
  });
}

export interface GeoLocatableRecord {
  readonly latitude?: number | null | undefined;
  readonly lat?: number | null | undefined;
  readonly lastLatitude?: number | null | undefined;
  readonly longitude?: number | null | undefined;
  readonly lng?: number | null | undefined;
  readonly lastLongitude?: number | null | undefined;
  readonly x?: number | undefined;
  readonly y?: number | undefined;
  readonly neighborhoodConstantId?: string | null | undefined;
  readonly neighborhoodName?: string | null | undefined;
  readonly neighborhood?: string | null | undefined;
  readonly place?: string | null | undefined;
  readonly businessUnitAddress?: string | null | undefined;
  readonly address?: string | null | undefined;
  readonly region?: string | null | undefined;
}

export function extractRealCoords(item: GeoLocatableRecord): [number, number] | null {
  const latCandidates = [item.latitude, item.lat, item.lastLatitude];
  const lngCandidates = [item.longitude, item.lng, item.lastLongitude];

  for (let i = 0; i < latCandidates.length; i++) {
    const lat = latCandidates[i];
    const lng = lngCandidates[i];
    if (typeof lat === 'number' && typeof lng === 'number' && isValidCoordinate(lat, lng)) {
      return [lat, lng];
    }
  }

  // Transitional guard: only accept (x, y) if they represent actual geographic lat/lng inside Ahvaz
  if (typeof item.x === 'number' && typeof item.y === 'number' && isInAhvazBounds(item.x, item.y)) {
    return [item.x, item.y];
  }

  return null;
}

export function resolveItemNeighborhoodId(
  item: GeoLocatableRecord,
  neighborhoods: ReadonlyArray<AhvazNeighborhood>,
): string | undefined {
  const rawConstId = item.neighborhoodConstantId;
  if (typeof rawConstId === 'string' && rawConstId.trim()) {
    const matchedById = neighborhoods.find(
      (n) => n.constantId.toLowerCase() === rawConstId.trim().toLowerCase(),
    );
    if (matchedById) return matchedById.constantId;
  }

  const textFields = [
    item.neighborhoodName,
    item.neighborhood,
    item.place,
    item.businessUnitAddress,
    item.address,
    item.region,
  ];
  for (const field of textFields) {
    if (typeof field === 'string' && field.trim()) {
      const found = matchNeighborhoodByName(field);
      if (found) return found.constantId;
    }
  }

  return undefined;
}

export function createNeighborhoodFeature(
  neighborhood: AhvazNeighborhood,
  options: {
    fillColor: string;
    fillAlpha: number;
    strokeColor: string;
    strokeWidth?: number;
    lineDash?: number[];
    extraProps?: Record<string, unknown>;
  },
): Feature<Polygon> {
  const feature = new Feature({
    geometry: new Polygon(toOlPolygonCoords(neighborhood.polygon)),
    featureKind: 'neighborhood',
    neighborhood,
    ...(options.extraProps || {}),
  });

  feature.setStyle(
    new Style({
      fill: new Fill({
        color: hexWithAlpha(options.fillColor, options.fillAlpha),
      }),
      stroke: new Stroke({
        color: options.strokeColor,
        width: options.strokeWidth ?? 1.8,
        ...(options.lineDash ? { lineDash: options.lineDash } : {}),
      }),
    }),
  );

  return feature;
}

export function createCircleMarkerFeature(options: {
  lat: number;
  lng: number;
  fillColor: string;
  radius?: number;
  strokeColor?: string;
  strokeWidth?: number;
  zIndex?: number;
  label?: string;
  featureKind: 'unit' | 'inspector';
  payload: unknown;
}): Feature<Point> {
  const feature = new Feature({
    geometry: new Point(toOlCoord(options.lat, options.lng)),
    featureKind: options.featureKind,
    payload: options.payload,
  });

  feature.setStyle(
    new Style({
      zIndex: options.zIndex ?? 20,
      image: new CircleStyle({
        radius: options.radius ?? 7,
        fill: new Fill({ color: options.fillColor }),
        stroke: new Stroke({
          color: options.strokeColor ?? '#ffffff',
          width: options.strokeWidth ?? 2,
        }),
      }),
      ...(options.label
        ? {
            text: new Text({
              text: options.label,
              font: '700 12px Vazirmatn, sans-serif',
              offsetY: -18,
              fill: new Fill({ color: '#1e293b' }),
              stroke: new Stroke({ color: '#ffffff', width: 3 }),
            }),
          }
        : {}),
    }),
  );

  return feature;
}

export function escapeHtml(input: unknown): string {
  const str = typeof input === 'string' || typeof input === 'number' ? String(input) : '';
  return str
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}
