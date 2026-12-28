export type StudyStatus = 0 | 1;

export interface StudyFileDto {
  id: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  createdAt: string;
}

export interface StudyDto {
  id: string;
  patientId: string;
  title: string;
  description?: string | null;
  studyDate: string;
  status: StudyStatus;
  createdAt: string;
  serviceId?: string | null;
  serviceName?: string | null;
  insurerId?: string | null;
  insurerName?: string | null;
  professionalId?: string | null;
  professionalName?: string | null;
  technicianId?: string | null;
  technicianName?: string | null;
  files: StudyFileDto[];
}
