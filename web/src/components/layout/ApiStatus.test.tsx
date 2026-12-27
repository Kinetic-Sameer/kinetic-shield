import { screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { renderApp } from '@/test/renderApp';

describe('ApiStatus', () => {
  it('calls /health and shows that the API is connected', async () => {
    const { fetch } = renderApp('/clients');

    expect(await screen.findByText('API connected')).toBeInTheDocument();
    const request = fetch.mock.calls[0]?.[0];
    expect(request?.method).toBe('GET');
    expect(new URL(request?.url ?? '').pathname).toBe('/api/v1/health');
  });

  it('shows a problem when the API answers but is unhealthy', async () => {
    renderApp('/clients', () =>
      Promise.resolve(Response.json({ status: 'Unhealthy' }, { status: 503 })),
    );

    expect(await screen.findByText('API has a problem')).toBeInTheDocument();
  });

  it.each([
    ['cannot be reached', () => Promise.reject(new TypeError('Failed to fetch'))],
    ['answers with an unexpected error', () => Promise.resolve(new Response('', { status: 500 }))],
  ])('shows that the API is unavailable when it %s', async (_, respond) => {
    renderApp('/clients', respond);

    expect(await screen.findByText('API unavailable')).toBeInTheDocument();
  });
});
