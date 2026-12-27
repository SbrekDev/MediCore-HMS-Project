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
import { getSpecialties } from '../../professionals/api';
import {
  getAgendaAvailability,
  getCatalogAgenda,
  listAgendaPerformers,
  listAgendaServices,
  listAgendas,
} from '../../agenda/api';
import { searchPatients } from '../../patients/api';
import { getInsurers } from '../../insurers/api';
import {
  cancelAppointment,
  createAppointment,
  listAppointments,
  rescheduleAppointment,
  setAppointmentStatus,
} from '../../booking/api';
import { describeBookingError } from '../../booking/errors';
import {
  pad,
  toLocalInstantString,
} from '../../booking/components/bookingSchema';
import { MonthCalendar } from '../components/MonthCalendar';
import { computeMonthDayStatuses } from '../components/dayStatus';
import { DayAgenda, type Slot } from '../components/DayAgenda';
import { PatientFileDialog } from '../../patients/components/PatientFileDialog';
import { NewPatientDialog } from '../components/NewPatientDialog';
import { useSession } from '../../../auth/session';
import { useLanguage } from '../../../i18n/LanguageContext';
import type { SpecialtyDto, ProfessionalDto } from '../../professionals/types';
import type {
  AgendaPerformerProfessionalDto,
  AgendaPerformerTechnicianDto,
} from '../../agenda/types';
import type { PatientDto } from '../../patients/types';
import type { AppointmentListItemDto } from '../../booking/types';

