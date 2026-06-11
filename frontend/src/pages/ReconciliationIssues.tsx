import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { getIssues, runReconciliation, updateIssueStatus } from '../services/api';
import StatusBadge from '../components/common/StatusBadge';
import LoadingSpinner from '../components/common/LoadingSpinner';
import ErrorState from '../components/common/ErrorState';
import EmptyState from '../components/common/EmptyState';
import { format } from 'date-fns';
import toast from 'react-hot-toast';
import type { IssueStatus } from '../types';

const ISSUE_TYPES = ['', 'Duplicate', 'Missing', 'AmountMismatch', 'StatusMismatch'];
const STATUSES: IssueStatus[] = ['Open', 'Investigating', 'Resolved', 'Ignored'];

export default function ReconciliationIssues() {
  const [page, setPage] = useState(1);
  const [issueType, setIssueType] = useState('');
  const [status, setStatus] = useState('');
  const [reconciling, setReconciling] = useState(false);
  const queryClient = useQueryClient();

  const { data, isLoading, error, refetch } = useQuery({
    queryKey: ['issues', page, issueType, status],
    queryFn: () => getIssues(page, 20, issueType || undefined, status || undefined),
  });

  const updateMutation = useMutation({
    mutationFn: ({ id, newStatus }: { id: string; newStatus: string }) =>
      updateIssueStatus(id, newStatus),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['issues'] });
      toast.success('Issue status updated');
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const handleReconcile = async () => {
    setReconciling(true);
    try {
      const result = await runReconciliation();
      toast.success(result.message);
      refetch();
    } catch (e: unknown) {
      toast.error(e instanceof Error ? e.message : 'Reconciliation failed');
    } finally { setReconciling(false); }
  };

  if (isLoading) return <LoadingSpinner message="Loading issues..." />;
  if (error) return <ErrorState message={(error as Error).message} onRetry={() => refetch()} />;

  return (
    <div className="space-y-4">
      {/* Actions & filters */}
      <div className="flex items-center gap-3 flex-wrap">
        <button onClick={handleReconcile} disabled={reconciling} className="btn-primary">
          {reconciling ? 'Running...' : '⚙ Run Reconciliation'}
        </button>
        <select value={issueType} onChange={(e) => { setIssueType(e.target.value); setPage(1); }}
          className="px-3 py-2 text-sm border border-gray-200 rounded-lg focus:outline-none focus:ring-2 focus:ring-blue-500">
          {ISSUE_TYPES.map((t) => <option key={t} value={t}>{t || 'All Types'}</option>)}
        </select>
        <select value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}
          className="px-3 py-2 text-sm border border-gray-200 rounded-lg focus:outline-none focus:ring-2 focus:ring-blue-500">
          <option value="">All Statuses</option>
          {STATUSES.map((s) => <option key={s} value={s}>{s}</option>)}
        </select>
        <span className="ml-auto text-sm text-gray-500">{data?.totalCount ?? 0} total issues</span>
      </div>

      {data?.issues.length === 0 ? (
        <EmptyState
          title="No issues found"
          message="Your filters returned no results, or no reconciliation has been run yet."
          action={{ label: 'Run Reconciliation', onClick: handleReconcile }}
        />
      ) : (
        <div className="card p-0 overflow-hidden">
          <div className="overflow-x-auto">
            <table className="w-full text-sm">
              <thead className="bg-gray-50 border-b border-gray-100">
                <tr>
                  {['Type', 'Order ID', 'Channel', 'Description', 'Created', 'Status', 'Actions'].map((h) => (
                    <th key={h} className="px-4 py-3 text-left text-xs font-semibold text-gray-500 uppercase tracking-wide">{h}</th>
                  ))}
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-50">
                {data?.issues.map((issue) => (
                  <tr key={issue.id} className="hover:bg-gray-50">
                    <td className="px-4 py-3"><StatusBadge value={issue.issueType} /></td>
                    <td className="px-4 py-3 font-mono text-xs text-blue-600">
                      {issue.externalOrderId ? `#${issue.externalOrderId}` : '—'}
                    </td>
                    <td className="px-4 py-3 text-gray-600 text-xs max-w-[120px] truncate">{issue.channel}</td>
                    <td className="px-4 py-3 text-gray-700 max-w-xs">
                      <span className="line-clamp-2 text-xs">{issue.description}</span>
                    </td>
                    <td className="px-4 py-3 text-gray-400 text-xs whitespace-nowrap">
                      {format(new Date(issue.createdAt), 'MMM d, HH:mm')}
                    </td>
                    <td className="px-4 py-3"><StatusBadge value={issue.status} /></td>
                    <td className="px-4 py-3">
                      <select
                        value={issue.status}
                        onChange={(e) => updateMutation.mutate({ id: issue.id, newStatus: e.target.value })}
                        disabled={updateMutation.isPending}
                        className="text-xs border border-gray-200 rounded px-2 py-1 focus:outline-none focus:ring-1 focus:ring-blue-500"
                      >
                        {STATUSES.map((s) => <option key={s} value={s}>{s}</option>)}
                      </select>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          {/* Pagination */}
          {data && data.totalPages > 1 && (
            <div className="px-4 py-3 bg-gray-50 border-t border-gray-100 flex items-center justify-between">
              <span className="text-xs text-gray-500">
                Page {data.page} of {data.totalPages} ({data.totalCount} issues)
              </span>
              <div className="flex gap-2">
                <button onClick={() => setPage((p) => Math.max(1, p - 1))} disabled={page === 1} className="btn-secondary py-1 px-3 text-xs">
                  Previous
                </button>
                <button onClick={() => setPage((p) => Math.min(data.totalPages, p + 1))} disabled={page === data.totalPages} className="btn-secondary py-1 px-3 text-xs">
                  Next
                </button>
              </div>
            </div>
          )}
        </div>
      )}
    </div>
  );
}
