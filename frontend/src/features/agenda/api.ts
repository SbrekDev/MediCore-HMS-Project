import { apiClient } from '../../api/axios';
import type {
  AgendaAvailabilityResponse,
  AgendaDto,
  AgendaPerformersResponse,
  AgendaServiceDto,
  CatalogAgendaDetailDto,
  CatalogAgendaDto,
  CreateAgendaExceptionRequest,
  UpdateAgendaRequest,
} from './types';

export async function getAgenda(professionalId: string): Promise<AgendaDto> {
  const response = await apiClient.get<AgendaDto>(`/professionals/${professionalId}/agenda`);
  return response.data;
}

export async function updateAgenda(
  professionalId: string,
  request: UpdateAgendaRequest
): Promise<void> {
  await apiClient.put(`/professionals/${professionalId}/agenda`, request);
}

export async function createAgendaException(
  professionalId: string,
  request: CreateAgendaExceptionRequest
): Promise<string> {
  const response = await apiClient.post<string>(
    `/professionals/${professionalId}/agenda/exceptions`,
    request
  );
  return response.data;
}

export async function deleteAgendaException(
  professionalId: string,
  exceptionId: string
): Promise<void> {
  await apiClient.delete(`/professionals/${professionalId}/agenda/exceptions/${exceptionId}`);
}

// --- Agenda catalog ---

export async function listAgendas(): Promise<CatalogAgendaDto[]> {
  const response = await apiClient.get<{ agendas: CatalogAgendaDto[] }>('/agendas');
  return response.data.agendas;
}

export async function getCatalogAgenda(id: string): Promise<CatalogAgendaDetailDto> {
  const response = await apiClient.get<CatalogAgendaDetailDto>(`/agendas/${id}`);
  return response.data;
}

export async function getAgendaAvailability(
  id: string,
  date: string
): Promise<AgendaAvailabilityResponse> {
  const response = await apiClient.get<AgendaAvailabilityResponse>(
    `/agendas/${id}/availability`,
    { params: { date } }
  );
  return response.data;
}

export async function listAgendaServices(id: string): Promise<AgendaServiceDto[]> {
  const response = await apiClient.get<{ services: AgendaServiceDto[] }>(
    `/agendas/${id}/services`
  );
  return response.data.services;
}

export async function listAgendaPerformers(
  id: string
): Promise<AgendaPerformersResponse> {
  const response = await apiClient.get<AgendaPerformersResponse>(
    `/agendas/${id}/performers`
  );
  return response.data;
}
