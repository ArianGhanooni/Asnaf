import type { ShopDTO } from 'src/api/shopsApi';
import type { MissionDTO, TraceDTO, RegionalNeighborhoodAssignmentDTO } from 'src/api/missionsApi';
import type { InspectorMonitoringDTO } from 'src/api/inspectorsApi';
import type { DashboardOverviewDTO, MonthlyTrendItemDTO } from 'src/api/dashboardApi';

export type {
  ShopDTO,
  MissionDTO,
  TraceDTO,
  RegionalNeighborhoodAssignmentDTO,
  InspectorMonitoringDTO,
  DashboardOverviewDTO,
  MonthlyTrendItemDTO,
};

export type CaseStatus =
  | 'new_inspection'
  | 'field_inspection'
  | 'regional_assigned'
  | 'assigned'
  | 'pending_approval'
  | 'warning_72h'
  | 'warning_1'
  | 'amaken_secondary'
  | 'warning_2'
  | 'seal_requested'
  | 'seal_ordered'
  | 'sealed'
  | 'dismissed'
  | 'unsealed'
  | 'completed'
  | 'done'
  | 'cancelled'
  | 'voided'
  | 'vacated'
  | 'licensed'
  | 'warning'
  | 'readySeal'
  | 'collect';

export const statusLabels: Record<CaseStatus, string> = {
  new_inspection: 'سرکشی ثبت‌شده',
  field_inspection: 'ثبت سرکشی میدانی',
  regional_assigned: 'تخصیص سرکشی منطقه‌ای',
  assigned: 'تخصیص‌یافته',
  pending_approval: 'در انتظار تایید',
  warning_72h: 'اخطار بدوی (۷۲ ساعته)',
  warning_1: 'اخطار بدوی (۷۲ ساعته)',
  amaken_secondary: 'اخطار ثانویه اماکن (۱۰ روزه)',
  warning_2: 'اخطار ثانویه اماکن (۱۰ روزه)',
  seal_requested: 'درخواست پلمپ اتحادیه',
  seal_ordered: 'اقدام به پلمپ (دستور اتاق)',
  sealed: 'پلمپ شده',
  dismissed: 'منع پیگیری (رفع تخلف)',
  unsealed: 'فک پلمپ اداری',
  completed: 'تکمیل‌شده',
  done: 'انجام‌شده',
  cancelled: 'لغوشده',
  voided: 'ابطال‌شده',
  vacated: 'تخلیه واحد صنفی',
  licensed: 'دارای پروانه کسب (ماده ۲۷)',
  warning: 'اخطار اولیه',
  readySeal: 'آماده پلمپ',
  collect: 'بررسی جمع‌آوری',
};

export type RiskLevel = 'low' | 'medium' | 'high' | 'critical';

export const riskLabels: Record<RiskLevel, string> = {
  low: 'کم',
  medium: 'متوسط',
  high: 'بالا',
  critical: 'بحرانی',
};

export interface RiskInput {
  noLicense: boolean;
  nonCooperation: boolean;
  noSign: boolean;
  warningExpired: boolean;
}

export interface FuzzyRiskSettings {
  slaWarning72hHours: number;
  slaAmaken240hHours: number;
  slaRampStartRatio: number;
  maxSimbaComplaints: number;
  thresholdLowMax: number;
  thresholdMediumMax: number;
  thresholdHighMax: number;
  synergyBonusPerRule: number;
  synergyMinWeight: number;
  rule2ImmediateThreshold: number;
  rule5MaxSimbaBonus: number;
  rule1CenterNonCoop: number;
  rule2CenterExpired: number;
  rule3CenterCompound: number;
  rule4CenterUnlicensedSimba: number;
  rule5BaseMultiSimba: number;
  rule6CenterUnlicensedNoSign: number;
  rule7CenterMedium: number;
  rule8CenterLow: number;
  rule1Title: string;
  rule2Title: string;
  rule3Title: string;
  rule4Title: string;
  rule5Title: string;
  rule6Title: string;
  rule7Title: string;
  rule8Title: string;
  actionRule1: string;
  actionRule2: string;
  actionRule2Near: string;
  actionRule3: string;
  actionRule4: string;
  actionRule5: string;
  actionRule6: string;
  actionRule7: string;
  actionRule8: string;
  noSignKeywords: string[];
  levelLabelLow: string;
  levelLabelMedium: string;
  levelLabelHigh: string;
  levelLabelCritical: string;
  closedStatuses: string[];
  immediateCriticalStatuses: string[];
  warning72hStatuses: string[];
  amaken240hStatuses: string[];
}

export interface FuzzyRiskInput {
  noLicense: boolean;
  hasNonCooperation: boolean;
  hasNoSignboard: boolean;
  isWarningExpired: boolean;
  warningExpiryDegree?: number | undefined;
}

