import { apiClient } from '../../api/axios';
import type { StudyDto, StudyStatus } from './types';

export async function listStudies(patientId: string): Promise<StudyDto[]> {
  const response = await apiClient.get<StudyDto[]>('/studies', {
    params: { patientId },
  });
  return response.data;
}

export async function getStudy(studyId: string): Promise<StudyDto> {
  const response = await apiClient.get<StudyDto>(`/studies/${studyId}`);
  return response.data;
}

export async function createStudy(data: FormData): Promise<{ studyId: string }> {
  const response = await apiClient.post<{ studyId: string }>('/studies', data, {
    headers: { 'Content-Type': 'multipart/form-data' },
  });
  return response.data;
}

export async function addStudyFiles(studyId: string, data: FormData): Promise<void> {
  await apiClient.post(`/studies/${studyId}/files`, data, {
    headers: { 'Content-Type': 'multipart/form-data' },
  });
}

export async function fetchStudyFileBlob(
  studyId: string,
  fileId: string
): Promise<Blob> {
  const response = await apiClient.get<Blob>(`/studies/${studyId}/files/${fileId}`, {
    responseType: 'blob',
  });
  return response.data;
}

export async function updateStudy(
  studyId: string,
  data: {
    title: string;
    description?: string | null;
    studyDate: string;
    status: StudyStatus;
  }
): Promise<void> {
  await apiClient.put(`/studies/${studyId}`, data);
}

export async function deleteStudy(studyId: string): Promise<void> {
  await apiClient.delete(`/studies/${studyId}`);
}
