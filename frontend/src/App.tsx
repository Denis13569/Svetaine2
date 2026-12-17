import { Navigate, Route, Routes } from 'react-router-dom';
import { useAuth } from './auth/AuthProvider';
import { AppShell } from './components/AppShell';
import { Loading } from './components/UI';
import { AuthPage } from './pages/AuthPage';
import { DashboardPage } from './pages/DashboardPage';
import { ParksPage } from './pages/ParksPage';
import { TurbinesPage } from './pages/TurbinesPage';
import { FaultsPage } from './pages/FaultsPage';
import { UsersPage } from './pages/UsersPage';

function SecuredRoutes() {
  const { role } = useAuth();
  return <Routes>
    <Route element={<AppShell />}>
      <Route index element={<DashboardPage />} />
      <Route path="/parks" element={<ParksPage />} />
      <Route path="/parks/:parkId/turbines" element={<TurbinesPage />} />
      <Route path="/parks/:parkId/turbines/:turbineId/faults" element={<FaultsPage />} />
      <Route path="/users" element={role === 'administrator' ? <UsersPage /> : <Navigate to="/" replace />} />
      <Route path="*" element={<Navigate to="/" replace />} />
    </Route>
  </Routes>;
}

export default function App() {
  const { tokens, loading } = useAuth();
  if (loading) return <div className="startup"><div className="startup__logo">WG</div><Loading label="Tikrinama sesija..." /></div>;
  if (!tokens) return <AuthPage />;
  return <SecuredRoutes />;
}
