import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render } from '@testing-library/react';
import { createMemoryRouter } from 'react-router';
import { RouterProvider } from 'react-router/dom';
import { vi } from 'vitest';
import type { components } from '@/api/schema';
import { routes } from '@/routes';

type Health = components['schemas']['Health'];

const healthy: Health = { status: 'Healthy', checks: { self: 'Healthy', database: 'Healthy' } };

/** Renders the whole app at a path, with a stand-in for the API. */
export function renderApp(
  path: string,
  respond: () => Promise<Response> = () => Promise.resolve(Response.json(healthy)),
) {
  const fetch = vi.fn<(request: Request) => Promise<Response>>(respond);
  vi.stubGlobal('fetch', fetch);

  render(
    <QueryClientProvider client={new QueryClient()}>
      <RouterProvider router={createMemoryRouter(routes, { initialEntries: [path] })} />
    </QueryClientProvider>,
  );

  return { fetch };
}