export interface FuzzyRiskEvaluation {
  score: number;
  level: RiskLevel;
  levelTitlePersian: string;
  triggeredRules: string[];
  recommendedAction: string;
  effectiveWarningExpiryDegree: number;
}

export interface InspectionReasonMetadata {
  id: string;
  title: string;
  shortTitle: string;
  constantValue: string;
  defaultNoLicense: boolean;
  defaultNonCooperation: boolean;
  defaultNoSign: boolean;
}

export interface RiskDistributionItem {
  groupName: string;
  totalCount: number;
  criticalCount: number;
  highCount: number;
  mediumCount: number;
  lowCount: number;
  averageRiskScore: number;
}

export interface RiskDistributionSummary {
  totalEvaluatedShops: number;
  criticalCount: number;
  highCount: number;
  mediumCount: number;
  lowCount: number;
  averageRiskScore: number;
  byUnion: RiskDistributionItem[];
  byNeighborhood: RiskDistributionItem[];
}

export interface Unit {
  id: number;
  backendId?: string | undefined;
  missionId?: string | undefined;
  inspector?: string | undefined;
  inspectorBaseProfileId?: string | undefined;
  unionId?: string | undefined;
  name: string;
  operator: string;
  operatorFirstName?: string | undefined;
  operatorLastName?: string | undefined;
  nationalId: string;
  mobile: string;
  birthDate?: string | undefined;
  union: string;
  region: string;
  address: string;
  violation: string;
  status: CaseStatus;
  warningNo?: string | undefined;
  date: string;
  createAt?: string | undefined;
  distance: number;
  x: number;
  y: number;
  latitude?: number | undefined;
  longitude?: number | undefined;
  neighborhoodConstantId?: string | undefined;
  neighborhoodName?: string | undefined;
  municipalDistrictConstantId?: string | undefined;
  inspectionReasonConstantId?: string | undefined;
  inspectionReasonTitle?: string | undefined;
  risk: RiskInput;
  simbaTrackingCode?: string | undefined;
  hasLicense?: boolean | undefined;
  licenseNumber?: string | undefined;
  licenseFileUrl?: string | undefined;
  riskScore?: number | undefined;
  riskLevel?: RiskLevel | undefined;
  riskLevelTitlePersian?: string | undefined;
  riskTriggeredRules?: string[] | undefined;
  riskActionRecommendation?: string | undefined;
  notes?: string | undefined;
  auditTrail?: OperatorAuditLog[] | undefined;
  warning1Date?: string | undefined;
  warning2Date?: string | undefined;
  sealRequestedDate?: string | undefined;
  sealOrderNo?: string | undefined;
  sealOrderDate?: string | undefined;
  amakenReportNo?: string | undefined;
  sealExecutionDate?: string | undefined;
  resolutionType?: 'dismissal' | 'unseal' | undefined;
  resolutionDate?: string | undefined;
  resolutionLetterNo?: string | undefined;
  fineTrackingCode?: string | undefined;
  graceEndDate?: string | undefined;
  dismissalDuration?: '1m' | '2m' | '3m' | undefined;
}

export type MissionStatus = 'active' | 'pending_approval' | 'done';

export interface MissionCompletionReport {
  readonly letterNumber: string;
  readonly letterDate: string;
  recipient: string;
  subject: string;
  findings: string;
  actionTaken: string;
  notes: string;
  submittedBy: string;
  submittedAt: string;
  approvedBy?: string | undefined;
  approvedAt?: string | undefined;
}

export interface InspectorInfo {
  readonly id: string | number;
  readonly baseProfileId?: string | undefined;
  readonly fusionUserId?: string | undefined;
  readonly name: string;
  readonly union: string;
  readonly unionId?: string | null | undefined;
  readonly mobile: string;
  readonly nationalCode?: string | undefined;
  readonly region: string;
  readonly score?: number | undefined;
  readonly isActive?: boolean | undefined;
  readonly activeMissionsCount?: number | undefined;
  readonly assignedNeighborhoodIds?: string[] | undefined;
  readonly lastLatitude?: number | null | undefined;
  readonly lastLongitude?: number | null | undefined;
  readonly lastLocationAt?: string | null | undefined;
}

