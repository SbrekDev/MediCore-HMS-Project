import { describe, it, expect, beforeEach, afterEach } from 'vitest';
import { cleanup, screen, within } from '@testing-library/react';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { routes } from '../routes';
import { sessionStore } from '../auth/session';
import { buildJwt } from './jwt';
import { renderWithProviders } from './renderWithProviders';

type Role = 'Admin' | 'Receptionist' | 'Professional' | 'Technician';

function signIn(role: Role, professionalId?: string): void {
  const payload: Record<string, unknown> = { sub: 'u-1', role };
  if (professionalId) payload.professional_id = professionalId;
  sessionStore.set({
    accessToken: buildJwt(payload),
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

function navLinks(): HTMLAnchorElement[] {
  return within(screen.getByRole('navigation', { name: 'Main' })).queryAllByRole(
    'link'
  ) as HTMLAnchorElement[];
}

function navHrefs(): string[] {
  return navLinks().map((a) => a.getAttribute('href') ?? '');
}

function navLabels(): string[] {
  return navLinks().map((a) => a.textContent?.trim() ?? '');
}

function navTitles(): string[] {
  return navLinks().map((a) => a.title);
}

describe('shell navigation matrix', () => {
  beforeEach(() => sessionStore.clear());
  afterEach(() => sessionStore.clear());

  it.each<[string, Role, string | undefined, string[], string[]]>([
    [
      'Admin',
      'Admin',
      undefined,
      ['/today', '/patients', '/studies', '/booking', '/agenda-catalog', '/technicians', '/professionals'],
      ['Today', 'Patients', 'Studies', 'Scheduling', 'Agenda catalog', 'Technicians', 'Professionals'],
    ],
    [
      'Receptionist',
      'Receptionist',
      undefined,
      ['/today', '/patients', '/booking'],
      ['Today', 'Patients', 'Scheduling'],
    ],
    ['Professional without a claim', 'Professional', undefined, ['/today', '/studies'], ['Today', 'Studies']],
    [
      'Professional with a claim',
      'Professional',
      'p-1',
      ['/today', '/studies', '/my-appointments'],
      ['Today', 'Studies', 'My appointments'],
    ],
    [
      'Technician',
      'Technician',
      undefined,
      ['/studies'],
      ['Studies'],
    ],
  ])(
    'offers %s exactly the links their routes allow',
    (_, role, claim, expectedHrefs, expectedLabels) => {
      signIn(role, claim);
      renderAt('/agenda-catalog');

      expect(navHrefs()).toEqual(expectedHrefs);
      expect(navLabels()).toEqual(expectedLabels);
      expect(navTitles()).toEqual(expectedLabels);
    }
  );

  it('hides the Professionals link from a Receptionist but shows Agenda to an Admin', () => {
    signIn('Receptionist');
    renderAt('/patients');
    expect(navHrefs()).not.toContain('/agenda-catalog');
    expect(navHrefs()).not.toContain('/technicians');
    cleanup();

    signIn('Admin');
    renderAt('/patients');
    expect(navHrefs()).toEqual(expect.arrayContaining(['/agenda-catalog', '/technicians', '/professionals']));
  });
});
