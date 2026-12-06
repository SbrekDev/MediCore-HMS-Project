import { useMemo, type ReactElement } from 'react';
import type { AgendaExceptionDto } from '../../agenda/types';

interface MonthCalendarProps {
  selectedDate: Date;
  onSelectDate: (date: Date) => void;
  exceptions: AgendaExceptionDto[];
}

const DAYS: string[] = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];

function daysInMonth(year: number, month: number): number {
  return new Date(year, month + 1, 0).getDate();
}

function toDateString(date: Date): string {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
}

function isSameDay(a: Date, b: Date): boolean {
  return (
    a.getFullYear() === b.getFullYear() &&
    a.getMonth() === b.getMonth() &&
    a.getDate() === b.getDate()
  );
}

export function MonthCalendar({
  selectedDate,
  onSelectDate,
  exceptions,
}: MonthCalendarProps): ReactElement {
  const exceptionDates = useMemo(() => {
    const set = new Set<string>();
    for (const exc of exceptions) {
      set.add(exc.date);
    }
    return set;
  }, [exceptions]);

  const year = selectedDate.getFullYear();
  const month = selectedDate.getMonth();
  const firstDayOfWeek = new Date(year, month, 1).getDay();
  const totalDays = daysInMonth(year, month);
  const today = new Date();

  const days = useMemo(() => {
    const items: {
      date: Date;
      currentMonth: boolean;
      dateString: string;
    }[] = [];
    const prevMonthDays = daysInMonth(year, month - 1);

    for (let i = firstDayOfWeek - 1; i >= 0; i--) {
      const date = new Date(year, month - 1, prevMonthDays - i);
      items.push({ date, currentMonth: false, dateString: toDateString(date) });
    }

    for (let i = 1; i <= totalDays; i++) {
      const date = new Date(year, month, i);
      items.push({ date, currentMonth: true, dateString: toDateString(date) });
    }

    const remaining = (7 - (items.length % 7)) % 7;
    for (let i = 1; i <= remaining; i++) {
      const date = new Date(year, month + 1, i);
      items.push({ date, currentMonth: false, dateString: toDateString(date) });
    }

    return items;
  }, [year, month, firstDayOfWeek, totalDays]);

  function changeMonth(offset: number): void {
    const next = new Date(year, month + offset, 1);
    onSelectDate(next);
  }

  const monthLabel = selectedDate.toLocaleDateString('en-GB', {
    month: 'long',
    year: 'numeric',
  });

  return (
    <div>
      <div className="mb-2 flex items-center justify-between">
        <span className="text-xs font-semibold capitalize text-text">{monthLabel}</span>
        <span className="flex gap-1">
          <button
            type="button"
            aria-label="Previous month"
            onClick={() => changeMonth(-1)}
            className="grid h-6 w-6 place-items-center rounded-[7px] border border-line-strong bg-card text-muted hover:bg-canvas"
          >
            ‹
          </button>
          <button
            type="button"
            aria-label="Next month"
            onClick={() => changeMonth(1)}
            className="grid h-6 w-6 place-items-center rounded-[7px] border border-line-strong bg-card text-muted hover:bg-canvas"
          >
            ›
          </button>
        </span>
      </div>

      <div className="grid grid-cols-7 gap-1" role="grid" aria-label="Month calendar">
        {DAYS.map((day) => (
          <span
            key={day}
            className="pb-1 text-center text-[10px] font-semibold uppercase tracking-wide text-muted-2"
            role="columnheader"
          >
            {day}
          </span>
        ))}
        {days.map((item, index) => {
          const selected = isSameDay(item.date, selectedDate);
          const hasException = exceptionDates.has(item.dateString);
          const isToday = isSameDay(item.date, today);
          const label = item.date.toLocaleDateString('en-GB', {
            day: 'numeric',
            month: 'long',
          });

          return (
            <button
              key={index}
              type="button"
              role="gridcell"
              aria-label={`${label}${hasException ? ', exception' : ''}`}
              aria-current={selected ? 'date' : undefined}
              onClick={() => onSelectDate(item.date)}
              className={`h-7 rounded-md text-xs font-medium transition-colors ${
                selected
                  ? 'bg-brand font-bold text-white'
                  : hasException
                    ? 'bg-[repeating-linear-gradient(135deg,var(--color-neutral-wash)_0_2px,var(--color-card)_2px_4px)] text-muted'
                    : item.currentMonth
                      ? 'bg-canvas text-text hover:border-line-strong'
                      : 'bg-transparent text-muted-2'
              } ${isToday && !selected ? 'ring-1 ring-brand' : ''}`}
            >
              {item.date.getDate()}
            </button>
          );
        })}
      </div>

      <div className="mt-2 flex gap-3 text-[10px] text-muted">
        <span className="inline-flex items-center gap-1.5">
          <span className="inline-block h-2.5 w-2.5 rounded-[3px] bg-canvas" />
          Working day
        </span>
        <span className="inline-flex items-center gap-1.5">
          <span className="inline-block h-2.5 w-2.5 rounded-[3px] bg-[repeating-linear-gradient(135deg,var(--color-neutral-wash)_0_2px,var(--color-card)_2px_4px)]" />
          Exception
        </span>
        <span className="inline-flex items-center gap-1.5">
          <span className="inline-block h-2.5 w-2.5 rounded-[3px] bg-brand" />
          Selected
        </span>
      </div>
    </div>
  );
}
