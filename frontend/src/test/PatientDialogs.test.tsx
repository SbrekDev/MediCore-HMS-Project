import { describe, it, expect, vi, afterEach } from 'vitest';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { QueryClientProvider } from '@tanstack/react-query';
import userEvent from '@testing-library/user-event';
import { apiClient } from '../api/axios';
import { SchedulingPage } from '../features/scheduling/pages/SchedulingPage';
import { renderWithProviders, createTestQueryClient } from './renderWithProviders';
import type { PatientDto } from '../features/patients/types';
import type { ProfessionalDto, SpecialtyDto } from '../features/professionals/types';
import type { AppointmentListItemDto, AvailabilityResponse } from '../features/booking/types';
import type { AgendaDto } from '../features/agenda/types';

const professional: ProfessionalDto = {
  id: 'prof-1',
  firstName: 'Laura',
  lastName: 'Gómez',
  nationalLicenseMN: 'MN-12345',
  provincialLicenses: [],
};

const existingPatient: PatientDto = {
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

const newPatient: PatientDto = {
  id: 'pat-new',
  documentType: 'DNI',
  documentNumber: '33999888',
  firstName: 'Ana',
  lastName: 'López',
  birthDate: '1992-03-20',
  contact: { mobilePhone: '4445556666' },
  address: {
    street: 'Calle Falsa',
    number: '123',
    city: 'Shelbyville',
    province: 'BA',
    postalCode: '2000',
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

function todayLocalString(): string {
  const now = new Date();
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;
}

function agendaFixture(): AgendaDto {
  return {
    professionalId: professional.id,
    maxSobreturnosPerDay: 2,
    blocks: [],
    exceptions: [],
    bookingNotes: null,
  };
}

function availabilityFixture(): AvailabilityResponse {
  return {
    professionalId: professional.id,
    date: todayLocalString(),
    windows: [{ start: '08:00:00', end: '12:00:00' }],
    maxSobreturnosPerDay: 2,
    bookingNotes: null,
  };
}

function mockGetForBoard(
  overrides: {
    patients?: PatientDto[];
    patientById?: PatientDto;
    appointments?: AppointmentListItemDto[];
  } = {}
) {
  const patients = overrides.patients ?? [existingPatient];
  const patientById = overrides.patientById ?? existingPatient;
  const appointments = overrides.appointments ?? [];

  return vi.spyOn(apiClient, 'get').mockImplementation((url: string, config?: unknown) => {
    const params = (config as { params?: Record<string, unknown> } | undefined)?.params;
    if (url === '/professionals') return Promise.resolve({ data: [professional] });
    if (url === '/specialties') return Promise.resolve({ data: [specialtyCardio] });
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
      return Promise.resolve({ data: agendaFixture() });
    }
    if (url === `/professionals/${professional.id}/availability`) {
      return Promise.resolve({ data: availabilityFixture() });
    }
    if (url === '/appointments') {
      return Promise.resolve({ data: appointments });
    }
    if (url === `/patients/${patientById.id}`) {
      return Promise.resolve({ data: patientById });
    }
    return Promise.reject(new Error(`Unexpected GET ${url}`));
  });
}

async function selectPatientForCard(user: ReturnType<typeof userEvent.setup>): Promise<void> {
  await user.type(screen.getByLabelText('Patient'), existingPatient.documentNumber);
  const result = await screen.findByText(
    (_content, element) =>
      element?.textContent === `${existingPatient.documentType} ${existingPatient.documentNumber}`
  );
  await user.click(result);
}

async function openPatientFile(user: ReturnType<typeof userEvent.setup>): Promise<void> {
  await selectPatientForCard(user);
  await user.click(screen.getByRole('button', { name: /patient file/i }));
}

async function openNewPatientDialog(user: ReturnType<typeof userEvent.setup>): Promise<void> {
  await selectPatientForCard(user);
  await user.click(screen.getByRole('button', { name: /new patient/i }));
}

async function fillNewPatientForm(
  user: ReturnType<typeof userEvent.setup>,
  overrides: { birthDate?: string } = {}
): Promise<void> {
  await user.type(screen.getByLabelText('Document number'), newPatient.documentNumber);
  await user.type(screen.getByLabelText('First name'), newPatient.firstName);
  await user.type(screen.getByLabelText('Last name'), newPatient.lastName);
  fireEvent.change(screen.getByLabelText('Birth date'), {
    target: { value: overrides.birthDate ?? newPatient.birthDate },
  });
  await user.type(screen.getByLabelText('Mobile phone'), newPatient.contact.mobilePhone);
  await user.type(screen.getByLabelText('Street'), newPatient.address.street);
  await user.type(screen.getByLabelText('Number'), newPatient.address.number);
  await user.type(screen.getByLabelText('City'), newPatient.address.city);
  await user.type(screen.getByLabelText('Province'), newPatient.address.province);
  await user.type(screen.getByLabelText('Postal code'), newPatient.address.postalCode);
}

describe('PatientFileDialog', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('shows document, birth date, contact and address plus upcoming and past sections, closes on Escape and returns focus', async () => {
    mockGetForBoard();
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await openPatientFile(user);

    await screen.findByRole('dialog');
    expect(screen.getByText(existingPatient.documentType)).toBeInTheDocument();
    expect(screen.getByText(existingPatient.documentNumber)).toBeInTheDocument();
    expect(screen.getByText(existingPatient.contact.mobilePhone)).toBeInTheDocument();
    expect(screen.getByText(existingPatient.address.street)).toBeInTheDocument();
    expect(screen.getByText('Upcoming appointments')).toBeInTheDocument();
    expect(screen.getByText('Previous attendances')).toBeInTheDocument();

    await user.keyboard('{Escape}');
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());

    const trigger = screen.getByRole('button', { name: /patient file/i });
    expect(trigger).toHaveFocus();
  });
});

