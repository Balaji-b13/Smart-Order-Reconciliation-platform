import { useQuery } from '@tanstack/react-query';
import { getIntegrationHealth, refreshHealth } from '../services/api';
import LoadingSpinner from '../components/common/LoadingSpinner';
import ErrorState from '../components/common/ErrorState';
import { format, formatDistanceToNow } from 'date-fns';
import toast from 'react-hot-toast';
import { useState } from 'react';

const statusColors: Record<string, string> = {
  Healthy:   'bg-green-100 text-green-800 border-green-200',
  Degraded:  'bg-yellow-100 text-yellow-800 border-yellow-200',
  Unhealthy: 'bg-red-100 text-red-800 border-red-200',
  Unknown:   'bg-gray-100 text-gray-600 border-gray-200',
};

const indicatorColors: Record<string, string> = {
  Healthy:   'bg-green-400',
  Degraded:  'bg-yellow-400',
  Unhealthy: 'bg-red-400',
  Unknown:   'bg-gray-300',
};

const channelDescriptions: Record<string, string> = {
  Amazon:          'DummyJSON Carts API · https://dummyjson.com/carts',
  Noon:            'FakeStore API · https://fakestoreapi.com/products',
  MerchantWebsite: 'Local PostgreSQL database · Internal channel',
};

export default function IntegrationHealthPage() {
  const [refreshing, setRefreshing] = useState(false);
  const { data, isLoading, error, refetch } = useQuery({
    queryKey: ['integration-health'],
    queryFn: getIntegrationHealth,
    refetchInterval: 60_000,
  });

  const handleRefresh = async () => {
    setRefreshing(true);
    try {
      await refreshHealth();
      refetch();
      toast.success('Health records refreshed');
    } catch (e: unknown) {
      toast.error(e instanceof Error ? e.message : 'Refresh failed');
    } finally { setRefreshing(false); }
  };

  if (isLoading) return <LoadingSpinner message="Loading integration health..." />;
  if (error) return <ErrorState message={(error as Error).message} onRetry={() => refetch()} />;

  const healthy = data?.filter((h) => h.status === 'Healthy').length ?? 0;

  return (
    <div className="space-y-6">
      {/* Summary */}
      <div className="grid grid-cols-3 gap-4">
        <div className="card text-center">
          <p className="text-3xl font-bold text-green-600">{healthy}</p>
          <p className="text-sm text-gray-500 mt-1">Healthy</p>
        </div>
        <div className="card text-center">
          <p className="text-3xl font-bold text-yellow-600">{data?.filter((h) => h.status === 'Degraded').length ?? 0}</p>
          <p className="text-sm text-gray-500 mt-1">Degraded</p>
        </div>
        <div className="card text-center">
          <p className="text-3xl font-bold text-red-600">{data?.filter((h) => h.status === 'Unhealthy').length ?? 0}</p>
          <p className="text-sm text-gray-500 mt-1">Unhealthy</p>
        </div>
      </div>

      {/* Action bar */}
      <div className="flex justify-end">
        <button onClick={handleRefresh} disabled={refreshing} className="btn-secondary">
          {refreshing ? 'Refreshing...' : '↻ Refresh Health'}
        </button>
      </div>

      {/* Integration cards */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        {data?.map((health) => (
          <div key={health.id} className={`card border-2 ${statusColors[health.status] ?? statusColors.Unknown}`}>
            <div className="flex items-center justify-between mb-4">
              <div className="flex items-center gap-3">
                <div className={`w-3 h-3 rounded-full ${indicatorColors[health.status] ?? indicatorColors.Unknown} ${health.status === 'Healthy' ? 'animate-pulse' : ''}`} />
                <h3 className="font-semibold">{health.channel}</h3>
              </div>
              <span className={`badge border ${statusColors[health.status]}`}>{health.status}</span>
            </div>

            <p className="text-xs text-gray-500 mb-4">{channelDescriptions[health.channel] ?? health.channel}</p>

            <div className="grid grid-cols-2 gap-3 text-sm">
              <div className="bg-white bg-opacity-60 rounded-lg p-3">
                <p className="text-xs text-gray-500">Response Time</p>
                <p className="font-bold mt-1">{health.responseTime > 0 ? `${health.responseTime}ms` : '—'}</p>
              </div>
              <div className="bg-white bg-opacity-60 rounded-lg p-3">
                <p className="text-xs text-gray-500">Failure Count</p>
                <p className={`font-bold mt-1 ${health.failureCount > 0 ? 'text-red-600' : 'text-green-600'}`}>
                  {health.failureCount}
                </p>
              </div>
              <div className="bg-white bg-opacity-60 rounded-lg p-3">
                <p className="text-xs text-gray-500">Last Sync</p>
                <p className="font-medium mt-1 text-xs">
                  {health.lastSyncStatus ? (
                    <span className={health.lastSyncStatus === 'Success' ? 'text-green-700' : 'text-red-700'}>
                      {health.lastSyncStatus}
                    </span>
                  ) : '—'}
                </p>
              </div>
              <div className="bg-white bg-opacity-60 rounded-lg p-3">
                <p className="text-xs text-gray-500">Last Checked</p>
                <p className="font-medium mt-1 text-xs">
                  {formatDistanceToNow(new Date(health.lastChecked), { addSuffix: true })}
                </p>
              </div>
            </div>

            {health.lastSyncAt && (
              <p className="text-xs text-gray-400 mt-3 text-center">
                Last sync: {format(new Date(health.lastSyncAt), 'MMM d, yyyy HH:mm')}
              </p>
            )}
          </div>
        ))}
      </div>
    </div>
  );
}
