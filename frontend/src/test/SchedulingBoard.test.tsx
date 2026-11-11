import { describe, it, expect, vi, afterEach } from 'vitest';
import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { apiClient } from '../api/axios';
import { SchedulingPage } from '../features/scheduling/pages/SchedulingPage';
import { renderWithProviders } from './renderWithProviders';
import type { PatientDto } from '../features/patients/types';
import type { ProfessionalDto, SpecialtyDto } from '../features/professionals/types';
import type {
  AppointmentListItemDto,
  AvailabilityResponse,
} from '../features/booking/types';
import type { AgendaDto } from '../features/agenda/types';

const professional: ProfessionalDto = {
  id: 'prof-1',
  firstName: 'Laura',
  lastName: 'Gómez',
  nationalLicenseMN: 'MN-12345',
  provincialLicenses: [],
};

const professionalTwo: ProfessionalDto = {
  id: 'prof-2',
  firstName: 'Martín',
  lastName: 'Ruiz',
  nationalLicenseMN: 'MN-67890',
  provincialLicenses: [],
};

const patient: PatientDto = {
  id: 'pat-1',
  documentType: 'DNI',
  documentNumber: '30111222',
  firstName: 'Juan',
  lastName: 'Perez',
  birthDate: '1985-06-15',
  contact: { mobilePhone: '1112223333' },
  address: {
    street: 'Av Siempre Viva',
    number: '742',
    city: 'Springfield',
    province: 'BA',
    postalCode: '1000',
  },
  consentPending: false,
};

const specialtyCardio: SpecialtyDto = {
  id: 'spec-1',
  code: 'CARD',
  name: 'Cardiology',
  defaultDurationMinutes: 30,
  isActive: true,
};

const specialtyPedia: SpecialtyDto = {
  id: 'spec-2',
  code: 'PED',
  name: 'Pediatrics',
  defaultDurationMinutes: 30,
  isActive: true,
};

function todayLocalString(): string {
  const now = new Date();
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;
}

function agendaFixture(professionalId: string): AgendaDto {
  return {
    professionalId,
    maxSobreturnosPerDay: 2,
    blocks: [],
    exceptions: [],
  };
}

function availabilityFixture(
  date: string = todayLocalString(),
  windows: AvailabilityResponse['windows'] = [{ start: '08:00:00', end: '12:00:00' }]
): AvailabilityResponse {
  return {
    professionalId: professional.id,
    date,
    windows,
    maxSobreturnosPerDay: 2,
  };
}

function appointmentFixture(
  overrides: Partial<AppointmentListItemDto> = {}
): AppointmentListItemDto {
  return {
    id: 'appt-1',
    patientId: patient.id,
    patientName: `${patient.firstName} ${patient.lastName}`,
    professionalId: professional.id,
    specialtyId: specialtyCardio.id,
    start: `${todayLocalString()}T09:00:00-03:00`,
    durationMinutes: 30,
    status: 'Confirmed',
    isSobreturno: false,
    isLateCancellation: false,
    ...overrides,
  };
}

function mockGetApis(overrides: {
  professionals?: ProfessionalDto[];
  specialties?: SpecialtyDto[];
  patients?: PatientDto[];
  availability?: AvailabilityResponse;
  agenda?: AgendaDto;
  appointments?: AppointmentListItemDto[];
} = {}) {
  const professionals = overrides.professionals ?? [professional];
  const specialties = overrides.specialties ?? [specialtyCardio, specialtyPedia];
  const patients = overrides.patients ?? [patient];
  const availability = overrides.availability ?? availabilityFixture();
  const agenda = overrides.agenda ?? agendaFixture(professional.id);
  const appointments = overrides.appointments ?? [];

  return vi.spyOn(apiClient, 'get').mockImplementation((url: string, config?: unknown) => {
    const params = (config as { params?: Record<string, unknown> } | undefined)?.params;
    if (url === '/professionals') {
      return Promise.resolve({ data: professionals });
    }
    if (url === '/specialties') {
      return Promise.resolve({ data: specialties });
    }
    if (url === '/patients') {
      const search = params?.search;
      if (typeof search === 'string' && search.trim().length > 0) {
        const query = search.toLowerCase();
        const matched = patients.filter((p) =>
          `${p.firstName} ${p.lastName}`.toLowerCase().includes(query) ||
          p.documentNumber.includes(query)
        );
        return Promise.resolve({ data: matched });
      }
      return Promise.resolve({ data: patients });
    }
    if (url === `/professionals/${professional.id}/agenda`) {
      return Promise.resolve({ data: agenda });
    }
    if (url === `/professionals/${professional.id}/availability`) {
      return Promise.resolve({ data: availability });
    }
    if (url === '/appointments') {
      return Promise.resolve({ data: appointments });
    }
    return Promise.reject(new Error(`Unexpected GET ${url}`));
  });
}

async function selectSpecialty(user: ReturnType<typeof userEvent.setup>): Promise<void> {
  await screen.findByRole('option', { name: /cardiology/i });
  await user.selectOptions(screen.getByLabelText('Specialty'), specialtyCardio.id);
}

