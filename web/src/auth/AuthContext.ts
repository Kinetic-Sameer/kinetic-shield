import { createContext, use } from 'react';
import type { Session, signIn, signOut } from '@/auth/session';

/** Who is signed in, and how to change that. The access token is left out, as no component needs it. */
export type Auth = {
  session: Session;
  signIn: typeof signIn;
  signOut: typeof signOut;
  /** Asks the API again after it could not be reached. */
  retry: () => void;
};

export const AuthContext = createContext<Auth | undefined>(undefined);

export function useAuth(): Auth {
  const auth = use(AuthContext);
  if (!auth) {
    throw new Error('useAuth needs an AuthProvider above it.');
  }
  return auth;
}
