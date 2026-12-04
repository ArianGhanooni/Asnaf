import type { Component } from 'vue';
import type { CaseStatus } from 'src/types/asnaf';

export type ReportCategoryKey = 'operations' | 'performance' | 'geotemporal' | 'audit' | 'live_inspectors';

export type ReportTabKey =
  | 'violations'
  | 'registered_missions'
  | 'completed_inspections'
  | 'warnings'
  | 'enforcement'
  | 'repeat_offenders'
  | 'inspectors'
  | 'inspector_gps'
  | 'unions_performance'
  | 'regional_coverage'
  | 'sla_funnel'
  | 'monthly_trends'
  | 'financial_resolutions'
  | 'system_audit_errors'
  | 'live_inspectors_map';

export interface ReportCategoryMeta {
  readonly key: ReportCategoryKey;
  readonly title: string;
  readonly subtitle: string;
  readonly icon: Component;
  readonly colorClass: string;
  readonly defaultTab: ReportTabKey;
}

export interface ReportTabMeta {
  readonly key: ReportTabKey;
  readonly category: ReportCategoryKey;
  readonly title: string;
  readonly shortTitle: string;
  readonly subtitle: string;
  readonly icon: Component;
}

export interface ReportKpiItem {
  readonly key: string;
  readonly label: string;
  readonly value: string;
  readonly tone: 'blue' | 'amber' | 'orange' | 'purple' | 'emerald' | 'red' | 'teal';
}

export interface ViolationGroupSummary {
  readonly label: string;
  readonly count: number;
  readonly percent: number;
}

export interface InspectorPerformanceRow {
  readonly inspector: string;
  readonly totalUnits: number;
  readonly totalMissions: number;
  readonly warningsCount: number;
  readonly sealedCount: number;
  readonly dismissedCount: number;
  readonly regions: string;
}

export interface InspectorGpsPresenceRow {
  readonly inspectorId: string;
  readonly fullName: string;
  readonly unionName: string;
  readonly phoneNumber: string;
  readonly isActive: boolean;
  readonly isOnline: boolean;
  readonly hasActiveLocation: boolean;
  readonly lastLatitude: number | null;
  readonly lastLongitude: number | null;
  readonly lastLocationAtPersian: string;
  readonly activeMissionsCount: number;
  readonly score: number;
}

export interface MonthlyTrendDisplayRow {
  readonly month: string;
  readonly missionCount: number;
  readonly sealCount: number;
  readonly sealRatePercent: number;
  readonly deltaFromPrev: number | null;
}

export interface ReportFilterState {
  fromDate: string;
  toDate: string;
  selectedUnion: string;
  selectedInspector: string;
  selectedRegion: string;
  searchQuery: string;
  onlyUncoveredNeighborhoods: boolean;
  onlySlaBreached: boolean;
}

export type StageLabelResolver = (status: CaseStatus | string) => string;
