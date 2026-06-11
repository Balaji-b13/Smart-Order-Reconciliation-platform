import axios from 'axios';
import type {
  OrderListDto, ReconciliationIssueList, ReconciliationResult,
  SyncLog, SyncResult, IntegrationHealth, DashboardData,
  IssueAnalytics, ChannelAnalytics, Order,
} from '../types';

const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL || '/api',
  timeout: 30000,
});

api.interceptors.response.use(
  (r) => r,
  (err) => {
    const message = err.response?.data?.error ?? err.message ?? 'Request failed';
    return Promise.reject(new Error(message));
  }
);

// Orders
export const getOrders = (channel?: string) =>
  api.get<OrderListDto>('/orders', { params: channel ? { channel } : {} }).then((r) => r.data);

export const getOrder = (id: string) =>
  api.get<Order>(`/orders/${id}`).then((r) => r.data);

// Sync
export const syncAll = () =>
  api.post<SyncResult>('/sync').then((r) => r.data);

export const syncChannel = (channel: string) =>
  api.post<SyncLog>('/sync', { channel }).then((r) => r.data);

export const getSyncLogs = (count = 50) =>
  api.get<SyncLog[]>('/sync/logs', { params: { count } }).then((r) => r.data);

export const retrySync = (id: string) =>
  api.post<SyncLog>(`/sync/retry/${id}`).then((r) => r.data);

// Reconciliation
export const runReconciliation = () =>
  api.post<ReconciliationResult>('/reconciliation/run').then((r) => r.data);

export const getIssues = (page = 1, pageSize = 20, issueType?: string, status?: string) =>
  api.get<ReconciliationIssueList>('/reconciliation/issues', {
    params: { page, pageSize, ...(issueType && { issueType }), ...(status && { status }) },
  }).then((r) => r.data);

export const updateIssueStatus = (id: string, status: string) =>
  api.put(`/reconciliation/issues/${id}/status`, { status }).then((r) => r.data);

// Dashboard
export const getDashboard = () =>
  api.get<DashboardData>('/dashboard').then((r) => r.data);

// Analytics
export const getIssueAnalytics = () =>
  api.get<IssueAnalytics>('/analytics/issues').then((r) => r.data);

export const getChannelAnalytics = () =>
  api.get<ChannelAnalytics>('/analytics/channels').then((r) => r.data);

// Health
export const getIntegrationHealth = () =>
  api.get<IntegrationHealth[]>('/integrations/health').then((r) => r.data);

export const refreshHealth = () =>
  api.post('/integrations/health/refresh').then((r) => r.data);
