export interface TechnicianServiceDto {
  id: string;
  name: string;
}

export interface TechnicianDto {
  id: string;
  firstName: string;
  lastName: string;
  registrationNumber: string | null;
  isActive: boolean;
  services: TechnicianServiceDto[];
}

export interface CreateTechnicianRequest {
  firstName: string;
  lastName: string;
  registrationNumber: string | null;
}

export interface UpdateTechnicianRequest {
  firstName: string;
  lastName: string;
  registrationNumber: string | null;
  isActive: boolean;
}
