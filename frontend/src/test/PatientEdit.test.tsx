import { describe, it, expect, vi, afterEach } from 'vitest';
import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { apiClient } from '../api/axios';
import { PatientsPage } from '../features/patients/pages/PatientsPage';
import { renderWithProviders } from './renderWithProviders';
import type { PatientDto } from '../features/patients/types';

const patient: PatientDto = {
  id: 'pat-1',
  documentType: 'DNI',
  documentNumber: '30111222',
  firstName: 'Juan',
  lastName: 'Perez',
  birthDate: '1985-06-15T00:00:00Z',
  contact: { mobilePhone: '1112223333', landlinePhone: null, email: null },
  address: {
    street: 'Av Siempre Viva',
    number: '742',
    city: 'Springfield',
    province: 'BA',
    postalCode: '1000',
  },
  consentPending: false,
};

function mockGet() {
  return vi.spyOn(apiClient, 'get').mockImplementation((url: string) => {
    if (url === '/patients') return Promise.resolve({ data: [patient] });
    if (url === '/professionals') return Promise.resolve({ data: [] });
    if (url === `/patients/${patient.id}`) return Promise.resolve({ data: patient });
    return Promise.reject(new Error(`Unexpected GET ${url}`));
  });
}

describe('PatientsPage patient file and edit', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('opens the patient file from a directory row button', async () => {
    mockGet();
    renderWithProviders(<PatientsPage />);
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: /patient file/i }));

    expect(await screen.findByRole('dialog')).toBeInTheDocument();
    expect(screen.getByText('PEREZ, Juan')).toBeInTheDocument();
  });

  it('edits patient data through the PUT and shows a success toast', async () => {
    mockGet();
    const put = vi.spyOn(apiClient, 'put').mockResolvedValue({ data: undefined });
    renderWithProviders(<PatientsPage />);
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: /patient file/i }));
    await screen.findByRole('dialog');

    await user.click(screen.getByRole('button', { name: /^edit$/i }));

    const lastNameInput = await screen.findByLabelText('Last name');
    await user.clear(lastNameInput);
    await user.type(lastNameInput, 'García');

    await user.click(screen.getByRole('button', { name: /save patient/i }));

    await waitFor(() => expect(put).toHaveBeenCalledTimes(1));
    expect(put).toHaveBeenCalledWith(
      `/patients/${patient.id}`,
      expect.objectContaining({ lastName: 'García' })
    );
    expect(await screen.findByText('Patient saved')).toBeInTheDocument();
  });

  it('keeps identity fields read-only in the edit dialog', async () => {
    mockGet();
    renderWithProviders(<PatientsPage />);
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: /patient file/i }));
    await screen.findByRole('dialog');
    await user.click(screen.getByRole('button', { name: /^edit$/i }));

    expect(await screen.findByLabelText('Document number')).toBeDisabled();
  });
});
