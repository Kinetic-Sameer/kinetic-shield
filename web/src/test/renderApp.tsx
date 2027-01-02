import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render } from '@testing-library/react';
import { createMemoryRouter } from 'react-router';
import { RouterProvider } from 'react-router/dom';
import { vi } from 'vitest';
import type { components } from '@/api/schema';
import { AuthProvider } from '@/auth/AuthProvider';
import { routes } from '@/routes';

type Schemas = components['schemas'];
type Respond = (request: Request) => Response | Promise<Response>;

const healthy: Schemas['Health'] = {
  status: 'Healthy',
  checks: { self: 'Healthy', database: 'Healthy' },
};

/** What the API answers when a login or a refresh works. */
export function tokens(accessToken = 'access-token'): Response {
  const body: Schemas['TokenResponse'] = {
    accessToken,
    tokenType: 'Bearer',
    expiresIn: 900,
    user: {
      id: '0199d3a0-0000-7000-8000-00000000000a',
      email: 'ada@example.com',
      displayName: 'Ada',
      roles: ['Auditor'],
    },
  };
  return Response.json(body);
}

export function status(code: number): Response {
  return new Response(null, { status: code });
}

/**
 * Renders the whole app at a path, with a stand-in for the API. The user is signed in, unless the
 * test gives another answer for 'POST /auth/refresh'.
 */
export function renderApp(path: string, answers: Record<string, Respond> = {}) {
  const api: Record<string, Respond> = {
    'GET /health': () => Response.json(healthy),
    'POST /auth/refresh': () => tokens(),
    ...answers,
  };
  const fetch = vi.fn<(request: Request) => Promise<Response>>(async (request) => {
    const respond = api[endpoint(request)];
    if (!respond) {
      throw new Error(`The test has no answer for ${endpoint(request)}.`);
    }
    return respond(request);
  });
  vi.stubGlobal('fetch', fetch);

  const queryClient = new QueryClient();
  const router = createMemoryRouter(routes, { initialEntries: [path] });
  render(
    <QueryClientProvider client={queryClient}>
      <AuthProvider>
        <RouterProvider router={router} />
      </AuthProvider>
    </QueryClientProvider>,
  );

  return {
    queryClient,
    router,
    /** The requests the app sent to one endpoint, such as 'GET /health'. */
    requestsTo: (name: string) =>
      fetch.mock.calls.map(([request]) => request).filter((request) => endpoint(request) === name),
  };
}

function endpoint(request: Request) {
  return `${request.method} ${new URL(request.url).pathname.replace('/api/v1', '')}`;
}
