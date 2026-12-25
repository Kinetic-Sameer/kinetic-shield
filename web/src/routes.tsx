import { Navigate, type RouteObject } from 'react-router';
import { AppLayout } from '@/components/layout/AppLayout';
import { ClientsPage } from '@/pages/ClientsPage';
import { ErrorPage } from '@/pages/ErrorPage';
import { NotFoundPage } from '@/pages/NotFoundPage';
import { TemplatesPage } from '@/pages/TemplatesPage';

/** Kept apart from the browser router, so tests can run the same routes in memory. */
export const routes: RouteObject[] = [
  {
    path: '/',
    element: <AppLayout />,
    errorElement: <ErrorPage />,
    children: [
      { index: true, element: <Navigate to="/clients" replace /> },
      { path: 'clients', element: <ClientsPage /> },
      { path: 'templates', element: <TemplatesPage /> },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
];
