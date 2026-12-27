import { describe, it, expect, vi, afterEach } from 'vitest';
import { act, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { apiClient } from '../api/axios';
import { SchedulingPage } from '../features/scheduling/pages/SchedulingPage';
import { renderWithProviders } from './renderWithProviders';
import type { PatientDto } from '../features/patients/types';
import type { SpecialtyDto } from '../features/professionals/types';
import type { AppointmentListItemDto } from '../features/booking/types';
import {
  type AgendaAvailabilityResponse,
  type AgendaPerformersResponse,
  type CatalogAgendaDetailDto,
  type CatalogAgendaDto,
} from '../features/agenda/types';
import { sessionStore } from '../auth/session';

const agenda: CatalogAgendaDto = {
  id: 'ag-1',
  name: 'Consultas ambulatorias',
  description: null,
  isActive: true,
  serviceCount: 0,
};

const agendaDetail: CatalogAgendaDetailDto = {
  id: 'ag-1',
  name: 'Consultas ambulatorias',
  description: null,
  isActive: true,
  maxSobreturnosPerDay: 2,
  bookingNotes: null,
  exceptions: [],
};

const performers: AgendaPerformersResponse = {
  professionals: [
    {
      id: 'prof-1',
      firstName: 'Laura',
      lastName: 'Gómez',
      nationalLicenseMN: 'MN-12345',
      specialties: [{ id: 'spec-1', name: 'Cardiology', code: 'CARD', isPrimary: true }],
      serviceIds: [],
      blocks: [],
    },
    {
      id: 'prof-2',
      firstName: 'Martín',
      lastName: 'Ruiz',
      nationalLicenseMN: 'MN-67890',
      specialties: [{ id: 'spec-2', name: 'Pediatrics', code: 'PED', isPrimary: true }],
      serviceIds: [],
      blocks: [],
    },
  ],
  technicians: [],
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

function availabilityFixture(
  date: string = todayLocalString(),
  windows: AgendaAvailabilityResponse['windows'] = [{ start: '08:00:00', end: '12:00:00' }]
): AgendaAvailabilityResponse {
  return {
    agendaId: agenda.id,
    date,
    windows,
    maxSobreturnosPerDay: 2,
    bookingNotes: null,
  };
}

function appointmentFixture(
  overrides: Partial<AppointmentListItemDto> = {}
): AppointmentListItemDto {
  return {
    id: 'appt-1',
    patientId: patient.id,
    patientName: `${patient.firstName} ${patient.lastName}`,
    professionalId: 'prof-1',
    specialtyId: specialtyCardio.id,
    agendaId: agenda.id,
    technicianId: null,
    serviceId: null,
    professionalName: 'Laura Gómez',
    technicianName: null,
    start: `${todayLocalString()}T09:00:00-03:00`,
    durationMinutes: 30,
    status: 'Confirmed',
    isSobreturno: false,
    isLateCancellation: false,
    ...overrides,
  };
}

function mockPostForCancelReschedule(overrides: {
  cancelResponse?: { id: string; status: string; isLateCancellation: boolean };
  rescheduleResponse?: { id: string; start: string };
  cancelError?: unknown;
  rescheduleError?: unknown;
} = {}) {
  return vi.spyOn(apiClient, 'post').mockImplementation((url: string) => {
    if (url === '/appointments/appt-1/cancel') {
      if (overrides.cancelError) {
        return Promise.reject(overrides.cancelError);
      }
      return Promise.resolve({
        data:
          overrides.cancelResponse ?? {
            id: 'appt-1',
            status: 'Cancelled',
            isLateCancellation: false,
          },
      });
    }
    if (url === '/appointments/appt-1/reschedule') {
      if (overrides.rescheduleError) {
        return Promise.reject(overrides.rescheduleError);
      }
      return Promise.resolve({
        data: overrides.rescheduleResponse ?? { id: 'appt-1', start: '2026-01-01T08:00:00-03:00' },
      });
    }
    return Promise.reject(new Error(`Unexpected POST ${url}`));
  });
}

function mockGetApis(overrides: {
  agendas?: CatalogAgendaDto[];
  agendaDetail?: CatalogAgendaDetailDto;
  services?: { id: string; name: string; resourceName: string | null; defaultDurationMinutes: number; isActive: boolean }[];
  performers?: AgendaPerformersResponse;
  specialties?: SpecialtyDto[];
  patients?: PatientDto[];
  insurers?: { id: string; name: string; type: string }[];
  availability?: AgendaAvailabilityResponse;
  appointments?: AppointmentListItemDto[];
} = {}) {
  const agendas = overrides.agendas ?? [agenda];
  const agendaId = agendas[0]?.id ?? agenda.id;
  const detail = overrides.agendaDetail ?? agendaDetail;
  const services = overrides.services ?? [];
  const performersValue = overrides.performers ?? performers;
  const specialties = overrides.specialties ?? [specialtyCardio, specialtyPedia];
  const patients = overrides.patients ?? [patient];
  const insurers = overrides.insurers ?? [{ id: 'ins-1', name: 'Swiss Medical', type: 'ObraSocial' }];
  const availability = overrides.availability ?? availabilityFixture();
  const appointments = overrides.appointments ?? [];

  return vi.spyOn(apiClient, 'get').mockImplementation((url: string, config?: unknown) => {
    const params = (config as { params?: Record<string, unknown> } | undefined)?.params;
    if (url === '/agendas') {
      return Promise.resolve({ data: { agendas } });
    }
    if (url === `/agendas/${agendaId}/services`) {
      return Promise.resolve({ data: { services } });
    }
    if (url === `/agendas/${agendaId}/performers`) {
      return Promise.resolve({ data: performersValue });
    }
    if (url === `/agendas/${agendaId}/availability`) {
      return Promise.resolve({ data: availability });
    }
    if (url === `/agendas/${agendaId}`) {
      return Promise.resolve({ data: detail });
    }
    if (url === '/specialties') {
      return Promise.resolve({ data: specialties });
    }
    if (url === '/insurers') {
      return Promise.resolve({ data: insurers });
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
    if (url === '/appointments') {
      return Promise.resolve({ data: appointments });
    }
    return Promise.reject(new Error(`Unexpected GET ${url}`));
  });
}

async function selectAgenda(user: ReturnType<typeof userEvent.setup>): Promise<void> {
  await screen.findByRole('option', { name: /consultas ambulatorias/i });
  await user.selectOptions(screen.getByLabelText('Agenda'), agenda.id);
}

async function selectProfessional(user: ReturnType<typeof userEvent.setup>): Promise<void> {
  await waitFor(() =>
    expect(screen.getByText('GÓMEZ, Laura')).toBeInTheDocument()
  );
  await user.click(screen.getByText('GÓMEZ, Laura'));
}

async function selectSpecialty(user: ReturnType<typeof userEvent.setup>): Promise<void> {
  await screen.findByRole('option', { name: /cardiology/i });
  await user.selectOptions(screen.getByLabelText('Specialty'), specialtyCardio.id);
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
    act(() => sessionStore.clear());
  });

  it('starts by asking for an agenda and shows specialty pills on doctor rows', async () => {
    mockGetApis();
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    expect(screen.getByText('Select an agenda', { selector: 'span' })).toBeInTheDocument();

    await selectAgenda(user);

    await selectProfessional(user);
    // Specialty pills from the performer list.
    expect(await screen.findByText('Cardiology')).toBeInTheDocument();
    expect(screen.getByText('Pediatrics')).toBeInTheDocument();
    expect(screen.getByText('GÓMEZ, Laura')).toBeInTheDocument();
    expect(screen.getByText('RUIZ, Martín')).toBeInTheDocument();
  });

  it('shows the agenda observaciones so the booking agent can read them', async () => {
    mockGetApis({
      agendaDetail: {
        ...agendaDetail,
        bookingNotes: 'Solo 3 pacientes de Swiss Medical por día',
      },
    });
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectAgenda(user);

    await selectProfessional(user);
    expect(
      await screen.findByText('Solo 3 pacientes de Swiss Medical por día')
    ).toBeInTheDocument();
  });

  it('renders the day agenda with a schedule action on a free slot and the patient name with a shared status label on an occupied slot', async () => {
    mockGetApis({ appointments: [appointmentFixture()] });
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectAgenda(user);

    await selectProfessional(user);
    const patientName = `${patient.firstName} ${patient.lastName}`;
    expect(await screen.findByText(patientName)).toBeInTheDocument();
    expect(
      screen.getByRole('combobox', { name: 'Change appointment status' })
    ).toHaveValue('Confirmed');
    expect(screen.getByText('Dr. Laura Gómez')).toBeInTheDocument();
    expect(screen.getAllByRole('button', { name: 'Schedule' }).length).toBeGreaterThan(0);
  });

  it('keeps the save action disabled with a visible reason until every required input is chosen', async () => {
    mockGetApis();
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    const saveButton = screen.getByRole('button', { name: /save appointment/i });
    expect(saveButton).toBeDisabled();
    expect(screen.getByText('Select an agenda', { selector: 'span' })).toBeInTheDocument();

    await selectAgenda(user);
    expect(saveButton).toBeDisabled();
    expect(screen.getByText('Select a professional or technician')).toBeInTheDocument();

    await selectProfessional(user);
    expect(saveButton).toBeDisabled();
    expect(screen.getByText('Select a specialty', { selector: 'span' })).toBeInTheDocument();

    await selectSpecialty(user);
    expect(saveButton).toBeDisabled();
    expect(screen.getByText('Select a patient')).toBeInTheDocument();

    await searchAndSelectPatient(user);
    expect(saveButton).toBeDisabled();
    expect(screen.getByText('Select a time slot')).toBeInTheDocument();

    await user.click(screen.getAllByRole('button', { name: 'Schedule' })[0]);
    expect(saveButton).toBeEnabled();
    expect(screen.getByText('Ready to book')).toBeInTheDocument();
  });

  it('posts the agenda-scoped booking contract with the sobreturno flag and clears the selected slot on success', async () => {
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { id: 'appt-new' } });
    mockGetApis();
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectAgenda(user);
    await selectProfessional(user);
    await selectSpecialty(user);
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
      agendaId: agenda.id,
      professionalId: 'prof-1',
      technicianId: null,
      serviceId: null,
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

  it('shows the insurer and observations of a booked appointment in the day agenda', async () => {
    mockGetApis({
      appointments: [
        appointmentFixture({
          insurerName: 'OSDE',
          observations: 'patient mentioned a wheelchair',
        }),
      ],
    });
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectAgenda(user);
    await selectProfessional(user);

    expect(await screen.findByText('OSDE')).toBeInTheDocument();
    expect(screen.getByText('patient mentioned a wheelchair')).toBeInTheDocument();
  });

  it('posts the observations note with the booking request', async () => {
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { id: 'appt-new' } });
    mockGetApis();
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectAgenda(user);
    await selectProfessional(user);
    await selectSpecialty(user);
    await searchAndSelectPatient(user);

    await user.type(
      screen.getByLabelText('Observations'),
      'patient mentioned a wheelchair'
    );

    const slotButton = screen.getAllByRole('button', { name: 'Schedule' })[0];
    await user.click(slotButton);
    await user.click(screen.getByRole('button', { name: /save appointment/i }));

    await waitFor(() => expect(post).toHaveBeenCalledTimes(1));
    const [, body] = post.mock.calls[0];
    expect(body).toMatchObject({ observations: 'patient mentioned a wheelchair' });
  });

  it('shows Particular in the insurer column when a booking has no insurer', async () => {
    mockGetApis({ appointments: [appointmentFixture()] });
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectAgenda(user);
    await selectProfessional(user);

    expect(await screen.findByText('Particular')).toBeInTheDocument();
  });

  it('frees the slot of a cancelled appointment so it can be re-booked', async () => {
    mockGetApis({
      appointments: [
        appointmentFixture({
          id: 'appt-cancelled',
          patientName: 'Paciente Cancelado',
          status: 'Cancelled',
        }),
      ],
    });
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectAgenda(user);
    await selectProfessional(user);

    expect(screen.queryByText('Paciente Cancelado')).not.toBeInTheDocument();
    // 08:00–12:00 at 30 minutes is 8 free slots; the cancelled turn must not block any.
    expect(screen.getAllByRole('button', { name: 'Schedule' }).length).toBe(8);
  });

  it('changes the appointment status from the day agenda select', async () => {
    const post = vi
      .spyOn(apiClient, 'post')
      .mockResolvedValue({ data: { id: 'appt-1', status: 'BeingAttended' } });
    mockGetApis({ appointments: [appointmentFixture()] });
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectAgenda(user);
    await selectProfessional(user);

    const select = await screen.findByRole('combobox', {
      name: 'Change appointment status',
    });
    await user.selectOptions(select, 'BeingAttended');

    await waitFor(() => expect(post).toHaveBeenCalledTimes(1));
    expect(post.mock.calls[0][0]).toBe('/appointments/appt-1/status');
    expect(post.mock.calls[0][1]).toEqual({ status: 'BeingAttended' });
  });

  it('books a technician study under the selected agenda and service without a specialty', async () => {
    const imagingAgenda: CatalogAgendaDto = {
      id: 'ag-img',
      name: 'Diagnóstico por imágenes',
      description: null,
      isActive: true,
      serviceCount: 2,
    };
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { id: 'appt-new' } });
    mockGetApis({
      agendas: [imagingAgenda],
      agendaDetail: { ...agendaDetail, id: 'ag-img', name: 'Diagnóstico por imágenes' },
      services: [
        { id: 'svc-1', name: 'Ecografía', resourceName: null, defaultDurationMinutes: 30, isActive: true },
        { id: 'svc-2', name: 'Radiología', resourceName: null, defaultDurationMinutes: 30, isActive: true },
      ],
      performers: {
        professionals: [],
        technicians: [
          {
            id: 'tech-1',
            firstName: 'Mariano',
            lastName: 'Roldán',
            registrationNumber: 'TEC-1001',
            services: [{ id: 'svc-1', name: 'Ecografía' }],
            blocks: [],
          },
        ],
      },
    });
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await screen.findByRole('option', { name: /diagnóstico por imágenes/i });
    await user.selectOptions(screen.getByLabelText('Agenda'), 'ag-img');

    // The study selector appears; choose a study.
    await user.selectOptions(screen.getByLabelText('Study'), 'svc-1');

    // The technician shows under the Technicians heading.
    await user.click(await screen.findByText('ROLDÁN, Mariano'));

    // A technician has no specialty selector.
    expect(screen.queryByLabelText('Specialty')).not.toBeInTheDocument();

    await searchAndSelectPatient(user);
    await user.click(screen.getAllByRole('button', { name: 'Schedule' })[0]);
    await user.click(screen.getByRole('button', { name: /save appointment/i }));

    await waitFor(() => expect(post).toHaveBeenCalledTimes(1));
    const [, body] = post.mock.calls[0];
    expect(body).toMatchObject({
      agendaId: 'ag-img',
      serviceId: 'svc-1',
      professionalId: null,
      technicianId: 'tech-1',
      specialtyId: null,
    });
  });

  it('pre-fills the coverage select from the patient active coverage and sends insurerId', async () => {
    const coveredPatient: PatientDto = {
      ...patient,
      activeCoverage: {
        insurerId: 'ins-1',
        insurerName: 'Swiss Medical',
        type: 'ObraSocial',
      },
    };
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { id: 'appt-new' } });
    mockGetApis({ patients: [coveredPatient] });
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectAgenda(user);
    await selectProfessional(user);
    await selectSpecialty(user);
    await searchAndSelectPatient(user);

    const coverageSelect = screen.getByLabelText('Coverage');
    expect(coverageSelect).toHaveValue('ins-1');

    await user.selectOptions(coverageSelect, '');
    expect(screen.getByLabelText('Coverage')).toHaveValue('');

    const slotButton = screen.getAllByRole('button', { name: 'Schedule' })[0];
    await user.click(slotButton);
    await user.click(screen.getByRole('button', { name: /save appointment/i }));

    await waitFor(() => expect(post).toHaveBeenCalledTimes(1));
    const [url, body] = post.mock.calls[0];
    expect(url).toBe('/appointments');
    expect(body).toMatchObject({ insurerId: null });
  });

  it('lets an admin confirm the insurer cap warning with an override for the same booking', async () => {
    sessionStore.set({
      accessToken: 'token',
      userId: 'admin-1',
      email: 'admin@example.com',
      roles: ['Admin'],
    });
    const post = vi.spyOn(apiClient, 'post')
      .mockRejectedValueOnce({
        response: {
          status: 409,
          data: {
            code: 'Appointment.InsurerDailyCapExceeded',
            message: 'The insurer daily cap of 1 for this agenda and day has been reached.',
          },
        },
      })
      .mockResolvedValueOnce({ data: { id: 'appt-new' } });
    mockGetApis();
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectAgenda(user);
    await selectProfessional(user);
    await selectSpecialty(user);
    await searchAndSelectPatient(user);
    await user.selectOptions(screen.getByLabelText('Coverage'), 'ins-1');
    await user.click(screen.getAllByRole('button', { name: 'Schedule' })[0]);
    await user.click(screen.getByRole('button', { name: /save appointment/i }));

    const warning = await screen.findByRole('alert');
    expect(warning).toHaveTextContent(/daily cap/i);
    await user.click(screen.getByRole('button', { name: 'Book anyway' }));

    await waitFor(() => expect(post).toHaveBeenCalledTimes(2));
    const firstBody = post.mock.calls[0][1] as Record<string, unknown>;
    const secondBody = post.mock.calls[1][1] as Record<string, unknown>;
    expect(firstBody).toMatchObject({
      patientId: patient.id,
      agendaId: agenda.id,
      professionalId: 'prof-1',
      insurerId: 'ins-1',
      overrideBookingRules: false,
    });
    expect(secondBody).toEqual({
      ...firstBody,
      overrideBookingRules: true,
    });
    await waitFor(() =>
      expect(screen.queryByRole('button', { name: 'Book anyway' })).not.toBeInTheDocument()
    );
  });

  it('books the current selection, not the stale warning request, when an admin overrides after changing coverage', async () => {
    sessionStore.set({
      accessToken: 'token',
      userId: 'admin-1',
      email: 'admin@example.com',
      roles: ['Admin'],
    });
    const post = vi.spyOn(apiClient, 'post')
      .mockRejectedValueOnce({
        response: {
          status: 409,
          data: {
            code: 'Appointment.InsurerDailyCapExceeded',
            message: 'The insurer daily cap of 1 for this agenda and day has been reached.',
          },
        },
      })
      .mockResolvedValueOnce({ data: { id: 'appt-new' } });
    mockGetApis({
      insurers: [
        { id: 'ins-1', name: 'Swiss Medical', type: 'ObraSocial' },
        { id: 'ins-2', name: 'OSDE', type: 'ObraSocial' },
      ],
    });
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectAgenda(user);
    await selectProfessional(user);
    await selectSpecialty(user);
    await searchAndSelectPatient(user);
    await user.selectOptions(screen.getByLabelText('Coverage'), 'ins-1');
    await user.click(screen.getAllByRole('button', { name: 'Schedule' })[0]);
    await user.click(screen.getByRole('button', { name: /save appointment/i }));

    await screen.findByRole('alert');

    // Change coverage while the warning is visible.
    await user.selectOptions(screen.getByLabelText('Coverage'), 'ins-2');
    await user.click(screen.getByRole('button', { name: 'Book anyway' }));

    await waitFor(() => expect(post).toHaveBeenCalledTimes(2));
    const secondBody = post.mock.calls[1][1] as Record<string, unknown>;
    expect(secondBody).toMatchObject({
      insurerId: 'ins-2',
      overrideBookingRules: true,
    });
  });

  it('lets an admin override the first-time daily cap warning', async () => {
    sessionStore.set({
      accessToken: 'token',
      userId: 'admin-1',
      email: 'admin@example.com',
      roles: ['Admin'],
    });
    vi.spyOn(apiClient, 'post')
      .mockRejectedValueOnce({
        response: {
          status: 409,
          data: {
            code: 'Appointment.FirstTimeDailyCapExceeded',
            message: 'The first-time patient daily cap of 1 for this agenda and day has been reached.',
          },
        },
      })
      .mockResolvedValueOnce({ data: { id: 'appt-new' } });
    mockGetApis();
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectAgenda(user);
    await selectProfessional(user);
    await selectSpecialty(user);
    await searchAndSelectPatient(user);
    await user.click(screen.getAllByRole('button', { name: 'Schedule' })[0]);
    await user.click(screen.getByRole('button', { name: /save appointment/i }));

    const warning = await screen.findByRole('alert');
    expect(warning).toHaveTextContent(/first-time patient daily cap/i);
    await user.click(screen.getByRole('button', { name: 'Book anyway' }));

    await waitFor(() => expect(apiClient.post).toHaveBeenCalledTimes(2));
  });

  it('shows the insurer cap rejection to a receptionist without an override action', async () => {
    sessionStore.set({
      accessToken: 'token',
      userId: 'reception-1',
      email: 'reception@example.com',
      roles: ['Receptionist'],
    });
    vi.spyOn(apiClient, 'post').mockRejectedValue({
      response: {
        status: 409,
        data: {
          code: 'Appointment.InsurerDailyCapExceeded',
          message: 'The insurer daily cap of 1 for this agenda and day has been reached.',
        },
      },
    });
    mockGetApis();
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectAgenda(user);
    await selectProfessional(user);
    await selectSpecialty(user);
    await searchAndSelectPatient(user);
    await user.click(screen.getAllByRole('button', { name: 'Schedule' })[0]);
    await user.click(screen.getByRole('button', { name: /save appointment/i }));

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent(/daily cap/i);
    expect(screen.queryByRole('button', { name: 'Book anyway' })).not.toBeInTheDocument();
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

    await selectAgenda(user);
    await selectProfessional(user);
    await selectSpecialty(user);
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

  it('cancel requires the confirmation step and only then calls the cancel endpoint', async () => {
    const post = mockPostForCancelReschedule();
    mockGetApis({ appointments: [appointmentFixture()] });
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectAgenda(user);

    await selectProfessional(user);
    await waitFor(() =>
      expect(screen.getByRole('button', { name: 'Cancel' })).toBeInTheDocument()
    );

    await user.click(screen.getByRole('button', { name: 'Cancel' }));
    expect(
      screen.getByRole('button', { name: 'Confirm cancel' })
    ).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Keep' })).toBeInTheDocument();
    expect(post).not.toHaveBeenCalled();

    await user.click(screen.getByRole('button', { name: 'Keep' }));
    expect(screen.getByRole('button', { name: 'Cancel' })).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Cancel' }));
    await user.click(screen.getByRole('button', { name: 'Confirm cancel' }));

    await waitFor(() => expect(post).toHaveBeenCalledTimes(1));
    expect(post).toHaveBeenCalledWith('/appointments/appt-1/cancel');
  });

  it('reports a late-cancellation penalty in the success feedback', async () => {
    mockPostForCancelReschedule({
      cancelResponse: {
        id: 'appt-1',
        status: 'Cancelled',
        isLateCancellation: true,
      },
    });
    mockGetApis({ appointments: [appointmentFixture()] });
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectAgenda(user);

    await selectProfessional(user);
    await waitFor(() =>
      expect(screen.getByRole('button', { name: 'Cancel' })).toBeInTheDocument()
    );
    await user.click(screen.getByRole('button', { name: 'Cancel' }));
    await user.click(screen.getByRole('button', { name: 'Confirm cancel' }));

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent(/late-cancellation penalty/i);
  });

  it('sends the newly selected slot start for that appointment and leaves the duration alone', async () => {
    const post = mockPostForCancelReschedule();
    mockGetApis({ appointments: [appointmentFixture()] });
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectAgenda(user);

    await selectProfessional(user);
    await waitFor(() =>
      expect(screen.getByRole('button', { name: 'Reschedule' })).toBeInTheDocument()
    );
    await user.click(screen.getByRole('button', { name: 'Reschedule' }));

    expect(screen.getByText(/Rescheduling/i)).toBeInTheDocument();
    const moveButton = screen.getByRole('button', { name: 'Move appointment' });
    expect(moveButton).toBeDisabled();

    await user.click(screen.getAllByRole('button', { name: 'Select' })[0]);
    expect(moveButton).toBeEnabled();

    await user.click(moveButton);

    await waitFor(() => expect(post).toHaveBeenCalledTimes(1));
    const [url, body] = post.mock.calls[0];
    expect(url).toBe('/appointments/appt-1/reschedule');
    expect(body).toMatchObject({
      start: expect.stringMatching(
        /^\d{4}-\d{2}-\d{2}T08:00:00[+-]\d{2}:\d{2}$/
      ),
    });
    expect(body as Record<string, unknown>).not.toHaveProperty('durationMinutes');
  });

  it('shows the server message in an alert and keeps the appointment selected when cancel or reschedule fails', async () => {
    const post = mockPostForCancelReschedule({
      cancelError: {
        response: {
          status: 409,
          data: {
            code: 'Appointment.InvalidState',
            message:
              'The appointment is no longer in a state that allows this action.',
          },
        },
      },
      rescheduleError: {
        response: {
          status: 409,
          data: {
            code: 'Appointment.ProfessionalOverlap',
            message:
              'The professional already has an appointment overlapping the requested time range.',
          },
        },
      },
    });
    mockGetApis({ appointments: [appointmentFixture()] });
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectAgenda(user);

    await selectProfessional(user);
    await waitFor(() =>
      expect(screen.getByRole('button', { name: 'Cancel' })).toBeInTheDocument()
    );
    await user.click(screen.getByRole('button', { name: 'Cancel' }));
    await user.click(screen.getByRole('button', { name: 'Confirm cancel' }));

    let alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent(/no longer in a state/i);
    expect(
      screen.getByRole('button', { name: 'Confirm cancel' })
    ).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Keep' })).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Keep' }));
    await user.click(screen.getByRole('button', { name: 'Reschedule' }));

    await waitFor(() =>
      expect(screen.getByText(/Rescheduling/i)).toBeInTheDocument()
    );
    await user.click(screen.getAllByRole('button', { name: 'Select' })[0]);
    await user.click(screen.getByRole('button', { name: 'Move appointment' }));

    alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent(/already has an appointment/i);
    expect(screen.getByText(/Rescheduling/i)).toBeInTheDocument();
    expect(
      screen.getByRole('button', { name: 'Move appointment' })
    ).toBeInTheDocument();

    expect(post).toHaveBeenCalledTimes(2);
  });

  it('hides a cancelled appointment instead of leaving a blocked row', async () => {
    mockGetApis({
      appointments: [
        appointmentFixture({ status: 'Confirmed' }),
        appointmentFixture({
          id: 'appt-cancelled',
          status: 'Cancelled',
          patientName: 'Maria Garcia',
        }),
      ],
    });
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await selectAgenda(user);
    await selectProfessional(user);

    // A cancelled turn frees its slot instead of rendering a blocked row.
    expect(screen.queryByText('Maria Garcia')).not.toBeInTheDocument();
  });
});