export interface Mission {
  id: number;
  backendId?: string | undefined;
  missionId?: string | undefined;
  allowedNeighborhoodIds?: string[] | undefined;
  allowedNeighborhoodNames?: string[] | undefined;
  inspectorBaseProfileId?: string | undefined;
  inspector: string;
  inspectorPhoneNumber?: string | undefined;
  region: string;
  place: string;
  status: MissionStatus;
  latestStatus?: string | undefined;
  x: number;
  y: number;
  latitude?: number | null | undefined;
  longitude?: number | null | undefined;
  time: string;
  date?: string | undefined;
  startDate?: string | undefined;
  endDate?: string | undefined;
  createAt?: string | undefined;
  lastModifiedAt?: string | undefined;
  type?: string | undefined;
  title?: string | undefined;
  priority?: 'normal' | 'high' | 'urgent' | undefined;
  priorityConstantId?: string | undefined;
  shopId?: string | undefined;
  targetUnit?: string | undefined;
  operatorName?: string | undefined;
  operatorNationalCode?: string | undefined;
  operatorPhoneNumber?: string | undefined;
  operatorPhone?: string | undefined;
  operatorBirthDate?: string | undefined;
  stage?: string | undefined;
  businessUnitAddress?: string | undefined;
  union: string;
  unionId?: string | undefined;
  neighborhoodConstantId?: string | undefined;
  neighborhoodName?: string | undefined;
  municipalDistrictConstantId?: string | undefined;
  traceCount?: number | undefined;
  traces?: TraceDTO[] | undefined;
  notes?: string | undefined;
  completionReport?: MissionCompletionReport | undefined;
  riskScore?: number | undefined;
  riskLevel?: RiskLevel | undefined;
  riskActionRecommendation?: string | undefined;
  hasNonCooperation?: boolean | undefined;
  simbaTrackingCode?: string | undefined;
  smsSent?: boolean | undefined;
  smsStatusMessage?: string | undefined;
}

export interface Bakery {
  name: string;
  type: string;
  quota: number;
  received: number;
  used: number;
  status: string;
  x: number;
  y: number;
  neighborhood?: string | undefined;
  address?: string | undefined;
  operator?: string | undefined;
  lastInspectionDate?: string | undefined;
}

export interface AuditEntry {
  t: string;
  user: string;
  action: string;
  target: string;
  ip: string;
}

export interface LicenseInfo {
  readonly unitName: string;
  readonly holderName: string;
  readonly licenseNumber: string;
  readonly nationalId: string;
  readonly unionName: string;
  readonly issueDate: string;
  readonly address: string;
  readonly isValid: boolean;
}

export type Article27Status = 'pending' | 'verified' | 'investigate' | 'rejected';

export interface Article27Match {
  readonly id: number;
  readonly warningId: number;
  readonly unitName: string;
  readonly operatorName: string;
  readonly nationalId: string;
  readonly violationType: string;
  readonly address: string;
  readonly unionName: string;
  readonly guildCategory: string;
  readonly warningDate: string;
  readonly licenseInfo: LicenseInfo;
  status: Article27Status;
}

export type GraceStatus = 'in_grace' | 'near_expiry' | 'expired' | 'extended';

export interface GracePeriodUnit {
  readonly id: number;
  readonly unitId: number;
  readonly unitName: string;
  readonly operator: string;
  readonly mobile: string;
  readonly union: string;
  readonly warningDate: string;
  readonly graceStartDate: string;
  graceDays: number;
  daysRemaining: number;
  status: GraceStatus;
  smsNotified: boolean;
}

export interface UnsealLetter {
  readonly id: string;
  readonly unitId: number;
  readonly unitName: string;
  readonly operator: string;
  readonly letterNumber: string;
  readonly letterDate: string;
  readonly destination: string;
  readonly reason: string;
  readonly qrCode: string;
  readonly issuedBy: string;
}

export interface SmsLogEntry {
  readonly id: string;
  readonly recipientMobile: string;
  readonly recipientName: string;
  readonly unitName: string;
  readonly templateType: 'warning' | 'grace_notice' | 'summons' | 'unseal';
  readonly messageSnippet: string;
  readonly sendTime: string;
  readonly gateway: 'Magfa' | 'Kavenegar';
  readonly deliveryStatus: 'delivered' | 'sent' | 'failed' | 'blacklisted';
}

export interface InspectorWarningReportItem {
  readonly id: number;
  readonly inspectorName: string;
  readonly unitName: string;
  readonly operatorName: string;
  readonly nationalId: string;
  readonly violationType: string;
  readonly address: string;
  readonly region: string;
  readonly registeredDate: string;
  readonly status: CaseStatus;
}

export interface OperatorFiveFields {
  firstName: string;
  lastName: string;
  nationalId: string;
  birthDate: string;
  mobile: string;
}

export interface OperatorAuditLog {
  timestamp: string;
  operatorName: string;
  diffText: string;
  modifiedBy: string;
}

export interface UnionDTO {
  readonly id: string;
  readonly officialName: string;
  readonly unionCategoryConstantId: string | null;
  readonly categoryTitle: string;
  readonly categoryCode: string;
  readonly presidentName: string | null;
  readonly phoneNumber: string | null;
  readonly address: string | null;
  readonly activeMembersCount: number;
  readonly activeWarningsCount: number;
  readonly sealedCount: number;
  readonly usersCount: number;
  readonly disabled: boolean;
  readonly createAt: string;
  readonly lastModifiedAt: string;
}

