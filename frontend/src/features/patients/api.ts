import { apiClient } from '../../api/axios';
import type { CreatePatientRequest, PatientDto, UpdatePatientRequest } from './types';

export async function searchPatients(search: string): Promise<PatientDto[]> {
  const response = await apiClient.get<PatientDto[]>('/patients', {
    params: { search },
  });
  return response.data;
}

export async function getPatient(id: string): Promise<PatientDto> {
  const response = await apiClient.get<PatientDto>(`/patients/${id}`);
  return response.data;
}

export async function createPatient(
  request: CreatePatientRequest
): Promise<{ patientId: string }> {
  const response = await apiClient.post<{ patientId: string }>('/patients', request);
  return response.data;
}

export async function updatePatient(
  id: string,
  request: UpdatePatientRequest
): Promise<void> {
  await apiClient.put(`/patients/${id}`, request);
}
