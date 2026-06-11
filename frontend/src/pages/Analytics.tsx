import { useQuery } from '@tanstack/react-query';
import {
  Chart as ChartJS, ArcElement, Tooltip, Legend, CategoryScale,
  LinearScale, BarElement, LineElement, PointElement, Title
} from 'chart.js';
import { Doughnut, Bar, Line } from 'react-chartjs-2';
import { getIssueAnalytics, getChannelAnalytics } from '../services/api';
import LoadingSpinner from '../components/common/LoadingSpinner';
import ErrorState from '../components/common/ErrorState';

ChartJS.register(ArcElement, Tooltip, Legend, CategoryScale, LinearScale, BarElement, LineElement, PointElement, Title);

const COLORS = ['#3b82f6', '#ef4444', '#f59e0b', '#10b981', '#8b5cf6', '#f97316'];

export default function Analytics() {
  const { data: issueData, isLoading: il, error: ie, refetch: ir } = useQuery({
    queryKey: ['analytics-issues'],
    queryFn: getIssueAnalytics,
  });
  const { data: channelData, isLoading: cl, error: ce, refetch: cr } = useQuery({
    queryKey: ['analytics-channels'],
    queryFn: getChannelAnalytics,
  });

  if (il || cl) return <LoadingSpinner message="Loading analytics..." />;
  if (ie || ce) return <ErrorState message={(ie || ce as Error)?.message} onRetry={() => { ir(); cr(); }} />;

  const issueTypeChart = {
    labels: Object.keys(issueData?.issuesByType ?? {}),
    datasets: [{
      data: Object.values(issueData?.issuesByType ?? {}),
      backgroundColor: COLORS,
      borderWidth: 0,
    }],
  };

  const issueStatusChart = {
    labels: Object.keys(issueData?.issuesByStatus ?? {}),
    datasets: [{
      data: Object.values(issueData?.issuesByStatus ?? {}),
      backgroundColor: ['#ef4444', '#f59e0b', '#10b981', '#6b7280'],
      borderWidth: 0,
    }],
  };

  const channelOrdersChart = {
    labels: Object.keys(channelData?.ordersByChannel ?? {}),
    datasets: [{
      label: 'Orders',
      data: Object.values(channelData?.ordersByChannel ?? {}),
      backgroundColor: COLORS,
      borderRadius: 6,
    }],
  };

  const dailyTrendChart = {
    labels: issueData?.dailyTrend.map((d) => d.date) ?? [],
    datasets: [{
      label: 'Issues Detected',
      data: issueData?.dailyTrend.map((d) => d.count) ?? [],
      borderColor: '#3b82f6',
      backgroundColor: 'rgba(59,130,246,0.1)',
      tension: 0.4,
      fill: true,
    }],
  };

  const commonOptions = { responsive: true, plugins: { legend: { position: 'bottom' as const } } };

  return (
    <div className="space-y-6">
      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        <div className="card">
          <h3 className="font-semibold text-gray-900 mb-4">Issues by Type</h3>
          {Object.keys(issueData?.issuesByType ?? {}).length > 0 ? (
            <Doughnut data={issueTypeChart} options={commonOptions} />
          ) : <p className="text-sm text-gray-400 text-center py-8">No issues data available</p>}
        </div>

        <div className="card">
          <h3 className="font-semibold text-gray-900 mb-4">Issues by Status</h3>
          {Object.keys(issueData?.issuesByStatus ?? {}).length > 0 ? (
            <Doughnut data={issueStatusChart} options={commonOptions} />
          ) : <p className="text-sm text-gray-400 text-center py-8">No status data available</p>}
        </div>

        <div className="card">
          <h3 className="font-semibold text-gray-900 mb-4">Orders by Channel</h3>
          {Object.keys(channelData?.ordersByChannel ?? {}).length > 0 ? (
            <Bar data={channelOrdersChart} options={{ ...commonOptions, plugins: { legend: { display: false } } }} />
          ) : <p className="text-sm text-gray-400 text-center py-8">No orders data available</p>}
        </div>

        <div className="card">
          <h3 className="font-semibold text-gray-900 mb-4">Issue Detection Trend (7 days)</h3>
          {issueData?.dailyTrend.length ? (
            <Line data={dailyTrendChart} options={commonOptions} />
          ) : <p className="text-sm text-gray-400 text-center py-8">No trend data available</p>}
        </div>
      </div>

      {/* Channel health table */}
      <div className="card">
        <h3 className="font-semibold text-gray-900 mb-4">Channel Health Summary</h3>
        <div className="overflow-x-auto">
          <table className="w-full text-sm">
            <thead className="bg-gray-50 border-b border-gray-100">
              <tr>
                {['Channel', 'Total Orders', 'Total Issues', 'Health Score', 'Status'].map((h) => (
                  <th key={h} className="px-4 py-3 text-left text-xs font-semibold text-gray-500 uppercase">{h}</th>
                ))}
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-50">
              {channelData?.channelSummaries.map((s) => (
                <tr key={s.channel} className="hover:bg-gray-50">
                  <td className="px-4 py-3 font-medium">{s.channel}</td>
                  <td className="px-4 py-3 text-gray-600">{s.totalOrders}</td>
                  <td className="px-4 py-3 text-gray-600">{s.totalIssues}</td>
                  <td className="px-4 py-3">
                    <div className="flex items-center gap-2">
                      <div className="flex-1 bg-gray-100 rounded-full h-2 max-w-[100px]">
                        <div className={`h-2 rounded-full ${s.healthScore >= 80 ? 'bg-green-500' : s.healthScore >= 50 ? 'bg-yellow-500' : 'bg-red-500'}`}
                          style={{ width: `${s.healthScore}%` }} />
                      </div>
                      <span className="text-xs font-medium">{s.healthScore.toFixed(1)}%</span>
                    </div>
                  </td>
                  <td className="px-4 py-3">
                    <span className={`badge ${s.status === 'Healthy' ? 'bg-green-100 text-green-800' : s.status === 'Degraded' ? 'bg-yellow-100 text-yellow-800' : 'bg-red-100 text-red-800'}`}>
                      {s.status}
                    </span>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}