function toDateString(date: Date): string {
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

function isSameDay(a: Date, b: Date): boolean {
  return (
    a.getFullYear() === b.getFullYear() &&
    a.getMonth() === b.getMonth() &&
    a.getDate() === b.getDate()
  );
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
  const { t } = useLanguage();

  const [selectedAgendaId, setSelectedAgendaId] = useState('');
  const [selectedServiceId, setSelectedServiceId] = useState('');
  const [selectedProfessionalId, setSelectedProfessionalId] = useState('');
  const [selectedTechnicianId, setSelectedTechnicianId] = useState('');
  const [selectedSpecialtyId, setSelectedSpecialtyId] = useState('');
  const [selectedDate, setSelectedDate] = useState<Date>(new Date());
  const [proSearch, setProSearch] = useState('');
  const [patientQuery, setPatientQuery] = useState('');
  const deferredPatientQuery = useDeferredValue(patientQuery);
  const [selectedPatient, setSelectedPatient] = useState<PatientDto | null>(null);
  const [selectedInsurerId, setSelectedInsurerId] = useState('');
  const [observations, setObservations] = useState('');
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

  const { data: agendas = [], isLoading: isLoadingAgendas } = useQuery({
    queryKey: ['agendas'],
    queryFn: listAgendas,
  });

  const { data: specialties = [] } = useQuery<SpecialtyDto[]>({
    queryKey: ['specialties'],
    queryFn: getSpecialties,
  });

  const { data: insurers = [] } = useQuery({
    queryKey: ['insurers'],
    queryFn: getInsurers,
  });

  const {
    data: agendaDetail,
    isLoading: isLoadingAgenda,
    isError: isAgendaError,
    error: agendaError,
  } = useQuery({
    queryKey: ['agenda', selectedAgendaId],
    queryFn: () => getCatalogAgenda(selectedAgendaId),
    enabled: selectedAgendaId !== '',
  });

  const { data: services = [] } = useQuery({
    queryKey: ['agenda-services', selectedAgendaId],
    queryFn: () => listAgendaServices(selectedAgendaId),
    enabled: selectedAgendaId !== '',
  });

  const {
    data: performers,
    isLoading: isLoadingPerformers,
  } = useQuery({
    queryKey: ['agenda-performers', selectedAgendaId],
    queryFn: () => listAgendaPerformers(selectedAgendaId),
    enabled: selectedAgendaId !== '',
  });

  const {
    data: availability,
    isLoading: isLoadingAvailability,
    isError: isAvailabilityError,
    error: availabilityError,
  } = useQuery({
    queryKey: ['agenda-availability', selectedAgendaId, dateString, selectedProfessionalId, selectedTechnicianId],
    queryFn: () =>
      getAgendaAvailability(
        selectedAgendaId,
        dateString,
        selectedProfessionalId === '' ? undefined : selectedProfessionalId,
        selectedTechnicianId === '' ? undefined : selectedTechnicianId
      ),
    enabled: selectedAgendaId !== '' && (selectedProfessionalId !== '' || selectedTechnicianId !== ''),
  });

  const monthKey = useMemo(
    () => `${selectedDate.getFullYear()}-${String(selectedDate.getMonth() + 1).padStart(2, '0')}`,
    [selectedDate]
  );

  const {
    data: monthAppointments = [],
    isLoading: isLoadingAppointments,
    isError: isAppointmentsError,
    error: appointmentsError,
  } = useQuery({
    queryKey: ['month-appointments', monthKey, selectedAgendaId],
    queryFn: () => {
      const from = new Date(selectedDate.getFullYear(), selectedDate.getMonth(), 1);
      const to = new Date(selectedDate.getFullYear(), selectedDate.getMonth() + 1, 1);
      return listAppointments({
        from: toLocalInstantString(from),
        to: toLocalInstantString(to),
        agendaId: selectedAgendaId,
      });
    },
    enabled: selectedAgendaId !== '',
  });

  const appointments = useMemo(
    () => monthAppointments.filter((appt) => isSameDay(new Date(appt.start), selectedDate)),
    [monthAppointments, selectedDate]
  );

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

  const selectedAgenda = useMemo(
    () => agendas.find((a) => a.id === selectedAgendaId),
    [agendas, selectedAgendaId]
  );

  const selectedService = useMemo(
    () => services.find((s) => s.id === selectedServiceId),
    [services, selectedServiceId]
  );

  const selectedProfessional = useMemo(
    () =>
      performers?.professionals.find((p) => p.id === selectedProfessionalId),
    [performers, selectedProfessionalId]
  );

  const selectedTechnician = useMemo(
    () => performers?.technicians.find((t) => t.id === selectedTechnicianId),
    [performers, selectedTechnicianId]
  );

  const selectedPerformerBlocks = useMemo(() => {
    if (selectedProfessionalId !== '') return selectedProfessional?.blocks ?? [];
    if (selectedTechnicianId !== '') return selectedTechnician?.blocks ?? [];
    return [];
  }, [selectedProfessionalId, selectedTechnicianId, selectedProfessional, selectedTechnician]);

  const selectedSpecialty = useMemo(
    () => specialties.find((s) => s.id === selectedSpecialtyId),
    [specialties, selectedSpecialtyId]
  );

  const selectedProfessionalSpecialties = useMemo(() => {
    if (!selectedProfessional) return [];
    const byId = new Map(specialties.map((s) => [s.id, s]));
    return selectedProfessional.specialties.map((s) => {
      const global = byId.get(s.id);
      return {
        id: s.id,
        code: s.code,
        name: s.name,
        isPrimary: s.isPrimary,
        defaultDurationMinutes: global?.defaultDurationMinutes ?? 30,
      };
    });
  }, [selectedProfessional, specialties]);

  // The booking contract carries no duration: the server derives it from the study service or the
  // doctor's specialty, so the grid must project that same length instead of a field it ignores.
  const durationMinutes =
    selectedService?.defaultDurationMinutes ??
    selectedSpecialty?.defaultDurationMinutes ??
    30;

  const dayStatuses = useMemo(() => {
    if (!agendaDetail) return {};
    return computeMonthDayStatuses({
      year: selectedDate.getFullYear(),
      month: selectedDate.getMonth(),
      blocks: selectedPerformerBlocks,
      exceptions: agendaDetail.exceptions,
      appointments: monthAppointments,
      durationMinutes,
    });
  }, [agendaDetail, monthAppointments, selectedDate, durationMinutes, selectedPerformerBlocks]);

  const filteredProfessionals = useMemo(() => {
    if (!performers) return [];
    const query = proSearch.trim().toLowerCase();
    return performers.professionals.filter((p) => {
      const serviceMatches =
        !selectedServiceId ||
        p.serviceIds.length === 0 ||
        p.serviceIds.includes(selectedServiceId);
      if (!serviceMatches) return false;
      if (query === '') return true;
      const name = `${p.firstName} ${p.lastName}`.toLowerCase();
      const specialtyMatch = p.specialties.some((s) =>
        s.name.toLowerCase().includes(query)
      );
      return (
        name.includes(query) ||
        p.nationalLicenseMN.toLowerCase().includes(query) ||
        specialtyMatch
      );
    });
  }, [performers, selectedServiceId, proSearch]);

  const filteredTechnicians = useMemo(() => {
    if (!performers || !selectedServiceId) return [];
    const query = proSearch.trim().toLowerCase();
    return performers.technicians.filter((t) => {
      const serviceMatches = t.services.some((s) => s.id === selectedServiceId);
      if (!serviceMatches) return false;
      if (query === '') return true;
      const name = `${t.firstName} ${t.lastName}`.toLowerCase();
      return (
        name.includes(query) ||
        (t.registrationNumber ?? '').toLowerCase().includes(query)
      );
    });
  }, [performers, selectedServiceId, proSearch]);

  const upcomingExceptions = useMemo(() => {
    if (!agendaDetail) return [];
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    return agendaDetail.exceptions
      .filter((exc) => new Date(exc.date) >= today)
      .sort((a, b) => new Date(a.date).getTime() - new Date(b.date).getTime());
  }, [agendaDetail]);

  const book = useMutation({
    mutationFn: createAppointment,
    onSuccess: () => {
      setServerError(null);
      setBookingWarning(null);
      setSuccessMessage(null);
      setSelectedSlot(null);
      setObservations('');
      queryClient.invalidateQueries({
        queryKey: ['month-appointments', monthKey, selectedAgendaId],
      });
      queryClient.invalidateQueries({
        queryKey: ['agenda-availability', selectedAgendaId, dateString],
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
        queryKey: ['month-appointments', monthKey, selectedAgendaId],
      });
      queryClient.invalidateQueries({
        queryKey: ['agenda-availability', selectedAgendaId, dateString],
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
        queryKey: ['month-appointments', monthKey, selectedAgendaId],
      });
      queryClient.invalidateQueries({
        queryKey: ['agenda-availability', selectedAgendaId, dateString],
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

  const setStatus = useMutation({
    mutationFn: ({ id, status }: { id: string; status: string }) =>
      setAppointmentStatus(id, status),
    onSuccess: () => {
      setServerError(null);
      setSuccessMessage('Appointment status updated.');
      queryClient.invalidateQueries({
        queryKey: ['month-appointments', monthKey, selectedAgendaId],
      });
      queryClient.invalidateQueries({
        queryKey: ['agenda-availability', selectedAgendaId, dateString],
      });
    },
    onError: (error) => {
      setSuccessMessage(null);
      setServerError(
        describeBookingError(
          error,
          errorMessage(error, 'Unable to update the appointment status.')
        )
      );
    },
  });

  const isDoctorPerformer = selectedProfessionalId !== '';
  const isTechnicianPerformer = selectedTechnicianId !== '';
  const performerValid =
    (isDoctorPerformer && selectedSpecialtyId !== '') ||
    (isTechnicianPerformer && selectedServiceId !== '');

  const canBook =
    selectedAgendaId !== '' &&
    selectedPatient !== null &&
    selectedSlot !== null &&
    performerValid;

  const isRescheduling = movingAppointment !== null;

  const actionHint = useMemo(() => {
    if (isRescheduling) {
      return selectedSlot === null
        ? t('scheduling.selectNewSlot')
        : t('scheduling.readyToMove');
    }
    if (selectedAgendaId === '') return t('scheduling.selectAgenda');
    if (!performerValid) {
      if (isDoctorPerformer && selectedSpecialtyId === '') return t('scheduling.selectSpecialty');
      if (isTechnicianPerformer && selectedServiceId === '') return t('scheduling.selectStudy');
      return t('scheduling.selectPerformer');
    }
    if (selectedPatient === null) return t('scheduling.selectPatient');
    if (selectedSlot === null) return t('scheduling.selectTimeSlot');
    return t('scheduling.readyToBook');
  }, [
    isRescheduling,
    selectedAgendaId,
    performerValid,
    isDoctorPerformer,
    isTechnicianPerformer,
    selectedSpecialtyId,
    selectedServiceId,
    selectedPatient,
    selectedSlot,
    t,
  ]);

  function handleSelectAgenda(id: string): void {
    setSelectedAgendaId(id);
    setSelectedServiceId('');
    setSelectedProfessionalId('');
    setSelectedTechnicianId('');
    setSelectedSpecialtyId('');
    setSelectedSlot(null);
    setMovingAppointment(null);
  }

  function handleSelectService(id: string): void {
    setSelectedServiceId(id);
    setSelectedProfessionalId('');
    setSelectedTechnicianId('');
    setSelectedSpecialtyId('');
    setSelectedSlot(null);
    setMovingAppointment(null);
  }

  function handleSelectProfessional(id: string): void {
    setSelectedProfessionalId((current) => {
      const next = current === id ? '' : id;
      if (next !== current) {
        setSelectedTechnicianId('');
        setSelectedSpecialtyId('');
        setSelectedSlot(null);
        setMovingAppointment(null);
      }
      return next;
    });
  }

  function handleSelectTechnician(id: string): void {
    setSelectedTechnicianId((current) => {
      const next = current === id ? '' : id;
      if (next !== current) {
        setSelectedProfessionalId('');
        setSelectedSpecialtyId('');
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

  function buildBookingRequest(overrideBookingRules: boolean) {
    return {
      patientId: selectedPatient!.id,
      agendaId: selectedAgendaId,
      serviceId: selectedServiceId === '' ? null : selectedServiceId,
      professionalId: selectedProfessionalId === '' ? null : selectedProfessionalId,
      technicianId: selectedTechnicianId === '' ? null : selectedTechnicianId,
      specialtyId: isDoctorPerformer ? selectedSpecialtyId : null,
      start: toLocalInstantString(selectedSlot!.start),
      isSobreturno,
      insurerId: selectedInsurerId === '' ? null : selectedInsurerId,
      overrideBookingRules,
      observations: observations.trim() === '' ? null : observations.trim(),
    };
  }

  function handleBook(): void {
    if (!canBook || !selectedSlot || !selectedPatient) return;
    setServerError(null);
    setBookingWarning(null);
    book.mutate(buildBookingRequest(false));
  }

  function handleBookWithOverride(): void {
    if (!bookingWarning || book.isPending) return;
    setServerError(null);
    setBookingWarning(null);
    if (!selectedSlot || !selectedPatient) return;
    book.mutate(buildBookingRequest(true));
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

  const showsServices = services.length > 0;
  const performersEmpty =
    filteredProfessionals.length === 0 && filteredTechnicians.length === 0;

  return (
    <div data-testid="scheduling-page" className="flex h-[calc(100vh_-_7.5rem)] flex-col gap-4">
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

      <div className="grid min-h-0 flex-1 grid-cols-[390px_1fr] grid-rows-1 gap-4">
        {/* Left panel: context and availability */}
        <Card className="flex min-h-0 flex-col overflow-hidden">
          {/* Agenda */}
          <div className="border-b border-line px-4 py-3.5">
            <Field
              label={t('scheduling.agenda')}
              htmlFor="scheduling-agenda"
              hint="The turnera to book into: consultations, pre-surgical, studies, etc."
            >
              <Select
                id="scheduling-agenda"
                value={selectedAgendaId}
                disabled={isLoadingAgendas}
                onChange={(event) => handleSelectAgenda(event.target.value)}
              >
                <option value="">{t('common.selectAgenda')}</option>
                {agendas.map((agenda) => (
                  <option key={agenda.id} value={agenda.id}>
                    {agenda.name}
                    {agenda.serviceCount > 0
                      ? ` · ${agenda.serviceCount} studies`
                      : ''}
                  </option>
                ))}
              </Select>
            </Field>
            {isLoadingAgendas && (
              <p className="mt-2 text-[13px] text-muted-2">{t('common.loading')}</p>
            )}
          </div>

          {/* Study (only when the agenda offers study services) */}
          {showsServices && (
            <div className="border-b border-line px-4 py-3.5">
              <Field
                label={t('scheduling.study')}
                htmlFor="scheduling-service"
                hint="Optional — pick a study to narrow to the staff who perform it."
              >
                <Select
                  id="scheduling-service"
                  value={selectedServiceId}
                  onChange={(event) => handleSelectService(event.target.value)}
                >
                  <option value="">{t('scheduling.noSpecificStudy')}</option>
                  {services.map((service) => (
                    <option key={service.id} value={service.id}>
                      {service.name} · {service.defaultDurationMinutes} min
                    </option>
                  ))}
                </Select>
              </Field>
            </div>
          )}

          {/* Performers */}
          <div className="flex min-h-0 flex-1 flex-col border-b border-line px-4 py-3.5">
            <div className="mb-2 flex items-center justify-between">
              <span className="text-xs font-semibold uppercase tracking-wide text-muted">
                Performers
              </span>
              <span className="text-[11px] text-muted-2">
                {filteredProfessionals.length + filteredTechnicians.length}
              </span>
            </div>
            <Field
              label={t('common.search')}
              htmlFor="scheduling-pro-search"
              hint="Search by name, licence or specialty."
            >
              <Input
                id="scheduling-pro-search"
                type="search"
                value={proSearch}
                onChange={(event) => setProSearch(event.target.value)}
                placeholder="Name, surname, licence or specialty"
              />
            </Field>

            {isLoadingPerformers && (
              <p className="mt-3 text-[13px] text-muted-2">{t('common.loading')}</p>
            )}

            <div className="mt-2 flex-1 overflow-auto">
              {filteredProfessionals.map((professional) => (
                <PerformerDoctorRow
                  key={professional.id}
                  professional={professional}
                  pressed={selectedProfessionalId === professional.id}
                  onClick={() => handleSelectProfessional(professional.id)}
                />
              ))}

              {filteredTechnicians.length > 0 && (
                <div className="border-t border-dashed border-line pt-1.5">
                  <span className="px-3 py-1 text-[11px] font-semibold uppercase tracking-wide text-muted-2">
                    Technicians
                  </span>
                  {filteredTechnicians.map((technician) => (
                    <PerformerTechnicianRow
                      key={technician.id}
                      technician={technician}
                      pressed={selectedTechnicianId === technician.id}
                      onClick={() => handleSelectTechnician(technician.id)}
                    />
                  ))}
                </div>
              )}

              {performersEmpty && !isLoadingPerformers && (
                <p className="py-5 text-center text-[13px] text-muted-2">
                  {showsServices && !selectedServiceId
                    ? t('scheduling.selectStudyToSee')
                    : proSearch
                      ? `No performers match "${proSearch}".`
                      : t('scheduling.noPerformersInAgenda')}
                </p>
              )}
            </div>
          </div>

          {/* Specialty (doctor performer only) */}
          {isDoctorPerformer && (
            <div className="border-b border-line px-4 py-3.5">
              <Field
                label={t('scheduling.specialty')}
                htmlFor="scheduling-specialty"
                hint="Required for a doctor; the duration comes from it."
              >
                <Select
                  id="scheduling-specialty"
                  value={selectedSpecialtyId}
                  onChange={(event) => setSelectedSpecialtyId(event.target.value)}
                >
                  <option value="">{t('scheduling.selectSpecialty')}</option>
                  {selectedProfessionalSpecialties.map((specialty) => (
                    <option key={specialty.id} value={specialty.id}>
                      {specialty.name} — {specialty.code} ·{' '}
                      {specialty.defaultDurationMinutes} min default
                    </option>
                  ))}
                </Select>
              </Field>
            </div>
          )}

          {/* Calendar, agenda notes and exceptions — one scrollable region */}
          <div className="flex min-h-0 flex-1 flex-col overflow-y-auto">
          <div className="border-b border-line px-4 py-3.5">
            {selectedAgendaId === '' ? (
              <p className="text-[13px] text-muted">
                {t('scheduling.selectAgendaToView')}
              </p>
            ) : isLoadingAgenda ? (
              <p className="text-[13px] text-muted-2">{t('common.loading')}</p>
            ) : agendaDetail ? (
              <MonthCalendar
                selectedDate={selectedDate}
                onSelectDate={handleSelectDate}
                dayStatuses={dayStatuses}
                bookingWindowDays={35}
              />
            ) : null}
          </div>

          {/* Observaciones: the agenda's own instructions for whoever books */}
          {agendaDetail?.bookingNotes && (
            <div className="border-b border-line px-4 py-3.5">
              <h3 className="mb-1.5 text-[12px] font-semibold uppercase tracking-wide text-muted">
                {t('scheduling.observations')}
              </h3>
              <p className="whitespace-pre-wrap text-[13px] text-text">
                {agendaDetail.bookingNotes}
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
            {agendaDetail && (
              <>
                <div className="mb-2 flex items-center justify-between">
                  <span className="text-xs font-semibold uppercase tracking-wide text-muted">
                    {t('scheduling.agendaExceptions')}
                  </span>
                  <span className="text-[11px] text-muted-2">{t('scheduling.upcoming')}</span>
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
                  <p className="text-[13px] text-muted-2">{t('scheduling.noUpcomingExceptions')}</p>
                )}
                <p className="mt-2 border-t border-dashed border-line pt-2 text-[11px] text-muted">
                  {t('scheduling.maxSobreturnos')}{' '}
                  <b>{agendaDetail.maxSobreturnosPerDay}</b>
                </p>
              </>
            )}
          </div>
          </div>
        </Card>

        {/* Right panel: patient and day agenda */}
        <Card className="flex min-h-0 flex-col overflow-hidden">
          {/* Patient */}
          <div className="border-b border-line bg-gradient-to-b from-canvas to-card px-4 py-3.5">
            <Field
              label={t('scheduling.patient')}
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
                  placeholder={t('scheduling.patientPlaceholder')}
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
                  <Badge tone="warn">{t('patientList.consentPending')}</Badge>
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
              <div className="mt-3 grid grid-cols-[2fr_3fr] gap-3">
                <Field
                  label={t('scheduling.coverage')}
                  htmlFor="scheduling-coverage"
                  hint="The insurer this appointment is booked under."
                >
                  <Select
                    id="scheduling-coverage"
                    value={selectedInsurerId}
                    onChange={(event) => setSelectedInsurerId(event.target.value)}
                  >
                    <option value="">{t('scheduling.particular')}</option>
                    {insurers.map((insurer) => (
                      <option key={insurer.id} value={insurer.id}>
                        {insurer.name}
                      </option>
                    ))}
                  </Select>
                </Field>
                <Field
                  label={t('scheduling.observations')}
                  htmlFor="scheduling-observations"
                  hint="Optional note for the performer."
                >
                  <Input
                    id="scheduling-observations"
                    value={observations}
                    maxLength={100}
                    onChange={(event) => setObservations(event.target.value)}
                    placeholder="e.g. needs a wheelchair"
                  />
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
              agendaName={selectedAgenda?.name}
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
              onSelectStatus={(id, status) => setStatus.mutate({ id, status })}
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
              {isRescheduling ? t('scheduling.moveAppointment') : t('scheduling.saveAppointment')}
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
                  {selectedService
                    ? `${durationMinutes} min · ${selectedService.name}`
                    : selectedSpecialty
                      ? `${durationMinutes} min · ${selectedSpecialty.name} default`
                      : 'Duration comes from the study or specialty'}
                </span>

                <Checkbox
                  id="scheduling-sobreturno"
                  label={t('scheduling.sobreturno')}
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
        professionals={professionalsForDialog()}
        open={patientFileDialogOpen}
        onClose={() => setPatientFileDialogOpen(false)}
      />
    </div>
  );

  function professionalsForDialog(): ProfessionalDto[] {
    // The patient file dialog lists professionals for its history context; the performers
    // of the selected agenda carry the same identifiers and are enough here.
    return (performers?.professionals ?? []).map((p) => ({
      id: p.id,
      firstName: p.firstName,
      lastName: p.lastName,
      nationalLicenseMN: p.nationalLicenseMN,
      provincialLicenses: [],
      specialties: p.specialties.map((s) => ({
        id: s.id,
        code: s.code,
        name: s.name,
        isPrimary: s.isPrimary,
      })),
    }));
  }
}

function PerformerDoctorRow({
  professional,
  pressed,
  onClick,
}: {
  professional: AgendaPerformerProfessionalDto;
  pressed: boolean;
  onClick: () => void;
}): ReactElement {
  return (
    <button
      type="button"
      aria-pressed={pressed}
      onClick={onClick}
      className={`grid w-full grid-cols-[1fr_auto] gap-x-2 gap-y-0.5 border-b border-line px-3 py-2 text-left transition-colors last:border-b-0 ${
        pressed
          ? 'bg-brand-wash shadow-[inset_3px_0_0_var(--color-brand)]'
          : 'hover:bg-canvas'
      }`}
    >
      <span className="text-[13px] font-semibold text-text">
        {professional.lastName.toUpperCase()}, {professional.firstName}
      </span>
      <span className="text-right font-mono text-[11px] text-muted">
        MN {professional.nationalLicenseMN}
      </span>
      {professional.specialties.length > 0 && (
        <span className="col-span-2 flex flex-wrap gap-1">
          {professional.specialties.map((specialty) => (
            <Badge key={specialty.id} tone="neutral">
              {specialty.name}
            </Badge>
          ))}
        </span>
      )}
    </button>
  );
}

function PerformerTechnicianRow({
  technician,
  pressed,
  onClick,
}: {
  technician: AgendaPerformerTechnicianDto;
  pressed: boolean;
  onClick: () => void;
}): ReactElement {
  return (
    <button
      type="button"
      aria-pressed={pressed}
      onClick={onClick}
      className={`grid w-full grid-cols-[1fr_auto] gap-x-2 gap-y-0.5 border-b border-line px-3 py-2 text-left transition-colors last:border-b-0 ${
        pressed
          ? 'bg-brand-wash shadow-[inset_3px_0_0_var(--color-brand)]'
          : 'hover:bg-canvas'
      }`}
    >
      <span className="text-[13px] font-semibold text-text">
        {technician.lastName.toUpperCase()}, {technician.firstName}
      </span>
      <span className="text-right font-mono text-[11px] text-muted">
        {technician.registrationNumber ?? 'Técnico'}
      </span>
      {technician.services.length > 0 && (
        <span className="col-span-2 flex flex-wrap gap-1">
          {technician.services.map((service) => (
            <Badge key={service.id} tone="brand">
              {service.name}
            </Badge>
          ))}
        </span>
      )}
    </button>
  );
}
