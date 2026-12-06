import {
  useDeferredValue,
  useMemo,
  useState,
  type ReactElement,
} from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Alert,
  Badge,
  Button,
  Card,
  Checkbox,
  Field,
  Input,
  Select,
} from '../../../components/ui';
import { getProfessionals, getSpecialties } from '../../professionals/api';
import { getAgenda } from '../../agenda/api';
import { searchPatients } from '../../patients/api';
import { getInsurers } from '../../insurers/api';
import {
  cancelAppointment,
  createAppointment,
  getAvailability,
  listAppointments,
  rescheduleAppointment,
} from '../../booking/api';
import { describeBookingError } from '../../booking/errors';
import {
  pad,
  toDayRangeStrings,
  toLocalInstantString,
} from '../../booking/components/bookingSchema';
import { MonthCalendar } from '../components/MonthCalendar';
import { DayAgenda, type Slot } from '../components/DayAgenda';
import { PatientFileDialog } from '../../patients/components/PatientFileDialog';
import { NewPatientDialog } from '../components/NewPatientDialog';
import { useSession } from '../../../auth/session';
import type { SpecialtyDto, ProfessionalDto } from '../../professionals/types';
import type { PatientDto } from '../../patients/types';
import type { AppointmentListItemDto } from '../../booking/types';

