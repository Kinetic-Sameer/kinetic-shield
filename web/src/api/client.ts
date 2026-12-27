import createClient from 'openapi-fetch';
import type { paths } from '@/api/schema';

/**
 * Typed API client. Paths, parameters and responses come from docs/api/openapi.yaml,
 * so a call that does not match the contract is a compile error.
 */
export const api = createClient<paths>({
  baseUrl: `${window.location.origin}/api/v1`,
  // Looks fetch up on every call, so tests can replace it.
  fetch: (request) => globalThis.fetch(request),
});
