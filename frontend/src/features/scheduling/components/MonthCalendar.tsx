import { useMemo, type ReactElement } from 'react';
import { isDaySelectable, type DayStatus } from './dayStatus';
import { useLanguage } from '../../../i18n/LanguageContext';

interface MonthCalendarProps {
  selectedDate: Date;
  onSelectDate: (date: Date) => void;
  dayStatuses: Record<string, DayStatus>;
  bookingWindowDays: number;
}

const DAYS_EN: string[] = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];
const DAYS_ES: string[] = ['Dom', 'Lun', 'Mar', 'Mié', 'Jue', 'Vie', 'Sáb'];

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
  dayStatuses,
  bookingWindowDays,
}: MonthCalendarProps): ReactElement {
  const { t, language } = useLanguage();
  const weekdayLabels = language === 'es' ? DAYS_ES : DAYS_EN;
  const locale = language === 'es' ? 'es-AR' : 'en-GB';
  const year = selectedDate.getFullYear();
  const month = selectedDate.getMonth();
  const firstDayOfWeek = new Date(year, month, 1).getDay();
  const totalDays = daysInMonth(year, month);

  const today = useMemo(() => {
    const now = new Date();
    now.setHours(0, 0, 0, 0);
    return now;
  }, []);

  const windowEnd = useMemo(() => {
    const end = new Date(today);
    end.setDate(today.getDate() + bookingWindowDays);
    return end;
  }, [today, bookingWindowDays]);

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

  const monthLabel = selectedDate.toLocaleDateString(locale, {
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
            aria-label={t('month.prev')}
            onClick={() => changeMonth(-1)}
            className="grid h-6 w-6 place-items-center rounded-[7px] border border-line-strong bg-card text-muted hover:bg-canvas"
          >
            ‹
          </button>
          <button
            type="button"
            aria-label={t('month.next')}
            onClick={() => changeMonth(1)}
            className="grid h-6 w-6 place-items-center rounded-[7px] border border-line-strong bg-card text-muted hover:bg-canvas"
          >
            ›
          </button>
        </span>
      </div>

      <div className="grid grid-cols-7 gap-1" role="grid" aria-label={t('month.calendar')}>
        {weekdayLabels.map((day) => (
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
          const isToday = isSameDay(item.date, today);
          const status = dayStatuses[item.dateString];
          const isSelectable = isDaySelectable({
            date: item.date,
            today,
            windowEnd,
            status,
            isCurrentMonth: item.currentMonth,
          });
          const label = item.date.toLocaleDateString('en-GB', {
            day: 'numeric',
            month: 'long',
          });

          let tone = 'bg-transparent text-muted-2';
          if (selected) {
            tone = 'bg-brand font-bold text-white';
          } else if (!item.currentMonth) {
            tone = 'bg-transparent text-muted-2';
          } else if (item.date < today) {
            tone = 'bg-past-wash text-past';
          } else if (item.date > windowEnd) {
            tone = 'bg-neutral-wash text-muted';
          } else if (status === 'available') {
            tone = 'bg-ok-wash text-ok';
          } else if (status === 'full') {
            tone = 'bg-danger-wash text-danger';
          } else if (status === 'holiday') {
            tone = 'bg-holiday-wash text-holiday';
          }

          const base = `h-7 rounded-md text-xs font-medium transition-colors ${tone}`;
          const ring = isToday && !selected ? 'ring-1 ring-brand' : '';
          const ariaLabel = `${label}${selected ? ', selected' : ''}${status ? `, ${status}` : ''}`;

          if (isSelectable || selected) {
            return (
              <button
                key={index}
                type="button"
                role="gridcell"
                aria-label={ariaLabel}
                aria-current={selected ? 'date' : undefined}
                onClick={() => onSelectDate(item.date)}
                className={`${base} ${ring}`}
              >
                {item.date.getDate()}
              </button>
            );
          }

          return (
            <span
              key={index}
              role="gridcell"
              aria-label={ariaLabel}
              className={`grid place-items-center ${base} ${ring}`}
            >
              {item.date.getDate()}
            </span>
          );
        })}
      </div>

      <div className="mt-2 flex flex-wrap gap-3 text-[10px] text-muted">
        <span className="inline-flex items-center gap-1.5">
          <span className="inline-block h-2.5 w-2.5 rounded-[3px] bg-ok" />
          {t('scheduling.available')}
        </span>
        <span className="inline-flex items-center gap-1.5">
          <span className="inline-block h-2.5 w-2.5 rounded-[3px] bg-danger" />
          {t('scheduling.full')}
        </span>
        <span className="inline-flex items-center gap-1.5">
          <span className="inline-block h-2.5 w-2.5 rounded-[3px] bg-holiday" />
          {t('scheduling.holiday')}
        </span>
        <span className="inline-flex items-center gap-1.5">
          <span className="inline-block h-2.5 w-2.5 rounded-[3px] bg-past" />
          {t('scheduling.past')}
        </span>
        <span className="inline-flex items-center gap-1.5">
          <span className="inline-block h-2.5 w-2.5 rounded-[3px] bg-muted" />
          {t('scheduling.notEnabled')}
        </span>
        <span className="inline-flex items-center gap-1.5">
          <span className="inline-block h-2.5 w-2.5 rounded-[3px] bg-brand" />
          {t('scheduling.selectedLegend')}
        </span>
      </div>
    </div>
  );
}
