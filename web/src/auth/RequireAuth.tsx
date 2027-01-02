import type { ReactNode } from 'react';
import { Navigate, useLocation } from 'react-router';
import { useAuth } from '@/auth/AuthContext';
import { SessionPending } from '@/auth/SessionPending';

/**
 * Shows its children only to a signed-in user, and sends anyone else to the login page. This is for
 * convenience: what protects the data is the API, which checks every request.
 */
export function RequireAuth({ children }: { children: ReactNode }) {
  const { session } = useAuth();
  const location = useLocation();

  switch (session.status) {
    case 'signed-in':
      return children;
    case 'signed-out':
      // Kept in the browser history and not in the address, so a link cannot choose where login leads.
      return <Navigate to="/login" replace state={{ from: location }} />;
    default:
      return <SessionPending status={session.status} />;
  }
}
