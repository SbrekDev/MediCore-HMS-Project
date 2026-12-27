export interface AvailabilityWindowDto {
  start: string;
  end: string;
}

/** Legacy per-professional availability; retired once the catalog cutover completes (T16). */
export interface AvailabilityResponse {
  professionalId: string;
  date: string;
  windows: AvailabilityWindowDto[];
  maxSobreturnosPerDay: number;
  /** "Observaciones" from the professional's agenda, shown to the booking agent. */
  bookingNotes: string | null;
}

export interface AppointmentListItemDto {
  id: string;
  patientId: string;
  patientName: string;
  /** `Guid.Empty` when the performer is a technician. */
  professionalId: string;
  /** `Guid.Empty` when the performer is a technician or the slot has no specialty. */
  specialtyId: string;
  agendaId?: string;
  technicianId?: string | null;
  serviceId?: string | null;
  professionalName?: string | null;
  technicianName?: string | null;
  start: string;
  durationMinutes: number;
  status: string;
  isSobreturno: boolean;
  isLateCancellation: boolean;
  insurerName?: string | null;
  observations?: string | null;
}

/**
 * Agenda-scoped booking contract: exactly one performer (a doctor or a technician).
 * `specialtyId` is required for a doctor and must be null for a technician; `serviceId`
 * is required for a technician (the study being performed) and optional for a doctor.
 */
export interface CreateAppointmentRequest {
  patientId: string;
  agendaId: string;
  serviceId?: string | null;
  professionalId?: string | null;
  technicianId?: string | null;
  specialtyId?: string | null;
  start: string;
  isSobreturno: boolean;
  insurerId?: string | null;
  overrideBookingRules?: boolean;
  observations?: string | null;
}

export interface RescheduleAppointmentRequest {
  start: string;
}
