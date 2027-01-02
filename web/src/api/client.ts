import createClient from 'openapi-fetch';
import { apiBaseUrl } from '@/api/baseUrl';
import type { paths } from '@/api/schema';
import { getAccessToken, refreshSession } from '@/auth/session';

/**
 * Typed API client. Paths, parameters and responses come from docs/api/openapi.yaml,
 * so a call that does not match the contract is a compile error.
 */
export const api = createClient<paths>({ baseUrl: apiBaseUrl, fetch: fetchSignedIn });

/** Sends the access token. If the API refuses it, gets a new one and tries once more. */
async function fetchSignedIn(request: Request): Promise<Response> {
  const token = getAccessToken();
  // A request's body can only be read once, so keep a copy for the second try.
  const secondTry = request.clone();
  const response = await send(request, token);
  if (response.status !== 401 || !token) {
    return response;
  }

  // Another request may have refreshed the token while this one was waiting.
  if (getAccessToken() === token) {
    await refreshSession();
  }
  const newToken = getAccessToken();
  return newToken && newToken !== token ? send(secondTry, newToken) : response;
}

function send(request: Request, token: string | undefined): Promise<Response> {
  if (token) {
    request.headers.set('Authorization', `Bearer ${token}`);
  }
  return globalThis.fetch(request);
}
