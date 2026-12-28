import type { AxiosError } from 'axios';
import { translate } from '../../i18n/messages';

export function describeBookingError(error: unknown, fallback: string): string {
  const status = (error as AxiosError | undefined)?.response?.status;
  const code = (error as AxiosError<{ code: string }> | undefined)?.response?.data?.code;

  if (status === 409 && code === 'Appointment.ProfessionalOverlap') {
    return translate('bookingError.ProfessionalOverlap');
  }

  if (status === 409 && code === 'Appointment.PatientOverlap') {
    return translate('bookingError.PatientOverlap');
  }

  if (status === 400 && code === 'Appointment.SpecialtyNotHeld') {
    return translate('bookingError.SpecialtyNotHeld');
  }

  if (status === 403 && code === 'Appointment.SobreturnoNotAuthorized') {
    return translate('bookingError.SobreturnoNotAuthorized');
  }

  if (status === 409 && code === 'Appointment.InsurerDailyCapExceeded') {
    return translate('bookingError.InsurerDailyCapExceeded');
  }

  if (status === 409 && code === 'Appointment.FirstTimeDailyCapExceeded') {
    return translate('bookingError.FirstTimeDailyCapExceeded');
  }

  if (status === 409 && code === 'Appointment.FirstTimeTimeBlockNotAllowed') {
    return translate('bookingError.FirstTimeTimeBlockNotAllowed');
  }

  if (status === 409 && code === 'Appointment.InsurerTimeBlockNotAllowed') {
    return translate('bookingError.InsurerTimeBlockNotAllowed');
  }

  if (status === 409 && code === 'Appointment.SobreturnoCapExceeded') {
    return translate('bookingError.SobreturnoCapExceeded');
  }

  if (status === 409 && code === 'Appointment.SobreturnoWithinNormalCapacity') {
    return translate('bookingError.SobreturnoWithinNormalCapacity');
  }

  if (status === 403) {
    return translate('bookingError.Forbidden');
  }

  if (status === 404) {
    return translate('bookingError.NotFound');
  }

  if (status === 409 && code === 'Appointment.InvalidState') {
    return translate('bookingError.InvalidState');
  }

  return fallback;
}