describe('NewPatientDialog', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('blocks submit while required mobile phone or address parts are empty', async () => {
    mockGetForBoard();
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await openNewPatientDialog(user);

    await user.type(screen.getByLabelText('Document number'), newPatient.documentNumber);
    await user.type(screen.getByLabelText('First name'), newPatient.firstName);
    await user.type(screen.getByLabelText('Last name'), newPatient.lastName);
    fireEvent.change(screen.getByLabelText('Birth date'), {
      target: { value: newPatient.birthDate },
    });

    await user.click(screen.getByRole('button', { name: /create patient/i }));

    const mobileField = screen.getByLabelText('Mobile phone').closest('div');
    expect(mobileField).toHaveTextContent('Required');

    const addressLabels = ['Street', 'Number', 'City', 'Province', 'Postal code'];
    for (const label of addressLabels) {
      const field = screen.getByLabelText(label).closest('div');
      expect(field).toHaveTextContent('Required');
    }
  });

  it('surfaces a duplicate-document server error without clearing the form', async () => {
    const post = vi.spyOn(apiClient, 'post').mockRejectedValue({
      response: {
        status: 409,
        data: { code: 'Patient.DuplicateDocument', message: 'Patient.DuplicateDocument' },
      },
    });
    mockGetForBoard();
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await openNewPatientDialog(user);
    await fillNewPatientForm(user);
    await user.click(screen.getByRole('button', { name: /create patient/i }));

    await waitFor(() => expect(post).toHaveBeenCalledTimes(1));
    expect(await screen.findByRole('alert')).toHaveTextContent(
      /a patient with this document already exists/i
    );
    expect(screen.getByLabelText('Document number')).toHaveValue(newPatient.documentNumber);
  });

  it('blocks a birth date under 18 with an explicit message', async () => {
    mockGetForBoard();
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await openNewPatientDialog(user);
    await fillNewPatientForm(user, { birthDate: '2020-01-01' });
    await user.click(screen.getByRole('button', { name: /create patient/i }));

    expect(await screen.findByRole('alert')).toHaveTextContent(
      /a responsible adult must be recorded first/i
    );
    expect(screen.getByLabelText('Birth date')).toHaveValue('2020-01-01');
  });

  it('selects the created patient in the board after a successful create', async () => {
    const post = vi
      .spyOn(apiClient, 'post')
      .mockResolvedValue({ data: { patientId: newPatient.id } });
    mockGetForBoard({ patientById: newPatient });
    renderWithProviders(<SchedulingPage />);
    const user = userEvent.setup();

    await openNewPatientDialog(user);
    await fillNewPatientForm(user);
    await user.click(screen.getByRole('button', { name: /create patient/i }));

    await waitFor(() => expect(post).toHaveBeenCalledTimes(1));
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());

    expect(
      screen.getByText(`${newPatient.lastName.toUpperCase()}, ${newPatient.firstName}`)
    ).toBeInTheDocument();
  });
});

describe('query key isolation', () => {
  it('does not read the patients list cache slot as the patient file', () => {
    mockGetForBoard();

    // Whoever visits the Patients screen first leaves its list cached under
    // ['patients', search]; with an empty search that is ['patients', '']. The board mounts the
    // file dialog with no patient selected, so it must not subscribe to that slot.
    const queryClient = createTestQueryClient();
    queryClient.setQueryData(['patients', ''], [existingPatient]);

    expect(() =>
      render(
        <QueryClientProvider client={queryClient}>
          <SchedulingPage />
        </QueryClientProvider>
      )
    ).not.toThrow();
  });
});
