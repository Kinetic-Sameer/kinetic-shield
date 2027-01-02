import { useQueryClient } from '@tanstack/react-query';
import { useEffect, useMemo, useSyncExternalStore, type ReactNode } from 'react';
import { AuthContext } from '@/auth/AuthContext';
import {
  getSession,
  refreshSession,
  resetSession,
  signIn,
  signOut,
  subscribe,
} from '@/auth/session';

/** How long before the access token expires to replace it. */
const REFRESH_EARLY_MS = 60_000;

export function AuthProvider({ children }: { children: ReactNode }) {
  const session = useSyncExternalStore(subscribe, getSession);
  const queryClient = useQueryClient();
  const isLoading = session.status === 'loading';
  const expiresAt = session.status === 'signed-in' ? session.expiresAt : undefined;
  const userId = session.status === 'signed-in' ? session.user.id : undefined;

  useEffect(() => {
    if (isLoading) {
      void refreshSession();
    }
  }, [isLoading]);

  useEffect(() => {
    if (expiresAt === undefined) {
      return;
    }
    const timer = setTimeout(
      () => void refreshSession(),
      expiresAt - REFRESH_EARLY_MS - Date.now(),
    );
    return () => {
      clearTimeout(timer);
    };
  }, [expiresAt]);

  useEffect(() => {
    if (userId === undefined) {
      return;
    }
    // When this user leaves, drop what they loaded, so the next one cannot see it.
    return () => {
      queryClient.clear();
    };
  }, [userId, queryClient]);

  const auth = useMemo(() => ({ session, signIn, signOut, retry: resetSession }), [session]);
  return <AuthContext value={auth}>{children}</AuthContext>;
}
