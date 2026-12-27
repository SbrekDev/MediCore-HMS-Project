import type { AgendaExceptionDto, AvailabilityBlockDto } from '../../agenda/types';
import type { AppointmentListItemDto } from '../../booking/types';

export type DayStatus = 'holiday' | 'full' | 'available' | 'none';

const DAY_NAMES = [
  'Sunday',
  'Monday',
  'Tuesday',
  'Wednesday',
  'Thursday',
  'Friday',
  'Saturday',
] as const;

function toDateString(date: Date): string {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
}

function minutesBetween(start: string, end: string): number {
  const [sh, sm] = start.split(':').map(Number);
  const [eh, em] = end.split(':').map(Number);
  return eh * 60 + em - (sh * 60 + sm);
}

/**
 * Derives the bookability colour of every day in a month for a named agenda:
 * - `holiday`  — a full-day exception (feriado).
 * - `none`     — the agenda has no availability that day (no weekly block, or the
 *                partial exceptions consume the whole block).
 * - `full`     — the day's normal capacity is already booked.
 * - `available`— at least one normal slot remains.
 *
 * The capacity is the agenda's weekly blocks (minus partial exceptions) divided by the
 * requested duration, matching the scheduler's normal-capacity semantics.
 */
export function computeMonthDayStatuses(params: {
  year: number;
  month: number;
  blocks: AvailabilityBlockDto[];
  exceptions: AgendaExceptionDto[];
  appointments: AppointmentListItemDto[];
  durationMinutes: number;
}): Record<string, DayStatus> {
  const { year, month, blocks, exceptions, appointments, durationMinutes } = params;

  const blockMinutesByDay: Record<string, number> = {};
  for (const block of blocks) {
    blockMinutesByDay[block.dayOfWeek] =
      (blockMinutesByDay[block.dayOfWeek] ?? 0) + minutesBetween(block.start, block.end);
  }

  const fullDayDates = new Set<string>();
  const partialMinutesByDate: Record<string, number> = {};
  for (const exc of exceptions) {
    if (exc.start && exc.end) {
      partialMinutesByDate[exc.date] =
        (partialMinutesByDate[exc.date] ?? 0) + minutesBetween(exc.start, exc.end);
    } else {
      fullDayDates.add(exc.date);
    }
  }

  const bookedByDate: Record<string, number> = {};
  for (const appt of appointments) {
    if (appt.status === 'Cancelled') continue;
    const key = toDateString(new Date(appt.start));
    bookedByDate[key] = (bookedByDate[key] ?? 0) + 1;
  }

  const effectiveDuration = durationMinutes > 0 ? durationMinutes : 30;
  const totalDays = new Date(year, month + 1, 0).getDate();
  const statuses: Record<string, DayStatus> = {};

  for (let day = 1; day <= totalDays; day++) {
    const date = new Date(year, month, day);
    const key = toDateString(date);

    if (fullDayDates.has(key)) {
      statuses[key] = 'holiday';
      continue;
    }

    const dayName = DAY_NAMES[date.getDay()];
    let capacityMinutes = blockMinutesByDay[dayName] ?? 0;
    capacityMinutes -= partialMinutesByDate[key] ?? 0;
    if (capacityMinutes < 0) capacityMinutes = 0;

    const capacity = Math.floor(capacityMinutes / effectiveDuration);
    if (capacity <= 0) {
      statuses[key] = 'none';
      continue;
    }

    statuses[key] = (bookedByDate[key] ?? 0) >= capacity ? 'full' : 'available';
  }

  return statuses;
}

/**
 * A day is clickable in the calendar to view it when it is the current day or a
 * past day (so the agenda can still be inspected), or a future day inside the
 * booking window that has availability. Future days that are full or have no
 * availability, and days outside the window, stay non-clickable.
 */
export function isDaySelectable(params: {
  date: Date;
  today: Date;
  windowEnd: Date;
  status: DayStatus;
  isCurrentMonth: boolean;
}): boolean {
  const { date, today, windowEnd, status, isCurrentMonth } = params;
  const inWindow = date >= today && date <= windowEnd;
  return isCurrentMonth && ((status === 'available' && inWindow) || date <= today);
}
