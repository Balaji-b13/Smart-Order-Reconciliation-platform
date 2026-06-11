export interface Order {
  id: string;
  externalOrderId: string;
  channel: string;
  customerName: string;
  amount: number;
  status: string;
  createdAt: string;
  syncedAt: string;
  issueCount: number;
}

export interface OrderListDto {
  orders: Order[];
  totalCount: number;
  countByChannel: Record<string, number>;
}

export interface ReconciliationIssue {
  id: string;
  issueType: string;
  orderId: string | null;
  externalOrderId: string | null;
  channel: string;
  description: string;
  status: string;
  createdAt: string;
  updatedAt: string;
}

export interface ReconciliationIssueList {
  issues: ReconciliationIssue[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface ReconciliationResult {
  totalIssuesFound: number;
  duplicateCount: number;
  missingCount: number;
  amountMismatchCount: number;
  statusMismatchCount: number;
  durationMs: number;
  runAt: string;
  message: string;
}

export interface SyncLog {
  id: string;
  channel: string;
  status: string;
  message: string;
  ordersSynced: number;
  durationMs: number;
  createdAt: string;
}

export interface SyncResult {
  syncLogs: SyncLog[];
  totalOrdersSynced: number;
  overallStatus: string;
  totalDurationMs: number;
}

export interface IntegrationHealth {
  id: string;
  channel: string;
  status: string;
  responseTime: number;
  failureCount: number;
  lastChecked: string;
  updatedAt: string;
  lastSyncStatus: string | null;
  lastSyncAt: string | null;
}

export interface DashboardData {
  totalOrders: number;
  reconciledOrders: number;
  duplicateOrders: number;
  missingOrders: number;
  amountMismatches: number;
  statusMismatches: number;
  openIssues: number;
  resolvedIssues: number;
  reconciliationSuccessRate: number;
  ordersByChannel: Record<string, number>;
  recentIssues: RecentIssue[];
  lastUpdated: string;
}

export interface RecentIssue {
  id: string;
  issueType: string;
  channel: string;
  description: string;
  status: string;
  createdAt: string;
}

export interface IssueAnalytics {
  issuesByType: Record<string, number>;
  issuesByStatus: Record<string, number>;
  issuesByChannel: Record<string, number>;
  dailyTrend: { date: string; count: number }[];
}

export interface ChannelAnalytics {
  ordersByChannel: Record<string, number>;
  successRateByChannel: Record<string, number>;
  issuesByChannel: Record<string, number>;
  channelSummaries: ChannelHealthSummary[];
}

export interface ChannelHealthSummary {
  channel: string;
  totalOrders: number;
  totalIssues: number;
  healthScore: number;
  status: string;
}

export type IssueStatus = 'Open' | 'Investigating' | 'Resolved' | 'Ignored';
export type IssueType = 'Duplicate' | 'Missing' | 'AmountMismatch' | 'StatusMismatch';
