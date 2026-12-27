import { QueryClientProvider } from '@tanstack/react-query';
import { useState } from 'react';
import { createHashRouter, Outlet, RouterProvider, type RouteObject } from 'react-router';
import { AppError } from './lib/bridge';
import { createQueryClient, useAppData, useBootstrap } from './lib/queries';
import { Layout } from './Layout';
import { BarcodePage } from './pages/BarcodePage';
import { CreditPage } from './pages/CreditPage';
import { DashboardPage } from './pages/DashboardPage';
import { DiagnosticsPage } from './pages/DiagnosticsPage';
import { LocationsPage } from './pages/LocationsPage';
import { PricingPage } from './pages/PricingPage';
import { SettingsPage } from './pages/SettingsPage';
import { SetupPage } from './pages/SetupPage';
import { ShipmentDetailPage } from './pages/ShipmentDetailPage';
import { EditShipmentPage, NewShipmentPage } from './pages/ShipmentFormPage';
import { ShipmentsPage } from './pages/ShipmentsPage';
import { WarehousesPage } from './pages/WarehousesPage';
import { WebhooksPage } from './pages/WebhooksPage';
import { ErrorBoundary } from './ui/ErrorBoundary';
import { ErrorView, Loading, ToastProvider } from './ui/feedback';

function Startup() {
  const { data, error, refetch } = useBootstrap();
  if (data) return <Layout />;
  return <div className="startup">{error ? <ErrorView error={error} onRetry={() => void refetch()} /> : <Loading />}</div>;
}

function RequireCredential() {
  return useAppData().credential === 'stored' ? <Outlet /> : <SetupPage />;
}

export const routes: RouteObject[] = [
  {
    element: <Startup />,
    errorElement: <ErrorView error={AppError.of('KGD-UI-001')} />,
    children: [
      {
        element: <RequireCredential />,
        children: [
          { index: true, element: <DashboardPage /> },
          { path: 'shipments', element: <ShipmentsPage /> },
          { path: 'shipments/:id', element: <ShipmentDetailPage /> },
          { path: 'shipments/:id/edit', element: <EditShipmentPage /> },
          { path: 'new', element: <NewShipmentPage /> },
          { path: 'pricing/:id?', element: <PricingPage /> },
          { path: 'barcode/:id?', element: <BarcodePage /> },
          { path: 'warehouses', element: <WarehousesPage /> },
          { path: 'locations', element: <LocationsPage /> },
          { path: 'webhooks', element: <WebhooksPage /> },
          { path: 'credit', element: <CreditPage /> },
        ],
      },
      { path: 'diagnostics', element: <DiagnosticsPage /> },
      { path: 'settings', element: <SettingsPage /> },
      { path: '*', element: <ErrorView error={AppError.of('KGD-UI-001')} /> },
    ],
  },
];

export function App() {
  const [client] = useState(createQueryClient);
  const [router] = useState(() => createHashRouter(routes));
  return (
    <ErrorBoundary resetKey="/">
      <QueryClientProvider client={client}>
        <ToastProvider>
          <RouterProvider router={router} />
        </ToastProvider>
      </QueryClientProvider>
    </ErrorBoundary>
  );
}
