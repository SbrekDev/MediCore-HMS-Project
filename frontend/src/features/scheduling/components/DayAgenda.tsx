import { useMemo, useState, type ReactElement } from 'react';
import { Badge, Button, EmptyState } from '../../../components/ui';
import {
  STATUS_LEGEND,
  STATUS_TRANSITIONS,
  isTerminalStatus,
  statusCellTint,
  statusDotColor,
  statusMessageKey,
  statusTone,
} from '../../../components/appointmentStatus';
import { useLanguage } from '../../../i18n/LanguageContext';
import { pad } from '../../booking/components/bookingSchema';
import type { AppointmentListItemDto } from '../../booking/types';
import type { AgendaAvailabilityResponse } from '../../agenda/types';

export interface Slot {
  start: Date;
  end: Date;
  appointment?: AppointmentListItemDto;
}

interface DayAgendaProps {
  agendaName: string | undefined;
  selectedDate: Date;
  availability: AgendaAvailabilityResponse | undefined;
  appointments: AppointmentListItemDto[];
  durationMinutes: number;
  selectedSlot: Slot | null;
  onSelectSlot: (slot: Slot) => void;
  isLoading: boolean;
  movingAppointmentId?: string;
  onCancelAppointment: (id: string) => void;
  onRescheduleAppointment: (appointment: AppointmentListItemDto) => void;
  onSelectStatus?: (id: string, status: string) => void;
  isCancelPending?: boolean;
  isReschedulePending?: boolean;
}

