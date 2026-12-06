import { describe, it, expect, vi, afterEach } from 'vitest';
import { screen } from '@testing-library/react';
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
    rules: [],
    ...overrides,
  };
}

function mockGet(agenda: () => AgendaDto) {
  return vi.spyOn(apiClient, 'get').mockImplementation((url: string) => {
    if (url === '/professionals') return Promise.resolve({ data: professionals });
    if (url === '/professionals/prof-1/agenda') return Promise.resolve({ data: agenda() });
    if (url === '/insurers') {
      return Promise.resolve({ data: [{ id: 'ins-1', name: 'Swiss Medical', type: 'ObraSocial' }] });
    }
    return Promise.reject(new Error(`Unexpected GET ${url}`));
  });
}

async function openAgenda(): Promise<void> {
  renderWithProviders(<AgendaPage />);
  const user = userEvent.setup();
  await screen.findByRole('option', { name: /laura gómez/i });
  await user.selectOptions(screen.getByLabelText(/professional/i), 'prof-1');
}

describe('Agenda toast feedback', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('shows a success toast after the agenda save succeeds', async () => {
    mockGet(() => agendaFixture());
    vi.spyOn(apiClient, 'put').mockResolvedValue({ data: undefined });

    await openAgenda();
    await userEvent.setup().click(screen.getByRole('button', { name: /save agenda/i }));

    expect(await screen.findByText('Agenda saved')).toBeInTheDocument();
  });

  it('shows an error toast after the agenda save fails', async () => {
    mockGet(() => agendaFixture());
    vi.spyOn(apiClient, 'put').mockRejectedValue({
      response: { status: 400, data: { code: 'Agenda.Error', message: 'Bad' } },
    });

    await openAgenda();
    await userEvent.setup().click(screen.getByRole('button', { name: /save agenda/i }));

    expect(await screen.findByText('Unable to save the agenda')).toBeInTheDocument();
  });

  it('shows a confirmation toast when a rule is added', async () => {
    mockGet(() => agendaFixture());
    vi.spyOn(apiClient, 'put').mockResolvedValue({ data: undefined });

    await openAgenda();
    await userEvent.setup().click(screen.getByRole('button', { name: /add rule/i }));

    expect(await screen.findByText('Rule added')).toBeInTheDocument();
  });

  it('labels an availability block by its weekday instead of a day counter', async () => {
    mockGet(() => agendaFixture());

    await openAgenda();

    const dayLabel = await screen.findByLabelText('Monday');
    expect(dayLabel).toBeInTheDocument();
    expect(dayLabel.tagName).toBe('SELECT');
    expect(screen.queryByText('Day 1')).not.toBeInTheDocument();
  });
});
