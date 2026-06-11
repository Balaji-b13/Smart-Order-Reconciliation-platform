import { useState } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { getSyncLogs, syncAll, syncChannel, retrySync } from '../services/api';
import StatusBadge from '../components/common/StatusBadge';
import LoadingSpinner from '../components/common/LoadingSpinner';
import ErrorState from '../components/common/ErrorState';
import EmptyState from '../components/common/EmptyState';
import { format, formatDistanceToNow } from 'date-fns';
import toast from 'react-hot-toast';

const CHANNELS = ['Amazon', 'Noon', 'MerchantWebsite'];

export default function SyncCenter() {
  const [syncing, setSyncing] = useState<string | null>(null);
  const queryClient = useQueryClient();

  const { data: logs, isLoading, error, refetch } = useQuery({
    queryKey: ['sync-logs'],
    queryFn: () => getSyncLogs(50),
    refetchInterval: 15_000,
  });

  const handleSyncAll = async () => {
    setSyncing('all');
    try {
      const result = await syncAll();
      toast.success(`All channels synced! ${result.totalOrdersSynced} orders imported.`);
      refetch();
      queryClient.invalidateQueries({ queryKey: ['dashboard'] });
    } catch (e: unknown) {
      toast.error(e instanceof Error ? e.message : 'Sync failed');
    } finally { setSyncing(null); }
  };

  const handleSyncChannel = async (channel: string) => {
    setSyncing(channel);
    try {
      const log = await syncChannel(channel);
      toast.success(`${channel} synced: ${log.ordersSynced} orders.`);
      refetch();
    } catch (e: unknown) {
      toast.error(e instanceof Error ? e.message : `${channel} sync failed`);
    } finally { setSyncing(null); }
  };

  const handleRetry = async (id: string, channel: string) => {
    setSyncing(`retry-${id}`);
    try {
      await retrySync(id);
      toast.success(`Retry for ${channel} completed`);
      refetch();
    } catch (e: unknown) {
      toast.error(e instanceof Error ? e.message : 'Retry failed');
    } finally { setSyncing(null); }
  };

  if (isLoading) return <LoadingSpinner message="Loading sync logs..." />;
  if (error) return <ErrorState message={(error as Error).message} onRetry={() => refetch()} />;

  return (
    <div className="space-y-6">
      {/* Channel sync cards */}
      <div className="grid grid-cols-1 lg:grid-cols-4 gap-4">
        <div className="card flex flex-col items-center gap-3 text-center">
          <div className="text-3xl">↻</div>
          <div>
            <p className="font-semibold text-sm">Sync All Channels</p>
            <p className="text-xs text-gray-500 mt-1">Import from Amazon, Noon & Merchant Web</p>
          </div>
          <button onClick={handleSyncAll} disabled={syncing !== null} className="btn-primary w-full">
            {syncing === 'all' ? 'Syncing...' : 'Sync All'}
          </button>
        </div>
        {CHANNELS.map((ch) => (
          <div key={ch} className="card flex flex-col items-center gap-3 text-center">
            <div className="w-10 h-10 bg-blue-50 rounded-full flex items-center justify-center font-bold text-blue-600 text-sm">
              {ch[0]}
            </div>
            <div>
              <p className="font-semibold text-sm">{ch === 'MerchantWebsite' ? 'Merchant Web' : ch}</p>
              <p className="text-xs text-gray-500 mt-1">
                {ch === 'Amazon' ? 'DummyJSON Carts API' : ch === 'Noon' ? 'FakeStore API' : 'Local PostgreSQL'}
              </p>
            </div>
            <button onClick={() => handleSyncChannel(ch)} disabled={syncing !== null} className="btn-secondary w-full">
              {syncing === ch ? 'Syncing...' : 'Sync'}
            </button>
          </div>
        ))}
      </div>

      {/* Sync logs */}
      <div className="card p-0 overflow-hidden">
        <div className="px-4 py-3 border-b border-gray-100 flex items-center justify-between">
          <h3 className="font-semibold text-gray-900">Sync History</h3>
          <button onClick={() => refetch()} className="btn-secondary py-1 px-3 text-xs">Refresh</button>
        </div>
        {logs?.length === 0 ? (
          <EmptyState title="No sync history" message="Run a sync to start importing orders from external channels." />
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-sm">
              <thead className="bg-gray-50 border-b border-gray-100">
                <tr>
                  {['Channel', 'Status', 'Orders Synced', 'Duration', 'Message', 'Time', 'Actions'].map((h) => (
                    <th key={h} className="px-4 py-3 text-left text-xs font-semibold text-gray-500 uppercase">{h}</th>
                  ))}
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-50">
                {logs?.map((log) => (
                  <tr key={log.id} className="hover:bg-gray-50">
                    <td className="px-4 py-3 font-medium">{log.channel}</td>
                    <td className="px-4 py-3"><StatusBadge value={log.status} /></td>
                    <td className="px-4 py-3 text-gray-700">{log.ordersSynced}</td>
                    <td className="px-4 py-3 text-gray-500">{log.durationMs}ms</td>
                    <td className="px-4 py-3 text-gray-600 text-xs max-w-xs">
                      <span className="line-clamp-2">{log.message}</span>
                    </td>
                    <td className="px-4 py-3 text-gray-400 text-xs whitespace-nowrap">
                      <div>{format(new Date(log.createdAt), 'MMM d, HH:mm')}</div>
                      <div className="text-gray-300">{formatDistanceToNow(new Date(log.createdAt), { addSuffix: true })}</div>
                    </td>
                    <td className="px-4 py-3">
                      {log.status === 'Failed' && (
                        <button
                          onClick={() => handleRetry(log.id, log.channel)}
                          disabled={syncing !== null}
                          className="text-xs text-blue-600 hover:text-blue-800 font-medium disabled:opacity-50"
                        >
                          Retry
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}
