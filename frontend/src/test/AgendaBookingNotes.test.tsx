import { describe, it, expect, vi, afterEach } from 'vitest';
import { fireEvent, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { apiClient } from '../api/axios';
import { AgendaPage } from '../features/agenda/pages/AgendaPage';
import { renderWithProviders } from './renderWithProviders';
import type { ProfessionalDto } from '../features/professionals/types';
import type { AgendaDto } from '../features/agenda/types';

const professionals: ProfessionalDto[] = [
  {
    id: 'prof-1',
    firstName: 'Laura',
    lastName: 'Gómez',
    nationalLicenseMN: 'MN-12345',
    provincialLicenses: [],
  },
];

function agendaFixture(overrides: Partial<AgendaDto> = {}): AgendaDto {
  return {
    professionalId: 'prof-1',
    maxSobreturnosPerDay: 2,
    blocks: [{ dayOfWeek: 'Monday', start: '08:00', end: '12:00' }],
    exceptions: [],
    bookingNotes: null,
    ...overrides,
  };
}

function mockGet(agenda: () => AgendaDto) {
  return vi.spyOn(apiClient, 'get').mockImplementation((url: string) => {
    if (url === '/professionals') return Promise.resolve({ data: professionals });
    if (url === '/professionals/prof-1/agenda') return Promise.resolve({ data: agenda() });
    return Promise.reject(new Error(`Unexpected GET ${url}`));
  });
}

async function openAgenda(): Promise<void> {
  renderWithProviders(<AgendaPage />);
  const user = userEvent.setup();
  await screen.findByRole('option', { name: /laura gómez/i });
  await user.selectOptions(screen.getByLabelText(/professional/i), 'prof-1');
}

describe('Agenda booking notes (observaciones)', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('shows the saved notes between the weekly calendar and the exceptions', async () => {
    mockGet(() => agendaFixture({ bookingNotes: 'Solo 3 pacientes de Swiss Medical por día' }));

    await openAgenda();

    const notes = await screen.findByLabelText(/observaciones/i);
    expect(notes).toHaveValue('Solo 3 pacientes de Swiss Medical por día');

    const calendar = screen.getByText('Weekly availability');
    const exceptions = screen.getByText('Date exceptions');
    expect(
      calendar.compareDocumentPosition(notes) & Node.DOCUMENT_POSITION_FOLLOWING,
    ).toBeTruthy();
    expect(
      notes.compareDocumentPosition(exceptions) & Node.DOCUMENT_POSITION_FOLLOWING,
    ).toBeTruthy();
  });

  it('sends the edited notes with the agenda save', async () => {
    mockGet(() => agendaFixture({ bookingNotes: null }));
    const put = vi.spyOn(apiClient, 'put').mockResolvedValue({ data: undefined });

    await openAgenda();

    fireEvent.change(await screen.findByLabelText(/observaciones/i), {
      target: { value: 'Solo 3 pacientes de Swiss Medical por día' },
    });
    fireEvent.click(screen.getByRole('button', { name: /save agenda/i }));

    await waitFor(() => expect(put).toHaveBeenCalled());
    expect(put).toHaveBeenCalledWith(
      '/professionals/prof-1/agenda',
      expect.objectContaining({ bookingNotes: 'Solo 3 pacientes de Swiss Medical por día' }),
    );
  });

  it('sends null when the notes are left empty', async () => {
    mockGet(() => agendaFixture({ bookingNotes: 'Old note' }));
    const put = vi.spyOn(apiClient, 'put').mockResolvedValue({ data: undefined });

    await openAgenda();

    fireEvent.change(await screen.findByLabelText(/observaciones/i), { target: { value: '   ' } });
    fireEvent.click(screen.getByRole('button', { name: /save agenda/i }));

    await waitFor(() => expect(put).toHaveBeenCalled());
    expect(put).toHaveBeenCalledWith(
      '/professionals/prof-1/agenda',
      expect.objectContaining({ bookingNotes: null }),
    );
  });
});
