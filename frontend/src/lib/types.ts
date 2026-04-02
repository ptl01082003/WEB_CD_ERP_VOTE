export type VoteType = "single" | "multiple" | "weighted";

export interface MetricDto {
  label: string;
  value: string;
  note: string;
}

export interface ShareholderDto {
  id: string;
  code: string;
  fullName: string;
  taxCode: string;
  shares: number;
  votingPercent: number;
  proxyStatus: string;
  status: string;
  accessTicket: string;
  accessLink: string;
}

export interface ResolutionDto {
  id: string;
  code: string;
  title: string;
  category: string;
  description: string;
  approvalThreshold: number;
  voteType: VoteType;
  options: string[];
}

export interface ShareholderQrDto {
  shareholderCode: string;
  meetingCode: string;
  taxCode: string;
  qrPayload: string;
  accessToken: string;
  expiresAt: string;
}

export interface AuditLogDto {
  at: string;
  action: string;
  actor: string;
  note: string;
  traceId: string;
}

export interface TimelineDto {
  at: string;
  title: string;
  description: string;
}

export interface MeetingOverviewDto {
  meetingCode: string;
  title: string;
  meetingDate: string;
  location: string;
  status: string;
}

export interface ImportStatusDto {
  source: string;
  snapshotFile: string;
  importedAt: string;
  importedRows: number;
  invalidRows: number;
  note: string;
}

export interface NotificationStatusDto {
  channel: string;
  sentCount: number;
  pendingCount: number;
  lastSentAt: string;
  note: string;
}

export interface ReportExportDto {
  name: string;
  format: string;
  status: string;
  note: string;
}

export interface DashboardDto {
  meeting: MeetingOverviewDto;
  metrics: MetricDto[];
  importStatus: ImportStatusDto;
  notifications: NotificationStatusDto[];
  reports: ReportExportDto[];
  shareholders: ShareholderDto[];
  resolutions: ResolutionDto[];
  shareholderQr: ShareholderQrDto;
  auditLogs: AuditLogDto[];
  timeline: TimelineDto[];
}

export interface ShareholderAccessDto {
  meetingCode: string;
  meetingTitle: string;
  ticket: string;
  meetingToken: string;
  shareholderCode: string;
  shareholderName: string;
  taxCode: string;
  shares: number;
  votingPercent: number;
  isCheckedIn: boolean;
  isApproved: boolean;
  canVote: boolean;
  accessState: string;
  note: string;
  resolutions: ResolutionDto[];
}

export interface AdminLoginCommand {
  username: string;
  password: string;
}

export interface AdminLoginResponse {
  adminToken: string;
  displayName: string;
  roleCode: string;
}

export interface AdminSession {
  adminToken: string;
  displayName: string;
  roleCode: string;
}

export interface AdminUserDto {
  adminUserId: string;
  username: string;
  displayName: string;
  roleCode: string;
  isActive: boolean;
}

export interface UpsertAdminUserCommand {
  username: string;
  displayName: string;
  password: string;
  roleCode: string;
  isActive: boolean;
}

export interface VoteCommand {
  shareholderCode: string;
  resolutionId: string;
  selectedOptions: string[];
}

export interface ApproveShareholderAccessCommand {
  meetingCode: string;
  ticket: string;
  meetingToken: string;
}

export interface ShareholderVoteCommand {
  ticket: string;
  meetingCode: string;
  meetingToken: string;
  resolutionId: string;
  selectedOptions: string[];
}
