import { apiClient } from '../../api/axios';
import type {
  AgendaAvailabilityResponse,
  AgendaDto,
  AgendaPerformersResponse,
  AgendaServiceDto,
  AssignProfessionalRequest,
  AssignTechnicianRequest,
  CatalogAgendaDetailDto,
  CatalogAgendaDto,
  CreateAgendaExceptionRequest,
  CreateCatalogAgendaRequest,
  CreateServiceRequest,
  UpdateAgendaRequest,
  UpdateCatalogAgendaAvailabilityRequest,
  UpdateCatalogAgendaRequest,
  UpdateServiceRequest,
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

// --- Catalog administration ---

export async function createCatalogAgenda(
  request: CreateCatalogAgendaRequest
): Promise<{ agendaId: string }> {
  const response = await apiClient.post<{ agendaId: string }>('/agendas', request);
  return response.data;
}

export async function updateCatalogAgenda(
  id: string,
  request: UpdateCatalogAgendaRequest
): Promise<void> {
  await apiClient.put(`/agendas/${id}`, request);
}

export async function deleteCatalogAgenda(id: string): Promise<void> {
  await apiClient.delete(`/agendas/${id}`);
}

export async function createService(
  agendaId: string,
  request: CreateServiceRequest
): Promise<{ serviceId: string }> {
  const response = await apiClient.post<{ serviceId: string }>(
    `/agendas/${agendaId}/services`,
    request
  );
  return response.data;
}

export async function updateService(
  agendaId: string,
  serviceId: string,
  request: UpdateServiceRequest
): Promise<void> {
  await apiClient.put(`/agendas/${agendaId}/services/${serviceId}`, request);
}

export async function deleteService(agendaId: string, serviceId: string): Promise<void> {
  await apiClient.delete(`/agendas/${agendaId}/services/${serviceId}`);
}

export async function assignProfessional(
  agendaId: string,
  request: AssignProfessionalRequest
): Promise<void> {
  await apiClient.post(`/agendas/${agendaId}/professionals`, request);
}

export async function unassignProfessional(
  agendaId: string,
  professionalId: string
): Promise<void> {
  await apiClient.delete(`/agendas/${agendaId}/professionals/${professionalId}`);
}

export async function assignTechnician(
  agendaId: string,
  request: AssignTechnicianRequest
): Promise<void> {
  await apiClient.post(`/agendas/${agendaId}/technicians`, request);
}

export async function unassignTechnician(
  agendaId: string,
  technicianId: string
): Promise<void> {
  await apiClient.delete(`/agendas/${agendaId}/technicians/${technicianId}`);
}

export async function updateCatalogAgendaAvailability(
  id: string,
  request: UpdateCatalogAgendaAvailabilityRequest
): Promise<void> {
  await apiClient.put(`/agendas/${id}/availability`, request);
}
