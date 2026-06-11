import { useLocation } from 'react-router-dom';

const pageTitles: Record<string, { title: string; subtitle: string }> = {
  '/dashboard': { title: 'Dashboard',            subtitle: 'Overview of order reconciliation status' },
  '/orders':    { title: 'Orders',               subtitle: 'All imported orders across channels' },
  '/issues':    { title: 'Reconciliation Issues', subtitle: 'Detected discrepancies and mismatches' },
  '/analytics': { title: 'Analytics',             subtitle: 'Charts and trend analysis' },
  '/sync':      { title: 'Sync Center',           subtitle: 'Manage channel synchronization' },
  '/health':    { title: 'Integration Health',    subtitle: 'External API status and performance' },
};

export default function Header() {
  const { pathname } = useLocation();
  const page = pageTitles[pathname] ?? { title: 'SmartRecon', subtitle: '' };

  return (
    <header className="bg-white border-b border-gray-200 px-6 py-4 shrink-0">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-xl font-semibold text-gray-900">{page.title}</h1>
          <p className="text-sm text-gray-500 mt-0.5">{page.subtitle}</p>
        </div>
        <div className="flex items-center gap-2">
          <div className="w-2 h-2 rounded-full bg-green-400 animate-pulse" />
          <span className="text-xs text-gray-500">Live</span>
        </div>
      </div>
    </header>
  );
}
