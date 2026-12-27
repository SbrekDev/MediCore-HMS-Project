import { describe, it, expect, beforeEach, afterEach } from 'vitest';
import { screen } from '@testing-library/react';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { routes } from '../routes';
import { sessionStore } from '../auth/session';
import { buildJwt } from './jwt';
import { renderWithProviders } from './renderWithProviders';

function signIn(role: 'Admin' | 'Professional') {
  const accessToken = buildJwt({ sub: 'u-1', role });
  sessionStore.set({
    accessToken,
    userId: 'u-1',
    email: `${role.toLowerCase()}@ceibos.demo`,
    roles: [role],
  });
}

function renderAt(path: string) {
  const router = createMemoryRouter(routes, { initialEntries: [path] });
  renderWithProviders(<RouterProvider router={router} />);
  return router;
}

describe('/agenda-catalog route guard', () => {
  beforeEach(() => {
    sessionStore.clear();
  });

  afterEach(() => {
    sessionStore.clear();
  });

  it('renders the agenda catalog page for an Admin session', async () => {
    signIn('Admin');

    renderAt('/agenda-catalog');

    expect(await screen.findByTestId('agendas-page')).toBeInTheDocument();
  });

  it('blocks a Professional session with the unauthorized alert', async () => {
    signIn('Professional');

    renderAt('/agenda-catalog');

    expect(await screen.findByRole('alert')).toHaveTextContent(/not authorized/i);
    expect(screen.queryByTestId('agendas-page')).not.toBeInTheDocument();
  });

  it('hides the Agenda catalog navigation link from a Professional session', async () => {
    signIn('Professional');

    renderAt('/agenda-catalog');

    expect(await screen.findByRole('link', { name: 'Today' })).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Agenda catalog' })).not.toBeInTheDocument();
  });

  it('offers the Agenda catalog navigation link to an Admin session', async () => {
    signIn('Admin');

    renderAt('/agenda-catalog');

    expect(await screen.findByRole('link', { name: 'Agenda catalog' })).toBeInTheDocument();
  });
});
