import { useQuery } from '@tanstack/react-query';
import { getDashboard, syncAll, runReconciliation } from '../services/api';
import MetricCard from '../components/Dashboard/MetricCard';
import StatusBadge from '../components/common/StatusBadge';
import LoadingSpinner from '../components/common/LoadingSpinner';
import ErrorState from '../components/common/ErrorState';
import { useState } from 'react';
import toast from 'react-hot-toast';
import { format } from 'date-fns';

export default function Dashboard() {
  const [syncing, setSyncing] = useState(false);
  const [reconciling, setReconciling] = useState(false);

  const { data, isLoading, error, refetch } = useQuery({
    queryKey: ['dashboard'],
    queryFn: getDashboard,
    refetchInterval: 30_000,
  });

  const handleSync = async () => {
    setSyncing(true);
    try {
      const result = await syncAll();
      toast.success(`Sync complete! ${result.totalOrdersSynced} orders synced.`);
      refetch();
    } catch (e: unknown) {
      toast.error(e instanceof Error ? e.message : 'Sync failed');
    } finally { setSyncing(false); }
  };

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

  if (isLoading) return <LoadingSpinner message="Loading dashboard..." />;
  if (error) return <ErrorState message={(error as Error).message} onRetry={() => refetch()} />;
  if (!data) return null;

  const successRate = data.reconciliationSuccessRate.toFixed(1);

  return (
    <div className="space-y-6">
      {/* Quick actions */}
      <div className="flex items-center gap-3">
        <button onClick={handleSync} disabled={syncing} className="btn-primary">
          {syncing ? 'Syncing...' : '↻ Sync All Channels'}
        </button>
        <button onClick={handleReconcile} disabled={reconciling} className="btn-secondary">
          {reconciling ? 'Running...' : '⚙ Run Reconciliation'}
        </button>
        <span className="text-xs text-gray-400 ml-auto">
          Last updated: {format(new Date(data.lastUpdated), 'HH:mm:ss')}
        </span>
      </div>

      {/* KPI metrics */}
      <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
        <MetricCard title="Total Orders"         value={data.totalOrders}              icon="◫" color="blue"   subtitle="Across all channels" />
        <MetricCard title="Reconciled Orders"    value={data.reconciledOrders}         icon="✓" color="green"  subtitle={`${successRate}% success rate`} />
        <MetricCard title="Open Issues"          value={data.openIssues}               icon="⚠" color="yellow" subtitle="Requires attention" />
        <MetricCard title="Resolved Issues"      value={data.resolvedIssues}           icon="◉" color="purple" subtitle="Closed & resolved" />
      </div>

      {/* Issue breakdown */}
      <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
        <MetricCard title="Duplicate Orders"  value={data.duplicateOrders}  icon="⧉" color="red"    subtitle="Same ID, multiple channels" />
        <MetricCard title="Missing Orders"    value={data.missingOrders}    icon="?" color="orange" subtitle="Channel coverage gaps" />
        <MetricCard title="Amount Mismatches" value={data.amountMismatches} icon="$" color="red"    subtitle="Price discrepancies" />
        <MetricCard title="Status Mismatches" value={data.statusMismatches} icon="↕" color="yellow" subtitle="Fulfillment conflicts" />
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        {/* Orders by channel */}
        <div className="card">
          <h3 className="font-semibold text-gray-900 mb-4">Orders by Channel</h3>
          <div className="space-y-3">
            {Object.entries(data.ordersByChannel).map(([channel, count]) => {
              const pct = data.totalOrders > 0 ? (count / data.totalOrders) * 100 : 0;
              return (
                <div key={channel}>
                  <div className="flex items-center justify-between text-sm mb-1">
                    <span className="font-medium text-gray-700">{channel}</span>
                    <span className="text-gray-500">{count} orders</span>
                  </div>
                  <div className="w-full bg-gray-100 rounded-full h-2">
                    <div className="bg-blue-500 h-2 rounded-full transition-all" style={{ width: `${pct}%` }} />
                  </div>
                </div>
              );
            })}
            {Object.keys(data.ordersByChannel).length === 0 && (
              <p className="text-sm text-gray-400 text-center py-4">No orders yet. Run a sync to import data.</p>
            )}
          </div>
        </div>

        {/* Recent issues */}
        <div className="card">
          <h3 className="font-semibold text-gray-900 mb-4">Recent Issues</h3>
          <div className="space-y-3">
            {data.recentIssues.length === 0 ? (
              <p className="text-sm text-gray-400 text-center py-4">No issues found. Run reconciliation to detect problems.</p>
            ) : data.recentIssues.map((issue) => (
              <div key={issue.id} className="flex items-start gap-3 p-3 bg-gray-50 rounded-lg">
                <div className="flex-1 min-w-0">
                  <div className="flex items-center gap-2 flex-wrap">
                    <StatusBadge value={issue.issueType} />
                    <span className="text-xs text-gray-500">{issue.channel}</span>
                  </div>
                  <p className="text-xs text-gray-600 mt-1 line-clamp-2">{issue.description}</p>
                </div>
                <StatusBadge value={issue.status} />
              </div>
            ))}
          </div>
        </div>
      </div>

      {/* Reconciliation rate */}
      <div className="card">
        <div className="flex items-center justify-between mb-4">
          <h3 className="font-semibold text-gray-900">Reconciliation Health Score</h3>
          <span className="text-2xl font-bold text-blue-600">{successRate}%</span>
        </div>
        <div className="w-full bg-gray-100 rounded-full h-4">
          <div
            className={`h-4 rounded-full transition-all ${
              parseFloat(successRate) >= 80 ? 'bg-green-500' :
              parseFloat(successRate) >= 50 ? 'bg-yellow-500' : 'bg-red-500'
            }`}
            style={{ width: `${successRate}%` }}
          />
        </div>
        <div className="flex justify-between text-xs text-gray-400 mt-2">
          <span>0%</span><span>Target: 95%</span><span>100%</span>
        </div>
      </div>
    </div>
  );
}