export interface UnionLookupItemDTO {
  readonly id: string;
  readonly title: string;
  readonly constantValue: string;
  readonly priority: number;
  readonly color?: string | null;
  readonly icon?: string | null;
}

export interface CreateUnionPayload {
  officialName: string;
  unionCategoryConstantId: string;
  presidentName: string;
  phoneNumber: string;
  address?: string | undefined;
  desc?: string | undefined;
}

export interface UpdateUnionPayload {
  id: string;
  officialName: string;
  unionCategoryConstantId: string;
  presidentName: string;
  phoneNumber: string;
  address?: string | undefined;
  disabled?: boolean | undefined;
  desc?: string | undefined;
}

export interface UnionRegistryItem {
  readonly id: string;
  readonly name: string;
  readonly officialName: string;
  readonly unionCategoryConstantId: string | null;
  readonly categoryTitle: string;
  readonly categoryCode: string;
  readonly presidentName: string;
  readonly phone: string;
  readonly address: string;
  readonly activeMembersCount: number;
  readonly activeWarningsCount: number;
  readonly sealedCount: number;
  readonly usersCount: number;
  readonly disabled: boolean;
}

export interface UserUnionDTO {
  readonly id: string;
  readonly unionId: string;
  readonly unionName: string;
  readonly unionCategoryTitle: string;
  readonly baseProfileId: string;
  readonly fusionUserId: string;
  readonly firstName: string;
  readonly lastName: string;
  readonly fullName: string;
  readonly username: string;
  readonly nationalCode: string;
  readonly phoneNumber: string;
  readonly roleKey: string;
  readonly roleTitle: string;
  readonly isActive: boolean;
  readonly createdAt: string;
  readonly isAllUnions?: boolean;
}

export interface CreateUserUnionPayload {
  unionId: string;
  firstName: string;
  lastName: string;
  username: string;
  nationalCode: string;
  phoneNumber: string;
  password: string;
  roleKey: string;
  roleTitle: string;
  isActive: boolean;
}

export interface UpdateUserUnionPayload {
  id: string;
  unionId: string;
  firstName: string;
  lastName: string;
  username: string;
  nationalCode: string;
  phoneNumber: string;
  password?: string | undefined;
  roleKey: string;
  roleTitle: string;
  isActive: boolean;
}

export interface UserUnionStatusResult {
  readonly id: string;
  readonly isActive: boolean;
}

export interface UnionUserAccount {
  readonly id: string;
  readonly unionId: string;
  readonly unionName: string;
  readonly unionCategoryTitle: string;
  readonly baseProfileId: string;
  readonly fusionUserId: string;
  readonly firstName: string;
  readonly lastName: string;
  readonly fullName: string;
  readonly username: string;
  readonly nationalCode: string;
  readonly phoneNumber: string;
  readonly roleKey: string;
  readonly roleTitle: string;
  readonly isAllUnions?: boolean;
  isActive: boolean;
}

export interface InspectorAssignmentItem {
  readonly id: number | string;
  readonly baseProfileId?: string | undefined;
  readonly name: string;
  readonly orgType: 'room' | 'union';
  readonly orgLabel: string;
  readonly mobile: string;
  readonly defaultRegion?: string | undefined;
  readonly rank?: string | undefined;
}

export interface RegionalAssignmentInput {
  inspectorId?: number | string | undefined;
  inspectorName?: string | undefined;
  inspectorRole?: 'room' | 'union' | undefined;
  inspectorBaseProfileId?: string | undefined;
  inspectorBaseProfileIds?: string[] | undefined;
  inspectorNames?: string[] | undefined;
  unionId?: string | undefined;
  unionName?: string | undefined;
  regions: string[];
  neighborhoods: string[];
  neighborhoodConstantId?: string | undefined;
  neighborhoodConstantIds?: string[] | undefined;
  inspectionScope?: string | undefined;
  priority?: 'normal' | 'high' | 'urgent' | undefined;
  date: string;
  startDate?: string | undefined;
  endDate?: string | undefined;
  time?: string | undefined;
  notes: string;
}

export interface FollowupBatchAssignmentInput {
  inspectorId: number | string;
  inspectorName: string;
  inspectorBaseProfileId?: string | undefined;
  actionType: 'warning_72h' | 'seal_execution';
  targetUnitIds: number[];
  date?: string | undefined;
  endDate?: string | undefined;
  time?: string | undefined;
  priority: 'normal' | 'high' | 'urgent';
  orderNo?: string | undefined;
  notes: string;
}