async function selectProfessional(user: ReturnType<typeof userEvent.setup>): Promise<void> {
  await waitFor(() =>
    expect(screen.getByText(`${professional.lastName.toUpperCase()}, ${professional.firstName}`)).toBeInTheDocument()
  );
  await user.click(screen.getByText(`${professional.lastName.toUpperCase()}, ${professional.firstName}`));
}

async function searchAndSelectPatient(user: ReturnType<typeof userEvent.setup>): Promise<void> {
  await user.type(screen.getByLabelText('Patient'), patient.documentNumber);
  const result = await screen.findByText(
    (_content, element) =>
      element?.textContent === `${patient.documentType} ${patient.documentNumber}`
  );
  await user.click(result);
}

describe('SchedulingBoard', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('loads specialties and professionals and shows every professional regardless of specialty', async () => {
    mockGetApis({ professionals: [professional, professionalTwo] });
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await screen.findByRole('option', { name: /cardiology/i });
    expect(screen.getByRole('option', { name: /pediatrics/i })).toBeInTheDocument();

    await selectSpecialty(user);

    expect(screen.getByText(`${professional.lastName.toUpperCase()}, ${professional.firstName}`)).toBeInTheDocument();
    expect(screen.getByText(`${professionalTwo.lastName.toUpperCase()}, ${professionalTwo.firstName}`)).toBeInTheDocument();
  });

  it('renders the day agenda with a schedule action on a free slot and the patient name with a shared status label on an occupied slot', async () => {
    mockGetApis({ appointments: [appointmentFixture()] });
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectSpecialty(user);
    await selectProfessional(user);

    const patientName = `${patient.firstName} ${patient.lastName}`;
    expect(await screen.findByText(patientName)).toBeInTheDocument();
    expect(screen.getByText('Confirmed')).toBeInTheDocument();
    expect(screen.getAllByRole('button', { name: 'Schedule' }).length).toBeGreaterThan(0);
  });

  it('keeps the save action disabled with a visible reason until both patient and slot are chosen', async () => {
    mockGetApis();
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectSpecialty(user);
    await selectProfessional(user);

    const saveButton = screen.getByRole('button', { name: /save appointment/i });
    expect(saveButton).toBeDisabled();
    expect(screen.getByText('Select a patient')).toBeInTheDocument();

    await searchAndSelectPatient(user);
    expect(saveButton).toBeDisabled();
    expect(screen.getByText('Select a time slot')).toBeInTheDocument();

    await user.click(screen.getAllByRole('button', { name: 'Schedule' })[0]);
    expect(saveButton).toBeEnabled();
    expect(screen.getByText('Ready to book')).toBeInTheDocument();
  });

  it('posts the booking contract with the sobreturno flag and clears the selected slot on success', async () => {
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { id: 'appt-new' } });
    mockGetApis();
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectSpecialty(user);
    await selectProfessional(user);
    await searchAndSelectPatient(user);

    const slotButton = screen.getAllByRole('button', { name: 'Schedule' })[0];
    await user.click(slotButton);
    expect(await screen.findByRole('button', { name: 'Selected' })).toBeInTheDocument();

    await user.click(screen.getByLabelText('Sobreturno'));
    await user.click(screen.getByRole('button', { name: /save appointment/i }));

    await waitFor(() => expect(post).toHaveBeenCalledTimes(1));
    const [url, body] = post.mock.calls[0];
    expect(url).toBe('/appointments');
    expect(body).toMatchObject({
      patientId: patient.id,
      professionalId: professional.id,
      specialtyId: specialtyCardio.id,
      isSobreturno: true,
    });
    expect((body as { start: string }).start).toMatch(
      /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}[+-]\d{2}:\d{2}$/
    );

    await waitFor(() =>
      expect(screen.queryByRole('button', { name: 'Selected' })).not.toBeInTheDocument()
    );
    expect(screen.getAllByRole('button', { name: 'Schedule' }).length).toBeGreaterThan(0);
  });

  it('surfaces the server message in an alert when booking fails', async () => {
    vi.spyOn(apiClient, 'post').mockRejectedValue({
      response: {
        status: 409,
        data: {
          code: 'Appointment.ProfessionalOverlap',
          message: 'The professional already has an appointment overlapping the requested time range.',
        },
      },
    });
    mockGetApis();
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectSpecialty(user);
    await selectProfessional(user);
    await searchAndSelectPatient(user);
    await user.click(screen.getAllByRole('button', { name: 'Schedule' })[0]);
    await user.click(screen.getByRole('button', { name: /save appointment/i }));

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent(/already has an appointment/i);
  });

  it('keeps the typed query visible and explains broadening when patient search returns no matches', async () => {
    mockGetApis();
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    const input = screen.getByLabelText('Patient');
    await user.type(input, 'zzz');

    await waitFor(() =>
      expect(screen.getByText(/no patients found for/i)).toBeInTheDocument()
    );
    expect(screen.getByText(/try a shorter or different term/i)).toBeInTheDocument();
    expect(input).toHaveValue('zzz');
  });
});
