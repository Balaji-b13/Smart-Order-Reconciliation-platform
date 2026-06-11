import { Routes, Route, Navigate } from 'react-router-dom';
import Layout from './components/Layout/Layout';
import Dashboard from './pages/Dashboard';
import Orders from './pages/Orders';
import ReconciliationIssues from './pages/ReconciliationIssues';
import Analytics from './pages/Analytics';
import SyncCenter from './pages/SyncCenter';
import IntegrationHealthPage from './pages/IntegrationHealth';

export default function App() {
  return (
    <Layout>
      <Routes>
        <Route path="/" element={<Navigate to="/dashboard" replace />} />
        <Route path="/dashboard" element={<Dashboard />} />
        <Route path="/orders" element={<Orders />} />
        <Route path="/issues" element={<ReconciliationIssues />} />
        <Route path="/analytics" element={<Analytics />} />
        <Route path="/sync" element={<SyncCenter />} />
        <Route path="/health" element={<IntegrationHealthPage />} />
      </Routes>
    </Layout>
  );
}
