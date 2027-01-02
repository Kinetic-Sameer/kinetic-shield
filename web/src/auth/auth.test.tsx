import { act, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { api } from '@/api/client';
import { refreshSession } from '@/auth/session';
import { renderApp, status, tokens } from '@/test/renderApp';

const signedOut = { 'POST /auth/refresh': () => status(401) };

async function submitLogin() {
  await userEvent.type(await screen.findByLabelText('Email'), 'ada@example.com');
  await userEvent.type(screen.getByLabelText('Password'), 'correct horse battery');
  await userEvent.click(screen.getByRole('button', { name: 'Sign in' }));
}

function heading(name: string) {
  return screen.findByRole('heading', { level: 1, name });
}

afterEach(() => {
  vi.useRealTimers();
});

describe('protected pages', () => {
  it('sends a signed-out visitor to login, and back to the same page after signing in', async () => {
    const { router, requestsTo } = renderApp('/templates?status=draft#latest', {
      ...signedOut,
      'POST /auth/login': () => tokens(),
    });

    expect(await heading('Sign in')).toBeInTheDocument();
    expect(router.state.location.pathname).toBe('/login');
    await submitLogin();

    expect(await heading('Checklist templates')).toBeInTheDocument();
    expect(router.state.location).toMatchObject({
      pathname: '/templates',
      search: '?status=draft',
      hash: '#latest',
    });
    expect(await requestsTo('POST /auth/login')[0]?.json()).toEqual({
      email: 'ada@example.com',
      password: 'correct horse battery',
    });
  });

  it('opens the page without a login when the refresh cookie still works', async () => {
    const { requestsTo } = renderApp('/templates');

    expect(await heading('Checklist templates')).toBeInTheDocument();
    expect(requestsTo('POST /auth/refresh')).toHaveLength(1);
  });

  it('offers to try again, and not a login, when the API cannot be reached', async () => {
    let isUp = false;
    renderApp('/clients', {
      'POST /auth/refresh': () =>
        isUp ? tokens() : Promise.reject(new TypeError('Failed to fetch')),
    });

    expect(await heading('Kinetic Shield cannot be reached')).toBeInTheDocument();
    isUp = true;
    await userEvent.click(screen.getByRole('button', { name: 'Try again' }));

    expect(await heading('Clients')).toBeInTheDocument();
  });
});

describe('login', () => {
  it.each([
    [401, 'That email and password do not match.'],
    [429, 'Too many attempts. Wait a minute, then try again.'],
    [500, 'Something went wrong. Try again in a moment.'],
  ])('explains a %i and lets the user try again', async (code, message) => {
    renderApp('/login', { ...signedOut, 'POST /auth/login': () => status(code) });

    await submitLogin();

    expect(await screen.findByText(message)).toBeInTheDocument();
    expect(screen.getByLabelText('Email')).toHaveValue('ada@example.com');
    expect(screen.getByRole('button', { name: 'Sign in' })).toBeEnabled();
  });

  it('skips the form for a user who is already signed in', async () => {
    renderApp('/login');

    expect(await heading('Clients')).toBeInTheDocument();
  });
});

describe('access token', () => {
  it('is never written to localStorage, sessionStorage, the page or a readable cookie', async () => {
    const setItem = vi.spyOn(Storage.prototype, 'setItem');
    renderApp('/clients', { ...signedOut, 'POST /auth/login': () => tokens('secret-token') });

    await submitLogin();
    await heading('Clients');

    expect(setItem).not.toHaveBeenCalled();
    expect(localStorage).toHaveLength(0);
    expect(sessionStorage).toHaveLength(0);
    expect(document.cookie).toBe('');
    expect(document.documentElement.outerHTML).not.toContain('secret-token');
  });

  it('is replaced one minute before it expires', async () => {
    vi.useFakeTimers();
    const { requestsTo } = renderApp('/clients');
    await act(() => vi.advanceTimersByTimeAsync(0));
    expect(requestsTo('POST /auth/refresh')).toHaveLength(1);

    await act(() => vi.advanceTimersByTimeAsync(13 * 60_000));
    expect(requestsTo('POST /auth/refresh')).toHaveLength(1);
    await act(() => vi.advanceTimersByTimeAsync(60_000));
    expect(requestsTo('POST /auth/refresh')).toHaveLength(2);
  });

  it('is replaced once when several requests get a 401 together, and each is sent again', async () => {
    let refreshes = 0;
    const { requestsTo } = renderApp('/templates', {
      'POST /auth/refresh': () => tokens(`token-${(++refreshes).toString()}`),
      'POST /clients': (request) =>
        request.headers.get('Authorization') === 'Bearer token-2'
          ? Response.json({}, { status: 201 })
          : status(401),
    });
    await heading('Checklist templates');
    const body = {
      businessName: 'Bean There Cafe',
      sector: 'Cafe' as const,
      contactName: 'Priya Shah',
      contactEmail: 'priya@example.com',
    };

    const results = await Promise.all([
      api.POST('/clients', { body }),
      api.POST('/clients', { body }),
    ]);

    expect(results.map(({ response }) => response.status)).toEqual([201, 201]);
    expect(requestsTo('POST /auth/refresh')).toHaveLength(2);
    expect(await requestsTo('POST /clients').at(-1)?.json()).toEqual(body);
  });
});

describe('ending a session', () => {
  it('goes to login when the refresh token stops working', async () => {
    let isValid = true;
    renderApp('/clients', { 'POST /auth/refresh': () => (isValid ? tokens() : status(401)) });
    await heading('Clients');

    isValid = false;
    await act(refreshSession);

    expect(await heading('Sign in')).toBeInTheDocument();
  });

  it('keeps the user signed in when a refresh fails for another reason', async () => {
    let isUp = true;
    renderApp('/clients', { 'POST /auth/refresh': () => (isUp ? tokens() : status(503)) });
    await heading('Clients');

    isUp = false;
    await act(refreshSession);

    expect(await heading('Clients')).toBeInTheDocument();
  });

  it('signs out, forgets what was loaded, and does not send the next user to the old page', async () => {
    const { queryClient, router, requestsTo } = renderApp('/templates', {
      'POST /auth/logout': () => status(204),
    });
    await heading('Checklist templates');
    queryClient.setQueryData(['clients'], ['Bean There Cafe']);

    await userEvent.click(screen.getByRole('button', { name: 'Sign out' }));

    expect(await heading('Sign in')).toBeInTheDocument();
    expect(requestsTo('POST /auth/logout')).toHaveLength(1);
    expect(queryClient.getQueryData(['clients'])).toBeUndefined();
    await waitFor(() => {
      expect(router.state.location.state).toBeNull();
    });
  });

  it('says so when signing out fails', async () => {
    renderApp('/clients', { 'POST /auth/logout': () => status(500) });

    await userEvent.click(await screen.findByRole('button', { name: 'Sign out' }));

    expect(await screen.findByText(/You are still signed in/)).toBeInTheDocument();
  });
});
