export const DAYS_OF_WEEK = [
  'Monday',
  'Tuesday',
  'Wednesday',
  'Thursday',
  'Friday',
  'Saturday',
  'Sunday',
] as const;

export type DayOfWeek = (typeof DAYS_OF_WEEK)[number];

/** Wire shape of a weekly availability block: `"Monday"` and `"HH:mm"` strings. */
export interface AvailabilityBlockDto {
  dayOfWeek: DayOfWeek;
  start: string;
  end: string;
}

/** Wire shape of a per-date exception: full-day when both times are null. */
export interface AgendaExceptionDto {
  id: string;
  date: string;
  start: string | null;
  end: string | null;
  reason: string;
}

export type AgendaBookingRuleType =
  | 'InsurerDailyCap'
  | 'FirstTimeDailyCap'
  | 'FirstTimeTimeBlock'
  | 'InsurerTimeBlock';

export interface AgendaBookingRuleInput {
  ruleType: AgendaBookingRuleType;
  insurerId: string | null;
  maxPerDay: number | null;
  startTime: string | null;
  endTime: string | null;
}

// ---------------------------------------------------------------------------
// Agenda catalog (named, first-class agendas) — used by the reworked booking
// board and the admin catalog screen.
// ---------------------------------------------------------------------------

export interface CatalogAgendaDto {
  id: string;
  name: string;
  description: string | null;
  isActive: boolean;
  serviceCount: number;
}

export interface CatalogAgendaDetailDto {
  id: string;
  name: string;
  description: string | null;
  isActive: boolean;
  maxSobreturnosPerDay: number;
  bookingNotes: string | null;
  exceptions: AgendaExceptionDto[];
}

export interface AgendaServiceDto {
  id: string;
  name: string;
  resourceName: string | null;
  defaultDurationMinutes: number;
  isActive: boolean;
}

export interface AgendaAvailabilityResponse {
  agendaId: string;
  date: string;
  windows: { start: string; end: string }[];
  maxSobreturnosPerDay: number;
  bookingNotes: string | null;
}

export interface AgendaPerformerSpecialtyDto {
  id: string;
  name: string;
  code: string;
  isPrimary: boolean;
}

export interface AgendaPerformerProfessionalDto {
  id: string;
  firstName: string;
  lastName: string;
  nationalLicenseMN: string;
  specialties: AgendaPerformerSpecialtyDto[];
  /** Study services this doctor is scoped to in the agenda; empty = general membership. */
  serviceIds: string[];
  /** The doctor's own weekly hours in this agenda. */
  blocks: AvailabilityBlockDto[];
}

export interface AgendaPerformerTechnicianDto {
  id: string;
  firstName: string;
  lastName: string;
  registrationNumber: string | null;
  services: { id: string; name: string }[];
  /** The technician's own weekly hours in this agenda. */
  blocks: AvailabilityBlockDto[];
}

export interface AgendaPerformersResponse {
  professionals: AgendaPerformerProfessionalDto[];
  technicians: AgendaPerformerTechnicianDto[];
}

// --- Catalog administration ---

export interface CreateCatalogAgendaRequest {
  name: string;
  description: string | null;
}

export interface UpdateCatalogAgendaRequest {
  name: string;
  description: string | null;
  isActive: boolean;
}

export interface CreateServiceRequest {
  name: string;
  resourceName: string | null;
  defaultDurationMinutes: number;
}

export interface UpdateServiceRequest {
  name: string;
  resourceName: string | null;
  defaultDurationMinutes: number;
  isActive: boolean;
}

export interface AssignProfessionalRequest {
  professionalId: string;
  serviceId: string | null;
}

export interface AssignTechnicianRequest {
  technicianId: string;
  serviceId: string | null;
}

export interface UpdateCatalogAgendaAvailabilityRequest {
  maxSobreturnosPerDay: number;
  bookingNotes: string | null;
  rules?: AgendaBookingRuleInput[] | null;
}

export interface UpdatePerformerBlocksRequest {
  blocks: AvailabilityBlockDto[];
}

export interface CreateCatalogAgendaExceptionRequest {
  date: string;
  start: string | null;
  end: string | null;
  reason: string;
}
