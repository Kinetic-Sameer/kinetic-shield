import createClient from 'openapi-fetch';
import { apiBaseUrl } from '@/api/baseUrl';
import type { components, paths } from '@/api/schema';

export type User = components['schemas']['User'];
type TokenResponse = components['schemas']['TokenResponse'];

export type Session =
  /** The app has just opened and is asking the API whether the user is still signed in. */
  | { status: 'loading' }
  /** The API could not answer that question, so the user may well be signed in. */
  | { status: 'unavailable' }
  | { status: 'signed-out' }
  | { status: 'signed-in'; user: User; expiresAt: number };

/**
 * The access token lives in this variable and nowhere else. Anything in localStorage or sessionStorage
 * can be read by a script injected into the page, and stays there after the tab closes. After a reload
 * the token is gone, and the refresh cookie, which no script can read, gets a new one.
 */
let accessToken: string | undefined;
let session: Session = { status: 'loading' };
const listeners = new Set<() => void>();

/** Calls that use the refresh cookie. Apart from the main client, which adds and renews the token. */
const authApi = createClient<paths>({
  baseUrl: apiBaseUrl,
  // Looks fetch up on every call, so tests can replace it.
  fetch: (request) => globalThis.fetch(request),
});

export function getAccessToken() {
  return accessToken;
}

export function getSession() {
  return session;
}

export function subscribe(listener: () => void) {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
}

/** Returns a message for the user when it fails. */
export function signIn(email: string, password: string): Promise<string | undefined> {
  return oneAtATime(async () => {
    try {
      const { data, response } = await authApi.POST('/auth/login', { body: { email, password } });
      if (data) {
        start(data);
        return undefined;
      }
      switch (response.status) {
        case 400:
        case 401:
          return 'That email and password do not match.';
        case 429:
          return 'Too many attempts. Wait a minute, then try again.';
        default:
          return 'Something went wrong. Try again in a moment.';
      }
    } catch {
      return 'Kinetic Shield cannot be reached. Check your connection and try again.';
    }
  });
}

/** Returns false when the API did not confirm it. The cookie still works then, so the user stays signed in. */
export function signOut(): Promise<boolean> {
  return oneAtATime(async () => {
    try {
      const { response } = await authApi.POST('/auth/logout');
      // 401 means the session had already ended.
      if (!response.ok && response.status !== 401) {
        return false;
      }
    } catch {
      return false;
    }
    end({ status: 'signed-out' });
    return true;
  });
}

let refreshing: Promise<void> | undefined;

/** Gets a new access token with the refresh cookie. Calls made while one is running share its result. */
export function refreshSession(): Promise<void> {
  refreshing ??= oneAtATime(refresh).finally(() => {
    refreshing = undefined;
  });
  return refreshing;
}

async function refresh() {
  try {
    // keepalive lets it finish if the page closes, or the browser would miss the new cookie.
    const { data, response } = await authApi.POST('/auth/refresh', { keepalive: true });
    if (data) {
      start(data);
      return;
    }
    if (response.status === 401) {
      end({ status: 'signed-out' });
      return;
    }
  } catch {
    // No connection. Handled below, like a server error.
  }

  // A lost connection does not sign anyone out. The next request with an expired token tries again.
  if (session.status !== 'signed-in') {
    end({ status: 'unavailable' });
  }
}

/** Forgets the session and starts over. For "try again", and between tests. */
export function resetSession() {
  end({ status: 'loading' });
}

/**
 * Runs one call at a time across every open tab. A refresh token works once, so if two tabs sent
 * the same one, the API would take it for a stolen token and end the session.
 */
function oneAtATime<T>(call: () => Promise<T>): Promise<T> {
  // Browsers only offer locks on HTTPS and localhost, which is also where they accept the cookie.
  return 'locks' in navigator ? navigator.locks.request('kinetic-shield-session', call) : call();
}

function start(tokens: TokenResponse) {
  accessToken = tokens.accessToken;
  update({
    status: 'signed-in',
    user: tokens.user,
    expiresAt: Date.now() + tokens.expiresIn * 1000,
  });
}

function end(next: Session) {
  accessToken = undefined;
  update(next);
}

function update(next: Session) {
  session = next;
  listeners.forEach((listener) => {
    listener();
  });
}
