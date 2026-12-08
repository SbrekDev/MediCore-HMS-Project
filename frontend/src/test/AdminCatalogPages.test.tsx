import { describe, it, expect, vi, afterEach } from 'vitest';
import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { apiClient } from '../api/axios';
import { TechniciansPage } from '../features/technicians/pages/TechniciansPage';
import { AgendasPage } from '../features/agenda/pages/AgendasPage';
import { renderWithProviders } from './renderWithProviders';
import { sessionStore } from '../auth/session';

describe('admin catalog pages', () => {
  afterEach(() => {
    vi.restoreAllMocks();
    sessionStore.clear();
  });

  it('lists technicians and registers a new one', async () => {
    vi.spyOn(apiClient, 'get').mockImplementation((url: string) => {
      if (url === '/technicians') {
        return Promise.resolve({
          data: [
            {
              id: 't-1',
              firstName: 'Mariano',
              lastName: 'Roldán',
              registrationNumber: 'TEC-1001',
              isActive: true,
              services: [],
            },
          ],
        });
      }
      return Promise.reject(new Error(`Unexpected GET ${url}`));
    });
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { technicianId: 't-2' } });
    renderWithProviders(<TechniciansPage />);
    const user = userEvent.setup();

    expect(await screen.findByText('ROLDÁN, Mariano')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: /new technician/i }));
    await user.type(screen.getByLabelText('First name'), 'Florencia');
    await user.type(screen.getByLabelText('Last name'), 'Aguirre');
    await user.click(screen.getByRole('button', { name: /save technician/i }));

    await waitFor(() => expect(post).toHaveBeenCalledTimes(1));
    expect(post).toHaveBeenCalledWith(
      '/technicians',
      expect.objectContaining({ firstName: 'Florencia', lastName: 'Aguirre' })
    );
  });

  it('lists agendas and creates a catalog agenda', async () => {
    vi.spyOn(apiClient, 'get').mockImplementation((url: string) => {
      if (url === '/agendas') {
        return Promise.resolve({
          data: {
            agendas: [
              {
                id: 'a-1',
                name: 'Consultas ambulatorias',
                description: null,
                isActive: true,
                serviceCount: 0,
              },
            ],
          },
        });
      }
      if (url.startsWith('/agendas/')) {
        if (url.endsWith('/services')) return Promise.resolve({ data: { services: [] } });
        if (url.endsWith('/performers')) {
          return Promise.resolve({ data: { professionals: [], technicians: [] } });
        }
        return Promise.resolve({
          data: {
            id: 'a-2',
            name: 'Prequirúrgicos',
            description: null,
            isActive: true,
            maxSobreturnosPerDay: 2,
            bookingNotes: null,
            blocks: [],
            exceptions: [],
          },
        });
      }
      if (url === '/professionals') return Promise.resolve({ data: [] });
      if (url === '/technicians') return Promise.resolve({ data: [] });
      return Promise.reject(new Error(`Unexpected GET ${url}`));
    });
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { agendaId: 'a-2' } });
    renderWithProviders(<AgendasPage />);
    const user = userEvent.setup();

    expect(await screen.findByText('Consultas ambulatorias')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: /new agenda/i }));
    await user.type(screen.getByLabelText('Name'), 'Prequirúrgicos');
    await user.click(screen.getByRole('button', { name: /create agenda/i }));

    await waitFor(() => expect(post).toHaveBeenCalledTimes(1));
    expect(post).toHaveBeenCalledWith(
      '/agendas',
      expect.objectContaining({ name: 'Prequirúrgicos' })
    );
  });
});
