import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { getOrders } from '../services/api';
import StatusBadge from '../components/common/StatusBadge';
import LoadingSpinner from '../components/common/LoadingSpinner';
import ErrorState from '../components/common/ErrorState';
import EmptyState from '../components/common/EmptyState';
import { format } from 'date-fns';

const CHANNELS = ['', 'Amazon', 'Noon', 'MerchantWebsite'];

export default function Orders() {
  const [channel, setChannel] = useState('');
  const [search, setSearch] = useState('');

  const { data, isLoading, error, refetch } = useQuery({
    queryKey: ['orders', channel],
    queryFn: () => getOrders(channel || undefined),
  });

  const filtered = data?.orders.filter((o) =>
    !search ||
    o.externalOrderId.toLowerCase().includes(search.toLowerCase()) ||
    o.customerName.toLowerCase().includes(search.toLowerCase())
  ) ?? [];

  if (isLoading) return <LoadingSpinner message="Loading orders..." />;
  if (error) return <ErrorState message={(error as Error).message} onRetry={() => refetch()} />;

  return (
    <div className="space-y-4">
      {/* Summary cards */}
      <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
        {CHANNELS.slice(1).map((ch) => (
          <button
            key={ch}
            onClick={() => setChannel(channel === ch ? '' : ch)}
            className={`card text-left transition-all hover:shadow-md ${channel === ch ? 'ring-2 ring-blue-500' : ''}`}
          >
            <p className="text-xs text-gray-500 font-medium">{ch === 'MerchantWebsite' ? 'Merchant Web' : ch}</p>
            <p className="text-2xl font-bold text-gray-900 mt-1">{data?.countByChannel[ch] ?? 0}</p>
          </button>
        ))}
        <div className="card">
          <p className="text-xs text-gray-500 font-medium">Total</p>
          <p className="text-2xl font-bold text-gray-900 mt-1">{data?.totalCount ?? 0}</p>
        </div>
      </div>

      {/* Filters */}
      <div className="flex items-center gap-3">
        <input
          type="text"
          placeholder="Search by order ID or customer..."
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          className="flex-1 px-3 py-2 text-sm border border-gray-200 rounded-lg focus:outline-none focus:ring-2 focus:ring-blue-500"
        />
        <select
          value={channel}
          onChange={(e) => setChannel(e.target.value)}
          className="px-3 py-2 text-sm border border-gray-200 rounded-lg focus:outline-none focus:ring-2 focus:ring-blue-500"
        >
          {CHANNELS.map((ch) => (
            <option key={ch} value={ch}>{ch || 'All Channels'}</option>
          ))}
        </select>
        {(channel || search) && (
          <button onClick={() => { setChannel(''); setSearch(''); }} className="btn-secondary">Clear</button>
        )}
      </div>

      {/* Table */}
      {filtered.length === 0 ? (
        <EmptyState
          title="No orders found"
          message="Try adjusting your filters or run a sync to import orders from external channels."
        />
      ) : (
        <div className="card p-0 overflow-hidden">
          <div className="overflow-x-auto">
            <table className="w-full text-sm">
              <thead className="bg-gray-50 border-b border-gray-100">
                <tr>
                  {['Order ID', 'Channel', 'Customer', 'Amount', 'Status', 'Issues', 'Created', 'Synced'].map((h) => (
                    <th key={h} className="px-4 py-3 text-left text-xs font-semibold text-gray-500 uppercase tracking-wide">{h}</th>
                  ))}
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-50">
                {filtered.map((order) => (
                  <tr key={order.id} className="hover:bg-gray-50 transition-colors">
                    <td className="px-4 py-3 font-mono text-xs font-medium text-blue-600">#{order.externalOrderId}</td>
                    <td className="px-4 py-3"><StatusBadge value={order.channel} /></td>
                    <td className="px-4 py-3 text-gray-700 max-w-[160px] truncate">{order.customerName}</td>
                    <td className="px-4 py-3 font-medium text-gray-900">${order.amount.toFixed(2)}</td>
                    <td className="px-4 py-3"><StatusBadge value={order.status} /></td>
                    <td className="px-4 py-3">
                      {order.issueCount > 0 ? (
                        <span className="badge bg-red-100 text-red-700">{order.issueCount} issue{order.issueCount > 1 ? 's' : ''}</span>
                      ) : (
                        <span className="badge bg-green-100 text-green-700">Clean</span>
                      )}
                    </td>
                    <td className="px-4 py-3 text-gray-500 text-xs">{format(new Date(order.createdAt), 'MMM d, yyyy')}</td>
                    <td className="px-4 py-3 text-gray-400 text-xs">{format(new Date(order.syncedAt), 'HH:mm:ss')}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <div className="px-4 py-3 bg-gray-50 border-t border-gray-100 text-xs text-gray-500">
            Showing {filtered.length} of {data?.totalCount ?? 0} orders
          </div>
        </div>
      )}
    </div>
  );
}
