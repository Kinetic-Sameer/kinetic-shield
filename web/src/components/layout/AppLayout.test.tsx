import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { createMemoryRouter } from 'react-router';
import { RouterProvider } from 'react-router/dom';
import { describe, expect, it } from 'vitest';
import { routes } from '@/routes';

function renderApp(path: string) {
  render(<RouterProvider router={createMemoryRouter(routes, { initialEntries: [path] })} />);
}

describe('AppLayout', () => {
  it('renders the nav around the page and marks the current link', async () => {
    renderApp('/clients');

    expect(await screen.findByRole('heading', { level: 1, name: 'Clients' })).toBeInTheDocument();
    const nav = screen.getByRole('navigation', { name: 'Main' });
    expect(within(nav).getByRole('link', { name: 'Clients' })).toHaveAttribute(
      'aria-current',
      'page',
    );
    expect(within(nav).getByRole('link', { name: 'Templates' })).not.toHaveAttribute(
      'aria-current',
    );
  });

  it('keeps the nav when moving to another page', async () => {
    renderApp('/clients');

    await userEvent.click(screen.getByRole('link', { name: 'Templates' }));

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Checklist templates' }),
    ).toBeInTheDocument();
    expect(screen.getByRole('navigation', { name: 'Main' })).toBeInTheDocument();
    expect(document.title).toBe('Checklist templates · Kinetic Shield');
  });

  it('closes the mobile menu after choosing a page', async () => {
    renderApp('/clients');

    await userEvent.click(screen.getByRole('button', { name: 'Open menu' }));
    const menu = await screen.findByRole('dialog', { name: 'Kinetic Shield' });
    await userEvent.click(within(menu).getByRole('link', { name: 'Templates' }));

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Checklist templates' }),
    ).toBeInTheDocument();
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });

  it('sends the home page to clients', async () => {
    renderApp('/');

    expect(await screen.findByRole('heading', { level: 1, name: 'Clients' })).toBeInTheDocument();
  });

  it('shows a not found page inside the layout for an unknown address', async () => {
    renderApp('/no-such-page');

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Page not found' }),
    ).toBeInTheDocument();
    expect(screen.getByRole('navigation', { name: 'Main' })).toBeInTheDocument();
  });
});
