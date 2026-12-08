import { apiClient } from '../../api/axios';
import type {
  CreateTechnicianRequest,
  TechnicianDto,
  UpdateTechnicianRequest,
} from './types';

export async function listTechnicians(): Promise<TechnicianDto[]> {
  const response = await apiClient.get<TechnicianDto[]>('/technicians');
  return response.data;
}

export async function createTechnician(
  request: CreateTechnicianRequest
): Promise<{ technicianId: string }> {
  const response = await apiClient.post<{ technicianId: string }>('/technicians', request);
  return response.data;
}

export async function updateTechnician(
  id: string,
  request: UpdateTechnicianRequest
): Promise<void> {
  await apiClient.put(`/technicians/${id}`, request);
}
