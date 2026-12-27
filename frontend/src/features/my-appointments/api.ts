import { listAppointments, completeAppointment, noShowAppointment, setAppointmentStatus } from '../booking/api';
import type { MyAppointmentListItemDto } from './types';

export async function listMyAppointments(params: {
  from: string;
  to: string;
}): Promise<MyAppointmentListItemDto[]> {
  return listAppointments(params);
}

export { completeAppointment, noShowAppointment, setAppointmentStatus };