function formatTime(date: Date): string {
  return `${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

function sameDay(a: Date, b: Date): boolean {
  return (
    a.getFullYear() === b.getFullYear() &&
    a.getMonth() === b.getMonth() &&
    a.getDate() === b.getDate()
  );
}

function parseTimeOnDate(timeString: string, base: Date): Date {
  const [hours, minutes, seconds = 0] = timeString.split(':').map(Number);
  return new Date(
    base.getFullYear(),
    base.getMonth(),
    base.getDate(),
    hours,
    minutes,
    seconds
  );
}

function performerLabel(appointment: AppointmentListItemDto): string | null {
  if (appointment.technicianName) return `Téc. ${appointment.technicianName}`;
  if (appointment.professionalName) return `Dr. ${appointment.professionalName}`;
  return null;
}

export function DayAgenda({
  agendaName,
  selectedDate,
  availability,
  appointments,
  durationMinutes,
  selectedSlot,
  onSelectSlot,
  isLoading,
  movingAppointmentId,
  onCancelAppointment,
  onRescheduleAppointment,
  onSelectStatus,
  isCancelPending,
  isReschedulePending,
}: DayAgendaProps): ReactElement {
  const { t } = useLanguage();
  const [confirmingCancelId, setConfirmingCancelId] = useState<string | null>(null);

  const dayStart = useMemo(
    () =>
      new Date(
        selectedDate.getFullYear(),
        selectedDate.getMonth(),
        selectedDate.getDate()
      ),
    [selectedDate]
  );

  const isPastDay = useMemo(() => {
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    return dayStart < today;
  }, [dayStart]);

  const rows = useMemo(() => {
    if (!availability) return [];

    // A cancelled turn no longer occupies its slot: it is freed for a new booking.
    const activeAppointments = appointments.filter(
      (appt) => appt.status !== 'Cancelled'
    );

    const slots: Slot[] = [];

    for (const window of availability.windows) {
      const windowStart = parseTimeOnDate(window.start, dayStart);
      const windowEnd = parseTimeOnDate(window.end, dayStart);
      let cursor = windowStart.getTime();
      const endTime = windowEnd.getTime();
      const step = durationMinutes * 60 * 1000;

      while (cursor < endTime) {
        const slotStart = new Date(cursor);
        const slotEnd = new Date(Math.min(cursor + step, endTime));
        slots.push({ start: slotStart, end: slotEnd });
        cursor += step;
      }
    }

    const matchedAppointments = new Set<string>();

    for (const slot of slots) {
      const appointment = activeAppointments.find((appt) => {
        const apptStart = new Date(appt.start);
        return sameDay(apptStart, dayStart) && apptStart >= slot.start && apptStart < slot.end;
      });
      if (appointment) {
        slot.appointment = appointment;
        matchedAppointments.add(appointment.id);
      }
    }

    const outside = activeAppointments
      .filter((appt) => {
        const apptStart = new Date(appt.start);
        return sameDay(apptStart, dayStart) && !matchedAppointments.has(appt.id);
      })
      .map((appt) => {
        const apptStart = new Date(appt.start);
        return {
          start: apptStart,
          end: new Date(apptStart.getTime() + appt.durationMinutes * 60 * 1000),
          appointment: appt,
        };
      });

    const allRows = [...slots, ...outside];
    allRows.sort((a, b) => a.start.getTime() - b.start.getTime());
    return allRows;
  }, [availability, appointments, durationMinutes, dayStart]);

  const freeCount = rows.filter((row) => !row.appointment).length;
  const occupiedCount = rows.filter((row) => row.appointment).length;

  const windowRange = useMemo(() => {
    if (!availability || availability.windows.length === 0) return t('scheduling.noAvailabilityShort');
    const starts = availability.windows.map((w) => parseTimeOnDate(w.start, dayStart));
    const ends = availability.windows.map((w) => parseTimeOnDate(w.end, dayStart));
    const min = new Date(Math.min(...starts.map((d) => d.getTime())));
    const max = new Date(Math.max(...ends.map((d) => d.getTime())));
    return `${formatTime(min)}–${formatTime(max)}`;
  }, [availability, dayStart, t]);

  if (!agendaName) {
    return (
      <div className="flex flex-1 items-center justify-center">
        <EmptyState>{t('scheduling.selectAgenda')}</EmptyState>
      </div>
    );
  }

  return (
    <div className="flex min-h-0 flex-1 flex-col">
      <div className="flex items-center gap-3 border-b border-line px-4 py-3">
        <div className="min-w-0 flex-1">
          <div className="text-sm font-semibold text-text">{agendaName}</div>
          <div className="text-[11px] text-muted">
            {selectedDate.toLocaleDateString('en-GB', {
              weekday: 'long',
              year: 'numeric',
              month: 'long',
              day: 'numeric',
            })}{' '}
            · {windowRange}
            {availability && ` · max ${availability.maxSobreturnosPerDay} sobreturnos`}
          </div>
          <div className="mt-1 flex flex-wrap gap-x-3 gap-y-0.5">
            {STATUS_LEGEND.map(({ status, label }) => (
              <span
                key={status}
                className="inline-flex items-center gap-1 text-[10px] text-muted"
              >
                <span
                  className="inline-block h-2 w-2 rounded-full"
                  style={{ backgroundColor: statusDotColor(status) }}
                />
                {label}
              </span>
            ))}
          </div>
        </div>
        <div className="flex items-center gap-2">
          <Badge tone="ok">{freeCount} free</Badge>
          <Badge tone="brand">{occupiedCount} booked</Badge>
        </div>
      </div>

      <div className="flex-1 overflow-auto">
        {isLoading && (
          <p className="px-4 py-3 text-[13px] text-muted-2">{t('common.loading')}</p>
        )}

        {!isLoading && rows.length === 0 && (
          <EmptyState>{t('scheduling.noAvailability')}</EmptyState>
        )}

        {!isLoading && rows.length > 0 && (
          <table className="w-full border-collapse text-[13px]">
            <caption className="sr-only">Day agenda for {agendaName}</caption>
            <thead>
              <tr className="border-b border-line bg-canvas text-left text-[11px] font-semibold uppercase tracking-wide text-muted-2">
                <th className="w-24 px-4 py-2">{t('scheduling.time')}</th>
                <th className="w-14 px-4 py-2">{t('scheduling.duration')}</th>
                <th className="px-4 py-2">{t('scheduling.patient')}</th>
                <th className="w-40 px-4 py-2">{t('scheduling.insurerCol')}</th>
                <th className="w-36 px-4 py-2">{t('scheduling.status')}</th>
                <th className="px-4 py-2">{t('scheduling.observationsCol')}</th>
                <th className="w-28 px-4 py-2">{t('scheduling.action')}</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((row, index) => {
                const isSelected =
                  selectedSlot !== null &&
                  row.start.getTime() === selectedSlot.start.getTime();
                const performer = row.appointment
                  ? performerLabel(row.appointment)
                  : null;
                return (
                  <tr
                    key={`${row.start.getTime()}-${index}`}
                    className={`border-b border-line last:border-b-0 hover:bg-canvas ${
                      isSelected ? 'bg-brand-wash' : ''
                    }`}
                  >
                    <td
                      className="px-4 py-2 font-mono text-xs text-text"
                      style={
                        row.appointment
                          ? { backgroundColor: statusCellTint(row.appointment.status) }
                          : undefined
                      }
                    >
                      <span className="flex items-center gap-2">
                        {row.appointment ? (
                          <span
                            title={t(statusMessageKey(row.appointment.status))}
                            aria-label={t(statusMessageKey(row.appointment.status))}
                            className="inline-block h-2.5 w-2.5 shrink-0 rounded-full"
                            style={{
                              backgroundColor: statusDotColor(row.appointment.status),
                            }}
                          />
                        ) : (
                          <span className="inline-block h-2.5 w-2.5 shrink-0 rounded-full bg-line" />
                        )}
                        {formatTime(row.start)}
                      </span>
                    </td>
                    <td className="px-4 py-2 font-mono text-xs text-text">
                      {Math.round((row.end.getTime() - row.start.getTime()) / (60 * 1000))}
                    </td>
                    <td className="px-4 py-2 text-text">
                      {row.appointment ? (
                        <div>
                          <span className="font-semibold">{row.appointment.patientName}</span>
                          {performer && (
                            <span className="block text-[10px] text-muted-2">{performer}</span>
                          )}
                          {row.appointment.isLateCancellation && (
                            <span className="block text-[10px] text-muted-2">
                              Late cancellation
                            </span>
                          )}
                        </div>
                      ) : (
                        <span className="text-muted">—</span>
                      )}
                    </td>
                    <td className="px-4 py-2">
                      {row.appointment ? (
                        <span className="text-[13px] text-text">
                          {row.appointment.insurerName ?? 'Particular'}
                        </span>
                      ) : (
                        <span className="text-muted">—</span>
                      )}
                    </td>
                    <td className="px-4 py-2">
                      {row.appointment ? (
                        <div className="flex flex-col gap-1">
                          {!isTerminalStatus(row.appointment.status) ? (
                            <select
                              value={row.appointment.status}
                              onChange={(event) =>
                                onSelectStatus?.(row.appointment!.id, event.target.value)
                              }
                              className="w-full rounded-control border border-line bg-card px-2 py-1 text-[12px] text-text"
                              aria-label={t('scheduling.changeStatusAria')}
                            >
                              {STATUS_TRANSITIONS.map((option) => (
                                <option key={option.value} value={option.value}>
                                  {t(statusMessageKey(option.value))}
                                </option>
                              ))}
                            </select>
                          ) : (
                            <Badge tone={statusTone(row.appointment.status)}>
                              {t(statusMessageKey(row.appointment.status))}
                            </Badge>
                          )}
                          {row.appointment.isSobreturno && (
                            <Badge tone="warn">{t('scheduling.sobreturno')}</Badge>
                          )}
                        </div>
                      ) : (
                        <Badge tone="ok">{t('scheduling.free')}</Badge>
                      )}
                    </td>
                    <td className="px-4 py-2">
                      {row.appointment?.observations ? (
                        <span className="text-[13px] text-text">
                          {row.appointment.observations}
                        </span>
                      ) : (
                        <span className="text-muted">—</span>
                      )}
                    </td>
                    <td className="w-28 px-4 py-2">
                      {isPastDay ? (
                        <span className="text-[12px] text-muted-2">—</span>
                      ) : row.appointment ? (
                        row.appointment.status !== 'Cancelled' ? (
                          <div className="flex flex-col gap-1">
                            {confirmingCancelId === row.appointment.id ? (
                              <>
                                <Button
                                  type="button"
                                  size="sm"
                                  variant="danger"
                                  disabled={isCancelPending}
                                  onClick={() =>
                                    onCancelAppointment(row.appointment!.id)
                                  }
                                >
                                  {t('scheduling.confirmCancel')}
                                </Button>
                                <Button
                                  type="button"
                                  size="sm"
                                  variant="secondary"
                                  disabled={isCancelPending}
                                  onClick={() => setConfirmingCancelId(null)}
                                >
                                  {t('scheduling.keep')}
                                </Button>
                              </>
                            ) : (
                              <>
                                <Button
                                  type="button"
                                  size="sm"
                                  variant="secondary"
                                  disabled={isCancelPending || isReschedulePending}
                                  onClick={() =>
                                    setConfirmingCancelId(row.appointment!.id)
                                  }
                                >
                                  {t('scheduling.cancel')}
                                </Button>
                                <Button
                                  type="button"
                                  size="sm"
                                  variant="secondary"
                                  disabled={isCancelPending || isReschedulePending}
                                  onClick={() =>
                                    onRescheduleAppointment(row.appointment!)
                                  }
                                >
                                  {t('scheduling.reschedule')}
                                </Button>
                              </>
                            )}
                          </div>
                        ) : null
                      ) : (
                        <Button
                          type="button"
                          size="sm"
                          variant={isSelected ? 'primary' : 'secondary'}
                          onClick={() => onSelectSlot(row)}
                          aria-pressed={isSelected}
                        >
                          {isSelected
                            ? t('scheduling.selected')
                            : movingAppointmentId
                              ? t('scheduling.select')
                              : t('scheduling.schedule')}
                        </Button>
                      )}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        )}
      </div>
    </div>
  );
}