function toDateString(date: Date): string {
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

function calculateAge(birthDate: string): number {
  const birth = new Date(birthDate);
  const today = new Date();
  let age = today.getFullYear() - birth.getFullYear();
  const monthDiff = today.getMonth() - birth.getMonth();
  if (monthDiff < 0 || (monthDiff === 0 && today.getDate() < birth.getDate())) {
    age--;
  }
  return age;
}

function initials(name: string): string {
  const parts = name.trim().split(/\s+/);
  const first = parts[0]?.[0] ?? '';
  const last = parts.length > 1 ? parts[parts.length - 1][0] : '';
  return `${first}${last}`.toUpperCase();
}

function errorMessage(error: unknown, fallback: string): string {
  const data = (error as { response?: { data?: { message?: string } } } | undefined)
    ?.response?.data;
  return data?.message ?? fallback;
}

function SearchIcon({ className }: { className?: string }): ReactElement {
  return (
    <svg
      viewBox="0 0 24 24"
      className={className}
      aria-hidden="true"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.8"
      strokeLinecap="round"
      strokeLinejoin="round"
    >
      <circle cx="11" cy="11" r="6.5" />
      <path d="m16 16 4.5 4.5" />
    </svg>
  );
}

export function SchedulingPage(): ReactElement {
  const queryClient = useQueryClient();
  const session = useSession();
  const isAdmin = session?.roles.includes('Admin') ?? false;
  const [selectedSpecialtyId, setSelectedSpecialtyId] = useState('');
  const [selectedProfessionalId, setSelectedProfessionalId] = useState('');
  const [selectedDate, setSelectedDate] = useState<Date>(new Date());
  const [proSearch, setProSearch] = useState('');
  const [patientQuery, setPatientQuery] = useState('');
  const deferredPatientQuery = useDeferredValue(patientQuery);
  const [selectedPatient, setSelectedPatient] = useState<PatientDto | null>(null);
  const [selectedInsurerId, setSelectedInsurerId] = useState('');
  const [selectedSlot, setSelectedSlot] = useState<Slot | null>(null);
  const [isSobreturno, setIsSobreturno] = useState(false);
  const [serverError, setServerError] = useState<string | null>(null);
  const [bookingWarning, setBookingWarning] = useState<{
    message: string;
  } | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const [movingAppointment, setMovingAppointment] =
    useState<AppointmentListItemDto | null>(null);

  const [newPatientDialogOpen, setNewPatientDialogOpen] = useState(false);
  const [patientFileDialogOpen, setPatientFileDialogOpen] = useState(false);

  const dateString = useMemo(() => toDateString(selectedDate), [selectedDate]);

  const { data: specialties = [], isLoading: isLoadingSpecialties } = useQuery<
    SpecialtyDto[]
  >({
    queryKey: ['specialties'],
    queryFn: getSpecialties,
  });

  const { data: professionals = [], isLoading: isLoadingProfessionals } = useQuery<
    ProfessionalDto[]
  >({
    queryKey: ['professionals'],
    queryFn: getProfessionals,
  });

  const { data: insurers = [] } = useQuery({
    queryKey: ['insurers'],
    queryFn: getInsurers,
  });

  const {
    data: agenda,
    isLoading: isLoadingAgenda,
    isError: isAgendaError,
    error: agendaError,
  } = useQuery({
    queryKey: ['agenda', selectedProfessionalId],
    queryFn: () => getAgenda(selectedProfessionalId),
    enabled: selectedProfessionalId !== '',
  });

  const {
    data: availability,
    isLoading: isLoadingAvailability,
    isError: isAvailabilityError,
    error: availabilityError,
  } = useQuery({
    queryKey: ['availability', selectedProfessionalId, dateString],
    queryFn: () => getAvailability(selectedProfessionalId, dateString),
    enabled: selectedProfessionalId !== '',
  });

  const {
    data: appointments = [],
    isLoading: isLoadingAppointments,
    isError: isAppointmentsError,
    error: appointmentsError,
  } = useQuery({
    queryKey: ['appointments', dateString, selectedProfessionalId],
    queryFn: () => {
      const range = toDayRangeStrings(dateString);
      return listAppointments({
        from: range.from,
        to: range.to,
        professionalId: selectedProfessionalId,
      });
    },
    enabled: selectedProfessionalId !== '',
  });

  const {
    data: patientsResult = [],
    isLoading: isPatientsLoading,
    isError: isPatientsError,
    error: patientsError,
  } = useQuery({
    queryKey: ['patients', 'search', deferredPatientQuery],
    queryFn: () => searchPatients(deferredPatientQuery),
    enabled: deferredPatientQuery.length > 0,
  });

  const selectedSpecialty = useMemo(
    () => specialties.find((s) => s.id === selectedSpecialtyId),
    [specialties, selectedSpecialtyId]
  );

  const selectedProfessional = useMemo(
    () => professionals.find((p) => p.id === selectedProfessionalId),
    [professionals, selectedProfessionalId]
  );

  // The booking contract carries no duration: the server derives it from the specialty, so the
  // grid must project exactly that length instead of offering a field that would be ignored.
  const durationMinutes = selectedSpecialty?.defaultDurationMinutes ?? 30;

  const filteredProfessionals = useMemo(() => {
    const query = proSearch.trim().toLowerCase();
    if (query === '') return professionals;
    return professionals.filter((p) => {
      const name = `${p.firstName} ${p.lastName}`.toLowerCase();
      return (
        name.includes(query) || p.nationalLicenseMN.toLowerCase().includes(query)
      );
    });
  }, [professionals, proSearch]);

  const upcomingExceptions = useMemo(() => {
    if (!agenda) return [];
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    return agenda.exceptions
      .filter((exc) => new Date(exc.date) >= today)
      .sort((a, b) => new Date(a.date).getTime() - new Date(b.date).getTime());
  }, [agenda]);

  const book = useMutation({
    mutationFn: createAppointment,
    onSuccess: () => {
      setServerError(null);
      setBookingWarning(null);
      setSuccessMessage(null);
      setSelectedSlot(null);
      queryClient.invalidateQueries({
        queryKey: ['appointments', dateString, selectedProfessionalId],
      });
      queryClient.invalidateQueries({
        queryKey: ['availability', selectedProfessionalId, dateString],
      });
    },
    onError: (error) => {
      setSuccessMessage(null);
      const message = describeBookingError(
        error,
        'Unable to save the appointment. Please try again.'
      );
      const response = (error as {
        response?: { status?: number; data?: { code?: string } };
      } | undefined)?.response;

      const capCode = response?.data?.code;
      const isOverridableRule =
        capCode === 'Appointment.InsurerDailyCapExceeded' ||
        capCode === 'Appointment.FirstTimeDailyCapExceeded' ||
        capCode === 'Appointment.FirstTimeTimeBlockNotAllowed' ||
        capCode === 'Appointment.InsurerTimeBlockNotAllowed';

      if (isAdmin && response?.status === 409 && isOverridableRule) {
        setServerError(null);
        setBookingWarning({ message });
        return;
      }

      setBookingWarning(null);
      setServerError(message);
    },
  });

  const cancel = useMutation({
    mutationFn: cancelAppointment,
    onSuccess: (data) => {
      setServerError(null);
      setSuccessMessage(
        data.isLateCancellation
          ? 'Appointment cancelled. A late-cancellation penalty applies.'
          : 'Appointment cancelled.'
      );
      queryClient.invalidateQueries({
        queryKey: ['appointments', dateString, selectedProfessionalId],
      });
      queryClient.invalidateQueries({
        queryKey: ['availability', selectedProfessionalId, dateString],
      });
    },
    onError: (error) => {
      setSuccessMessage(null);
      setServerError(
        describeBookingError(
          error,
          errorMessage(error, 'Unable to cancel the appointment. Please try again.')
        )
      );
    },
  });

  const reschedule = useMutation({
    mutationFn: ({ id, start }: { id: string; start: string }) =>
      rescheduleAppointment(id, { start }),
    onSuccess: () => {
      setServerError(null);
      setSuccessMessage('Appointment rescheduled.');
      setMovingAppointment(null);
      setSelectedSlot(null);
      queryClient.invalidateQueries({
        queryKey: ['appointments', dateString, selectedProfessionalId],
      });
      queryClient.invalidateQueries({
        queryKey: ['availability', selectedProfessionalId, dateString],
      });
    },
    onError: (error) => {
      setSuccessMessage(null);
      setServerError(
        describeBookingError(
          error,
          errorMessage(
            error,
            'Unable to reschedule the appointment. Please try again.'
          )
        )
      );
    },
  });

  const canBook =
    selectedPatient !== null &&
    selectedSlot !== null &&
    selectedSpecialtyId !== '' &&
    selectedProfessionalId !== '';

  const isRescheduling = movingAppointment !== null;

  const actionHint = useMemo(() => {
    if (isRescheduling) {
      return selectedSlot === null
        ? 'Select a new time slot'
        : 'Ready to move';
    }
    if (selectedProfessionalId === '') return 'Select a professional';
    if (selectedSpecialtyId === '') return 'Select a specialty';
    if (selectedPatient === null) return 'Select a patient';
    if (selectedSlot === null) return 'Select a time slot';
    return 'Ready to book';
  }, [
    isRescheduling,
    selectedPatient,
    selectedSlot,
    selectedSpecialtyId,
    selectedProfessionalId,
  ]);

  function handleSelectProfessional(id: string): void {
    setSelectedProfessionalId((current) => {
      const next = current === id ? '' : id;
      if (next !== current) {
        setSelectedSlot(null);
        setMovingAppointment(null);
      }
      return next;
    });
  }

  function handleSelectDate(date: Date): void {
    setSelectedDate(date);
    setSelectedSlot(null);
    setMovingAppointment(null);
  }

  function handleSelectPatient(patient: PatientDto): void {
    setSelectedPatient(patient);
    setSelectedInsurerId(patient.activeCoverage?.insurerId ?? '');
    setPatientQuery('');
  }

  function handleBook(): void {
    if (!canBook || !selectedSlot || !selectedPatient) return;
    setServerError(null);
    setBookingWarning(null);
    book.mutate({
      patientId: selectedPatient.id,
      professionalId: selectedProfessionalId,
      specialtyId: selectedSpecialtyId,
      start: toLocalInstantString(selectedSlot.start),
      isSobreturno,
      insurerId: selectedInsurerId === '' ? null : selectedInsurerId,
      overrideBookingRules: false,
    });
  }

  function handleBookWithOverride(): void {
    if (!bookingWarning || book.isPending) return;
    setServerError(null);
    setBookingWarning(null);
    if (!selectedSlot || !selectedPatient) return;
    book.mutate({
      patientId: selectedPatient.id,
      professionalId: selectedProfessionalId,
      specialtyId: selectedSpecialtyId,
      start: toLocalInstantString(selectedSlot.start),
      isSobreturno,
      insurerId: selectedInsurerId === '' ? null : selectedInsurerId,
      overrideBookingRules: true,
    });
  }

  function handleCancelAppointment(id: string): void {
    cancel.mutate(id);
  }

  function handleStartReschedule(appointment: AppointmentListItemDto): void {
    setMovingAppointment(appointment);
    setSelectedSlot(null);
    setServerError(null);
    setSuccessMessage(null);
  }

  function handleReschedule(): void {
    if (!movingAppointment || !selectedSlot) return;
    reschedule.mutate({
      id: movingAppointment.id,
      start: toLocalInstantString(selectedSlot.start),
    });
  }

  function handleClearReschedule(): void {
    setMovingAppointment(null);
    setSelectedSlot(null);
  }

  return (
    <div data-testid="scheduling-page" className="flex h-full flex-col gap-4">
      {serverError && <Alert>{serverError}</Alert>}
      {bookingWarning && (
        <Alert>
          <span className="flex flex-wrap items-center gap-3">
            <span className="flex-1">{bookingWarning.message}</span>
            <Button
              type="button"
              size="sm"
              variant="secondary"
              disabled={book.isPending}
              onClick={handleBookWithOverride}
            >
              Book anyway
            </Button>
          </span>
        </Alert>
      )}
      {successMessage && <Alert tone="info">{successMessage}</Alert>}

      <div className="grid min-h-0 flex-1 grid-cols-[390px_1fr] gap-4">
        {/* Left panel: context and availability */}
        <Card className="flex flex-col overflow-hidden">
          {/* Specialty */}
          <div className="border-b border-line px-4 py-3.5">
            <Field
              label="Specialty"
              htmlFor="scheduling-specialty"
              hint="The duration comes from the specialty and is fixed for this booking."
            >
              <Select
                id="scheduling-specialty"
                value={selectedSpecialtyId}
                disabled={isLoadingSpecialties}
                onChange={(event) => {
                  setSelectedSpecialtyId(event.target.value);
                }}
              >
                <option value="">Select a specialty</option>
                {specialties.map((specialty) => (
                  <option key={specialty.id} value={specialty.id}>
                    {specialty.name} — {specialty.code} ·{' '}
                    {specialty.defaultDurationMinutes} min default
                  </option>
                ))}
              </Select>
            </Field>
            {isLoadingSpecialties && (
              <p className="mt-2 text-[13px] text-muted-2">Loading specialties…</p>
            )}
          </div>

          {/* Professionals */}
          <div className="flex min-h-0 flex-1 flex-col border-b border-line px-4 py-3.5">
            <div className="mb-2 flex items-center justify-between">
              <span className="text-xs font-semibold uppercase tracking-wide text-muted">
                Professionals
              </span>
              <span className="text-[11px] text-muted-2">
                {filteredProfessionals.length}
              </span>
            </div>
            <Field
              label="Search"
              htmlFor="scheduling-pro-search"
              hint="Search by name or national licence on the loaded list."
            >
              <Input
                id="scheduling-pro-search"
                type="search"
                value={proSearch}
                onChange={(event) => setProSearch(event.target.value)}
                placeholder="Name, surname or licence"
              />
            </Field>

            {isLoadingProfessionals && (
              <p className="mt-3 text-[13px] text-muted-2">Loading professionals…</p>
            )}

            <div className="mt-2 flex-1 overflow-auto">
              {filteredProfessionals.map((professional) => {
                const pressed = selectedProfessionalId === professional.id;
                const provincial = professional.provincialLicenses[0];
                return (
                  <button
                    key={professional.id}
                    type="button"
                    aria-pressed={pressed}
                    onClick={() => handleSelectProfessional(professional.id)}
                    className={`grid w-full grid-cols-[1fr_auto] gap-x-2 gap-y-0.5 border-b border-line px-3 py-2 text-left transition-colors last:border-b-0 ${
                      pressed
                        ? 'bg-brand-wash shadow-[inset_3px_0_0_var(--color-brand)]'
                        : 'hover:bg-canvas'
                    }`}
                  >
                    <span className="text-[13px] font-semibold text-text">
                      {professional.lastName.toUpperCase()},{' '}
                      {professional.firstName}
                    </span>
                    <span className="text-right font-mono text-[11px] text-muted">
                      MN {professional.nationalLicenseMN}
                    </span>
                    {provincial && (
                      <span className="col-span-2 text-[11px] text-muted">
                        {provincial.number} · {provincial.province}
                      </span>
                    )}
                  </button>
                );
              })}

              {filteredProfessionals.length === 0 &&
                !isLoadingProfessionals &&
                (proSearch ? (
                  <p className="py-5 text-center text-[13px] text-muted-2">
                    No professionals match &ldquo;{proSearch}&rdquo;.
                  </p>
                ) : (
                  <p className="py-5 text-center text-[13px] text-muted-2">
                    No professionals available.
                  </p>
                ))}
            </div>
          </div>

          {/* Calendar */}
          <div className="border-b border-line px-4 py-3.5">
            {selectedProfessionalId === '' ? (
              <p className="text-[13px] text-muted">
                Select a professional to see the calendar.
              </p>
            ) : isLoadingAgenda ? (
              <p className="text-[13px] text-muted-2">Loading calendar…</p>
            ) : agenda ? (
              <MonthCalendar
                selectedDate={selectedDate}
                onSelectDate={handleSelectDate}
                exceptions={agenda.exceptions}
              />
            ) : null}
          </div>

          {/* Observaciones: the professional's own instructions for whoever books */}
          {availability?.bookingNotes && (
            <div className="border-b border-line px-4 py-3.5">
              <h3 className="mb-1.5 text-[12px] font-semibold uppercase tracking-wide text-muted">
                Observaciones
              </h3>
              <p className="whitespace-pre-wrap text-[13px] text-text">
                {availability.bookingNotes}
              </p>
            </div>
          )}

          {/* Exceptions */}
          <div className="px-4 py-3.5">
            {isAgendaError && (
              <Alert>
                {errorMessage(
                  agendaError,
                  'Unable to load agenda exceptions. Please try again.'
                )}
              </Alert>
            )}
            {agenda && (
              <>
                <div className="mb-2 flex items-center justify-between">
                  <span className="text-xs font-semibold uppercase tracking-wide text-muted">
                    Agenda exceptions
                  </span>
                  <span className="text-[11px] text-muted-2">upcoming</span>
                </div>
                {upcomingExceptions.length > 0 ? (
                  <div className="flex flex-col gap-2">
                    {upcomingExceptions.map((exc) => {
                      const date = new Date(exc.date);
                      const windowText =
                        exc.start && exc.end
                          ? `${exc.start.slice(0, 5)}–${exc.end.slice(0, 5)}`
                          : 'All day';
                      return (
                        <div
                          key={exc.id}
                          className="flex items-start gap-2 text-xs"
                        >
                          <span className="font-mono text-text">
                            {date.toLocaleDateString('en-GB', {
                              day: '2-digit',
                              month: '2-digit',
                            })}
                          </span>
                          <span className="text-muted">
                            {windowText} · {exc.reason}
                          </span>
                        </div>
                      );
                    })}
                  </div>
                ) : (
                  <p className="text-[13px] text-muted-2">No upcoming exceptions.</p>
                )}
                <p className="mt-2 border-t border-dashed border-line pt-2 text-[11px] text-muted">
                  Max sobreturnos per day:{" "}
                  <b>{agenda.maxSobreturnosPerDay}</b>
                </p>
              </>
            )}
          </div>
        </Card>

        {/* Right panel: patient and day agenda */}
        <Card className="flex flex-col overflow-hidden">
          {/* Patient */}
          <div className="border-b border-line bg-gradient-to-b from-canvas to-card px-4 py-3.5">
            <Field
              label="Patient"
              htmlFor="scheduling-patient-search"
              hint="Search by name, last name or document number only."
            >
              <div className="relative">
                <SearchIcon className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-2" />
                <Input
                  id="scheduling-patient-search"
                  type="search"
                  value={patientQuery}
                  onChange={(event) => setPatientQuery(event.target.value)}
                  placeholder="Name or document number"
                  className="pl-9"
                />
              </div>
            </Field>

            {isPatientsLoading && (
              <p className="mt-2 text-[13px] text-muted-2">Searching patients…</p>
            )}
            {isPatientsError && (
              <Alert>
                {errorMessage(
                  patientsError,
                  'Unable to search patients. Please try again.'
                )}
              </Alert>
            )}

            {patientsResult.length > 0 && patientQuery.length > 0 && (
              <div className="mt-2 flex flex-col gap-1">
                {patientsResult.map((patient) => (
                  <button
                    key={patient.id}
                    type="button"
                    onClick={() => handleSelectPatient(patient)}
                    className="rounded-control border border-line bg-card px-3 py-2 text-left text-[13px] hover:bg-canvas"
                  >
                    <span className="font-semibold">
                      {patient.lastName.toUpperCase()}, {patient.firstName}
                    </span>
                    <span className="ml-2 text-muted">
                      {patient.documentType} {patient.documentNumber}
                    </span>
                  </button>
                ))}
              </div>
            )}

            {patientsResult.length === 0 &&
              deferredPatientQuery.length > 0 &&
              !isPatientsLoading &&
              !isPatientsError && (
                <p className="mt-2 text-[13px] text-muted-2">
                  No patients found for &ldquo;{deferredPatientQuery}&rdquo;. Try a shorter or different term.
                </p>
              )}

            {selectedPatient && (
              <div className="mt-3 flex items-center gap-3 rounded-control border border-line bg-card p-3">
                <div className="grid h-9 w-9 flex-shrink-0 place-items-center rounded-full bg-brand-wash text-sm font-bold text-brand-ink">
                  {initials(
                    `${selectedPatient.firstName} ${selectedPatient.lastName}`
                  )}
                </div>
                <div className="min-w-0 flex-1">
                  <b className="block text-sm text-text">
                    {selectedPatient.lastName.toUpperCase()},{' '}
                    {selectedPatient.firstName}
                  </b>
                  <span className="text-[11px] text-muted">
                    {selectedPatient.documentType} {selectedPatient.documentNumber}{' '}
                    · {calculateAge(selectedPatient.birthDate)} years
                  </span>
                </div>
                {selectedPatient.consentPending && (
                  <Badge tone="warn">Consent pending</Badge>
                )}
                <div className="flex flex-shrink-0 gap-2">
                  <Button
                    type="button"
                    size="sm"
                    variant="secondary"
                    onClick={() => setNewPatientDialogOpen(true)}
                  >
                    New patient
                  </Button>
                  <Button
                    type="button"
                    size="sm"
                    variant="secondary"
                    disabled={selectedPatient === null}
                    onClick={() => setPatientFileDialogOpen(true)}
                  >
                    Patient file
                  </Button>
                </div>
              </div>
            )}

            {selectedPatient && (
              <div className="mt-3">
                <Field
                  label="Coverage"
                  htmlFor="scheduling-coverage"
                  hint="The insurer this appointment is booked under."
                >
                  <Select
                    id="scheduling-coverage"
                    value={selectedInsurerId}
                    onChange={(event) => setSelectedInsurerId(event.target.value)}
                  >
                    <option value="">Particular</option>
                    {insurers.map((insurer) => (
                      <option key={insurer.id} value={insurer.id}>
                        {insurer.name}
                      </option>
                    ))}
                  </Select>
                </Field>
              </div>
            )}
          </div>

          {/* Day agenda */}
          <div className="flex min-h-0 flex-1 flex-col">
            {isAvailabilityError && (
              <Alert>
                {errorMessage(
                  availabilityError,
                  'Unable to load availability. Please try again.'
                )}
              </Alert>
            )}
            {isAppointmentsError && (
              <Alert>
                {errorMessage(
                  appointmentsError,
                  'Unable to load appointments. Please try again.'
                )}
              </Alert>
            )}
            <DayAgenda
              professional={selectedProfessional}
              selectedDate={selectedDate}
              availability={availability}
              appointments={appointments}
              durationMinutes={durationMinutes}
              selectedSlot={selectedSlot}
              onSelectSlot={setSelectedSlot}
              isLoading={isLoadingAvailability || isLoadingAppointments}
              movingAppointmentId={movingAppointment?.id}
              onCancelAppointment={handleCancelAppointment}
              onRescheduleAppointment={handleStartReschedule}
              isCancelPending={cancel.isPending}
              isReschedulePending={reschedule.isPending}
            />
          </div>

          {/* Action bar */}
          <div className="flex flex-wrap items-center gap-3 border-t border-line bg-card px-4 py-3">
            {movingAppointment && (
              <span className="text-[13px] font-semibold text-text">
                Rescheduling {movingAppointment.patientName}
              </span>
            )}

            <Button
              type="button"
              variant="primary"
              disabled={
                isRescheduling
                  ? !selectedSlot || reschedule.isPending
                  : !canBook || book.isPending
              }
              onClick={isRescheduling ? handleReschedule : handleBook}
            >
              {isRescheduling ? 'Move appointment' : 'Save appointment'}
            </Button>

            {isRescheduling ? (
              <Button
                type="button"
                variant="secondary"
                onClick={handleClearReschedule}
              >
                Clear
              </Button>
            ) : (
              <>
                <span className="text-[12px] text-muted">
                  {selectedSpecialty
                    ? `${durationMinutes} min · ${selectedSpecialty.name} default`
                    : 'Duration comes from the specialty'}
                </span>

                <Checkbox
                  id="scheduling-sobreturno"
                  label="Sobreturno"
                  checked={isSobreturno}
                  onChange={(event) => setIsSobreturno(event.target.checked)}
                />
              </>
            )}

            <span className="ml-auto text-[12px] text-muted-2">{actionHint}</span>
          </div>
        </Card>
      </div>

      <NewPatientDialog
        open={newPatientDialogOpen}
        onClose={() => setNewPatientDialogOpen(false)}
        onSuccess={(patient) => {
          setSelectedPatient(patient);
          setNewPatientDialogOpen(false);
        }}
      />
      <PatientFileDialog
        patientId={selectedPatient?.id ?? ''}
        professionals={professionals}
        open={patientFileDialogOpen}
        onClose={() => setPatientFileDialogOpen(false)}
      />
    </div>
  );
}
