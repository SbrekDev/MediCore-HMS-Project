/**
 * The one status vocabulary for appointment lists. Three screens render the same statuses; a
 * copy per feature is how they drift apart.
 */
export type StatusTone = 'brand' | 'ok' | 'warn' | 'danger' | 'neutral';

const TONES: Record<string, StatusTone> = {
  Confirmed: 'brand',
  Completed: 'ok',
  NoShow: 'danger',
  Cancelled: 'neutral',
  PatientLate: 'warn',
  DoctorLate: 'warn',
  BeingAttended: 'brand',
};

export function statusTone(status: string): StatusTone {
  return TONES[status] ?? 'neutral';
}

export function statusLabel(status: string): string {
  switch (status) {
    case 'NoShow':
      return 'No-show';
    case 'PatientLate':
      return 'Patient late';
    case 'DoctorLate':
      return 'Doctor late';
    case 'BeingAttended':
      return 'Being attended';
    default:
      return status;
  }
}

/**
 * Distinct dot colors for the day-agenda status indicator. These are separate from the badge
 * tones because seven waiting-room states need seven distinguishable colors.
 */
const STATUS_DOT_COLOR: Record<string, string> = {
  Confirmed: '#0d9488', // teal
  PatientLate: '#ea580c', // orange
  DoctorLate: '#d97706', // amber
  BeingAttended: '#2563eb', // blue
  Completed: '#16a34a', // green
  NoShow: '#dc2626', // red
  Cancelled: '#9ca3af', // grey
};

export function statusDotColor(status: string): string {
  return STATUS_DOT_COLOR[status] ?? '#9ca3af';
}

export function isTerminalStatus(status: string): boolean {
  return status === 'Completed' || status === 'Cancelled' || status === 'NoShow';
}

/** Target states a non-terminal appointment can transition to (Cancelled is a separate action). */
export const STATUS_TRANSITIONS: { value: string; label: string }[] = [
  { value: 'Confirmed', label: 'Confirmed' },
  { value: 'PatientLate', label: 'Patient late' },
  { value: 'DoctorLate', label: 'Doctor late' },
  { value: 'BeingAttended', label: 'Being attended' },
  { value: 'NoShow', label: 'No-show' },
  { value: 'Completed', label: 'Completed' },
];

/** The order in which the legend lists the statuses. */
export const STATUS_LEGEND: { status: string; label: string }[] = [
  { status: 'Confirmed', label: 'Confirmed' },
  { status: 'PatientLate', label: 'Patient late' },
  { status: 'DoctorLate', label: 'Doctor late' },
  { status: 'BeingAttended', label: 'Being attended' },
  { status: 'Completed', label: 'Completed' },
  { status: 'NoShow', label: 'No-show' },
  { status: 'Cancelled', label: 'Cancelled' },
];
