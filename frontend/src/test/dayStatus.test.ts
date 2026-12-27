import { describe, it, expect } from 'vitest';
import { computeMonthDayStatuses, isDaySelectable } from '../features/scheduling/components/dayStatus';
import type { AgendaExceptionDto, AvailabilityBlockDto } from '../features/agenda/types';
import type { AppointmentListItemDto } from '../features/booking/types';

const BLOCKS: AvailabilityBlockDto[] = [
  { dayOfWeek: 'Monday', start: '08:00', end: '12:00' },
];

const FULL_DAY: AgendaExceptionDto = {
  id: 'exc-1',
  date: '2026-12-14',
  start: null,
  end: null,
  reason: 'Feriado',
};

function appointment(id: string, year: number, month: number, day: number): AppointmentListItemDto {
  return {
    id,
    patientId: 'pat-1',
    patientName: 'Juan Perez',
    professionalId: 'prof-1',
    specialtyId: 'spec-1',
    start: new Date(year, month, day, 9, 0, 0).toISOString(),
    durationMinutes: 30,
    status: 'Confirmed',
    isSobreturno: false,
    isLateCancellation: false,
  };
}

// Monday 08:00–12:00 is 240 minutes = 8 slots of 30 minutes.
const eightBooked = Array.from({ length: 8 }, (_, i) =>
  appointment(`a-${i}`, 2026, 11, 7)
);
const threeBooked = [
  appointment('b-1', 2026, 11, 21),
  appointment('b-2', 2026, 11, 21),
  appointment('b-3', 2026, 11, 21),
];

describe('computeMonthDayStatuses', () => {
  it('marks a full-day exception as holiday', () => {
    const statuses = computeMonthDayStatuses({
      year: 2026,
      month: 11,
      blocks: BLOCKS,
      exceptions: [FULL_DAY],
      appointments: [],
      durationMinutes: 30,
    });

    expect(statuses['2026-12-14']).toBe('holiday');
  });

  it('marks a fully booked day as full', () => {
    const statuses = computeMonthDayStatuses({
      year: 2026,
      month: 11,
      blocks: BLOCKS,
      exceptions: [],
      appointments: eightBooked,
      durationMinutes: 30,
    });

    expect(statuses['2026-12-07']).toBe('full');
  });

  it('marks a day with free slots as available', () => {
    const statuses = computeMonthDayStatuses({
      year: 2026,
      month: 11,
      blocks: BLOCKS,
      exceptions: [],
      appointments: threeBooked,
      durationMinutes: 30,
    });

    expect(statuses['2026-12-21']).toBe('available');
  });

  it('marks a day with no weekly block as none', () => {
    const statuses = computeMonthDayStatuses({
      year: 2026,
      month: 11,
      blocks: BLOCKS,
      exceptions: [],
      appointments: [],
      durationMinutes: 30,
    });

    // 2026-12-13 is a Sunday; only Monday has a block.
    expect(statuses['2026-12-13']).toBe('none');
  });

  it('ignores cancelled appointments when counting bookings', () => {
    const withCancelled = [
      ...eightBooked.slice(0, 7),
      { ...appointment('cancelled', 2026, 11, 7), status: 'Cancelled' },
    ];

    const statuses = computeMonthDayStatuses({
      year: 2026,
      month: 11,
      blocks: BLOCKS,
      exceptions: [],
      appointments: withCancelled,
      durationMinutes: 30,
    });

    // 7 confirmed + 1 cancelled is still one free slot.
    expect(statuses['2026-12-07']).toBe('available');
  });
});

function midnight(year: number, month: number, day: number): Date {
  return new Date(year, month, day);
}

describe('isDaySelectable', () => {
  const today = midnight(2026, 11, 27);
  const windowEnd = midnight(2027, 0, 31); // today + 35 days

  it('selects the current day even when it has no availability', () => {
    expect(
      isDaySelectable({
        date: today,
        today,
        windowEnd,
        status: 'none',
        isCurrentMonth: true,
      })
    ).toBe(true);
  });

  it('selects the current day when it is available', () => {
    expect(
      isDaySelectable({
        date: today,
        today,
        windowEnd,
        status: 'available',
        isCurrentMonth: true,
      })
    ).toBe(true);
  });

  it('selects a past day regardless of status', () => {
    expect(
      isDaySelectable({
        date: midnight(2026, 11, 20),
        today,
        windowEnd,
        status: 'none',
        isCurrentMonth: true,
      })
    ).toBe(true);
  });

  it('selects a future in-window day that is available', () => {
    expect(
      isDaySelectable({
        date: midnight(2026, 11, 30),
        today,
        windowEnd,
        status: 'available',
        isCurrentMonth: true,
      })
    ).toBe(true);
  });

  it('does not select a future in-window day that is full', () => {
    expect(
      isDaySelectable({
        date: midnight(2026, 11, 30),
        today,
        windowEnd,
        status: 'full',
        isCurrentMonth: true,
      })
    ).toBe(false);
  });

  it('does not select a future day beyond the booking window', () => {
    expect(
      isDaySelectable({
        date: midnight(2027, 1, 2),
        today,
        windowEnd,
        status: 'available',
        isCurrentMonth: true,
      })
    ).toBe(false);
  });

  it('does not select a day outside the current month', () => {
    expect(
      isDaySelectable({
        date: midnight(2026, 10, 30),
        today,
        windowEnd,
        status: 'available',
        isCurrentMonth: false,
      })
    ).toBe(false);
  });
});
