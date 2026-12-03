export interface AvailabilityWindowDto {
  start: string;
  end: string;
}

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
  professionalId: string;
  specialtyId: string;
  start: string;
  durationMinutes: number;
  status: string;
  isSobreturno: boolean;
  isLateCancellation: boolean;
}

export interface CreateAppointmentRequest {
  patientId: string;
  professionalId: string;
  specialtyId: string;
  start: string;
  isSobreturno: boolean;
  insurerId?: string | null;
  overrideBookingRules?: boolean;
}

export interface RescheduleAppointmentRequest {
  start: string;
}
