import { describe, it, expect, beforeEach, afterEach } from 'vitest';
import { render, screen, act } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { routes } from '../routes';
import { sessionStore } from '../auth/session';
import { buildJwt } from './jwt';
import { ThemeProvider } from '../theme/ThemeContext';
import { LanguageProvider } from '../i18n/LanguageContext';

function signIn() {
  const accessToken = buildJwt({ sub: 'u-1', role: 'Receptionist' });
  sessionStore.set({
    accessToken,
    userId: 'u-1',
    email: 'receptionist@ceibos.demo',
    roles: ['Receptionist'],
  });
}

function renderAt(path: string) {
  const router = createMemoryRouter(routes, { initialEntries: [path] });
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  render(
    <ThemeProvider>
      <LanguageProvider>
        <QueryClientProvider client={queryClient}>
          <RouterProvider router={router} />
        </QueryClientProvider>
      </LanguageProvider>
    </ThemeProvider>
  );
  return router;
}

describe('Theme and language switches', () => {
  beforeEach(() => {
    localStorage.clear();
    document.documentElement.classList.remove('dark');
    sessionStore.clear();
  });

  afterEach(() => {
    act(() => sessionStore.clear());
  });

  it('toggles the dark theme class when clicking the theme switch', async () => {
    signIn();
    renderAt('/patients');
    const user = userEvent.setup();

    expect(document.documentElement.classList.contains('dark')).toBe(false);

    await user.click(screen.getByRole('switch', { name: /light/i }));
    expect(document.documentElement.classList.contains('dark')).toBe(true);
    expect(localStorage.getItem('medicore.theme')).toBe('dark');

    await user.click(screen.getByRole('switch', { name: /dark/i }));
    expect(document.documentElement.classList.contains('dark')).toBe(false);
  });

  it('switches the UI language to Spanish when clicking the language switch', async () => {
    signIn();
    renderAt('/patients');
    const user = userEvent.setup();

    // Default English nav label.
    expect(screen.getByRole('link', { name: 'Patients' })).toBeInTheDocument();

    await user.click(screen.getByRole('switch', { name: /language/i }));

    expect(screen.getByRole('link', { name: 'Pacientes' })).toBeInTheDocument();
    expect(localStorage.getItem('medicore.lang')).toBe('es');
  });
});
