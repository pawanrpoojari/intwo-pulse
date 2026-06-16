import { useIsAuthenticated } from "@azure/msal-react";
import { Navigate, Outlet, Route, Routes } from "react-router-dom";
import { useProfile } from "./api/hooks";
import { AppShell } from "./components/AppShell";
import { useLayoutStyles } from "./components/layout";
import { AccessDeniedPage, LoadingPage } from "./pages/AccessDeniedPage";
import { AdminConsentCallbackPage, DynamicsConfigPage } from "./pages/DynamicsConfigPage";
import { CustomersPage } from "./pages/CustomersPage";
import { HomePage } from "./pages/HomePage";
import { UserDetailPage } from "./pages/UserDetailPage";
import { UsersPage } from "./pages/UsersPage";

function AdminGuard() {
  const isAuthenticated = useIsAuthenticated();
  const { data: profile, isLoading, isError } = useProfile(isAuthenticated);

  if (!isAuthenticated) {
    return <Navigate to="/" replace />;
  }

  if (isLoading) {
    return <LoadingPage />;
  }

  if (isError || !profile?.isIntwoAdmin) {
    return <AccessDeniedPage />;
  }

  return <Outlet />;
}

export function AppRoutes() {
  const layout = useLayoutStyles();

  return (
    <div className={layout.page}>
      <AppShell>
        <Routes>
          <Route path="/" element={<HomePage />} />
          <Route path="/auth/admin-consent-callback" element={<AdminConsentCallbackPage />} />
          <Route element={<AdminGuard />}>
            <Route path="/admin/users" element={<UsersPage />} />
            <Route path="/admin/users/:userId" element={<UserDetailPage />} />
            <Route path="/admin/customers" element={<CustomersPage />} />
            <Route path="/admin/customers/:customerId/dynamics" element={<DynamicsConfigPage />} />
          </Route>
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </AppShell>
    </div>
  );
}
