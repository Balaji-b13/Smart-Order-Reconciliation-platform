import { NavLink } from 'react-router-dom';

const navItems = [
  { to: '/dashboard',  label: 'Dashboard',           icon: '▦' },
  { to: '/orders',     label: 'Orders',               icon: '◫' },
  { to: '/issues',     label: 'Reconciliation Issues', icon: '⚠' },
  { to: '/analytics',  label: 'Analytics',             icon: '◈' },
  { to: '/sync',       label: 'Sync Center',           icon: '↻' },
  { to: '/health',     label: 'Integration Health',    icon: '♡' },
];

export default function Sidebar() {
  return (
    <aside className="w-64 bg-gray-900 text-white flex flex-col shrink-0">
      <div className="p-6 border-b border-gray-700">
        <div className="flex items-center gap-3">
          <div className="w-9 h-9 bg-blue-500 rounded-lg flex items-center justify-center text-lg font-bold">S</div>
          <div>
            <div className="font-semibold text-sm">SmartRecon</div>
            <div className="text-xs text-gray-400">Order Reconciliation</div>
          </div>
        </div>
      </div>

      <nav className="flex-1 p-4 space-y-1">
        {navItems.map((item) => (
          <NavLink
            key={item.to}
            to={item.to}
            className={({ isActive }) =>
              `flex items-center gap-3 px-3 py-2.5 rounded-lg text-sm transition-colors ${
                isActive
                  ? 'bg-blue-600 text-white font-medium'
                  : 'text-gray-300 hover:bg-gray-800 hover:text-white'
              }`
            }
          >
            <span className="text-base w-5 text-center">{item.icon}</span>
            {item.label}
          </NavLink>
        ))}
      </nav>

      <div className="p-4 border-t border-gray-700">
        <div className="text-xs text-gray-500">v1.0.0 · Production</div>
      </div>
    </aside>
  );
}
