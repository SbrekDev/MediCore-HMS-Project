import { useMemo, useState, type ReactElement, type ReactNode } from 'react';
import { Link } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { Badge, Dialog, Alert, Button } from '../../../components/ui';
import { statusMessageKey, statusTone } from '../../../components/appointmentStatus';
import { useLanguage } from '../../../i18n/LanguageContext';
import { translate } from '../../../i18n/messages';
import { useSession } from '../../../auth/session';
import { STUDIES_ACCESS } from '../../../routes/rolePolicies';
import { getPatient } from '../api';
import { listAppointments } from '../../booking/api';
import { listStudies } from '../../studies/api';
import { toLocalInstantString } from '../../booking/components/bookingSchema';
import type { ProfessionalDto } from '../../professionals/types';
import type { AppointmentListItemDto } from '../../booking/types';
import { EditPatientDialog } from './EditPatientDialog';

interface PatientFileDialogProps {
  patientId: string;
  professionals: ProfessionalDto[];
  open: boolean;
  onClose: () => void;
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

function formatAppointmentDateTime(start: string): string {
  const date = new Date(start);
  const weekday = date.toLocaleDateString('en-GB', { weekday: 'short' });
  const day = date.toLocaleDateString('en-GB', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
  });
  const time = date.toLocaleTimeString('en-GB', {
    hour: '2-digit',
    minute: '2-digit',
  });
  return `${weekday} ${day} · ${time}`;
}

function formatAppointmentDate(start: string): string {
  return new Date(start).toLocaleDateString('en-GB', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
  });
}

function resolveProfessionalName(
  professionalId: string,
  professionals: ProfessionalDto[]
): string {
  const professional = professionals.find((p) => p.id === professionalId);
  if (!professional) return translate('patientFile.unknownProfessional');
  return `${professional.lastName.toUpperCase()}, ${professional.firstName}`;
}

function useAppointmentRanges(): {
  upcoming: { from: string; to: string };
  past: { from: string; to: string };
} {
  return useMemo(() => {
    const now = new Date();
    const upcomingFrom = toLocalInstantString(now);
    const upcomingTo = toLocalInstantString(
      new Date(now.getFullYear() + 1, now.getMonth(), now.getDate())
    );

    const pastFrom = toLocalInstantString(
      new Date(now.getFullYear() - 1, now.getMonth(), now.getDate())
    );
    const pastTo = toLocalInstantString(now);

    return {
      upcoming: { from: upcomingFrom, to: upcomingTo },
      past: { from: pastFrom, to: pastTo },
    };
  }, []);
}

function sortAppointments(
  appointments: AppointmentListItemDto[],
  direction: 'asc' | 'desc'
): AppointmentListItemDto[] {
  return [...appointments].sort((a, b) => {
    const diff = new Date(a.start).getTime() - new Date(b.start).getTime();
    return direction === 'asc' ? diff : -diff;
  });
}

function DefinitionList({
  items,
}: {
  items: { term: ReactNode; definition: ReactNode }[];
}): ReactElement {
  return (
    <dl className="flex flex-col gap-1 text-[13px]">
      {items.map(({ term, definition }, index) => (
        <div
          key={index}
          className="flex justify-between gap-3 border-b border-dashed border-line py-1 last:border-b-0"
        >
          <dt className="text-muted">{term}</dt>
          <dd className="text-right font-semibold">{definition}</dd>
        </div>
      ))}
    </dl>
  );
}

function AppointmentsTable({
  appointments,
  professionals,
  mode,
}: {
  appointments: AppointmentListItemDto[];
  professionals: ProfessionalDto[];
  mode: 'datetime' | 'date';
}): ReactElement {
  const { t } = useLanguage();
  return (
    <div className="overflow-x-auto">
      <table className="w-full border-collapse text-[13px]">
        <thead>
          <tr className="border-b border-line text-left text-[11px] font-semibold uppercase tracking-wide text-muted">
            <th scope="col" className="pb-2 pr-3">
              {mode === 'datetime' ? t('table.dateTime') : t('table.date')}
            </th>
            <th scope="col" className="pb-2 pr-3">
              {t('table.professional')}
            </th>
            <th scope="col" className="pb-2">
              {t('scheduling.status')}
            </th>
          </tr>
        </thead>
        <tbody>
          {appointments.map((appointment) => (
            <tr
              key={appointment.id}
              className="border-b border-line last:border-b-0"
            >
              <td className="py-2 pr-3 font-mono font-semibold">
                {mode === 'datetime'
                  ? formatAppointmentDateTime(appointment.start)
                  : formatAppointmentDate(appointment.start)}
              </td>
              <td className="py-2 pr-3">
                {resolveProfessionalName(
                  appointment.professionalId,
                  professionals
                )}
              </td>
              <td className="py-2">
                <Badge tone={statusTone(appointment.status)}>
                  {t(statusMessageKey(appointment.status))}
                </Badge>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

export function PatientFileDialog({
  patientId,
  professionals,
  open,
  onClose,
}: PatientFileDialogProps): ReactElement | null {
  const { t } = useLanguage();
  const ranges = useAppointmentRanges();
  const session = useSession();
  const canViewStudies =
    session?.roles.some((role) =>
      (STUDIES_ACCESS as readonly string[]).includes(role)
    ) ?? false;

  const {
    data: patient,
    isLoading: isLoadingPatient,
    isError: isPatientError,
    error: patientError,
  } = useQuery({
    // Its own namespace on purpose: ['patients', x] belongs to the patients list, and with an
    // empty search that key is ['patients', ''] — which this dialog used to read while no
    // patient was selected, handing a list to code that expects one patient.
    queryKey: ['patient', patientId],
    queryFn: () => getPatient(patientId),
    enabled: open && patientId !== '',
  });

  const {
    data: upcomingAppointments = [],
    isLoading: isLoadingUpcoming,
    isError: isUpcomingError,
    error: upcomingError,
  } = useQuery({
    queryKey: [
      'appointments',
      'patient-upcoming',
      patientId,
      ranges.upcoming.from,
      ranges.upcoming.to,
    ],
    queryFn: () =>
      listAppointments({
        patientId,
        from: ranges.upcoming.from,
        to: ranges.upcoming.to,
      }),
    enabled: open && patientId !== '',
  });

  const {
    data: pastAppointments = [],
    isLoading: isLoadingPast,
    isError: isPastError,
    error: pastError,
  } = useQuery({
    queryKey: [
      'appointments',
      'patient-past',
      patientId,
      ranges.past.from,
      ranges.past.to,
    ],
    queryFn: () =>
      listAppointments({
        patientId,
        from: ranges.past.from,
        to: ranges.past.to,
      }),
    enabled: open && patientId !== '',
  });

  const { data: studies = [] } = useQuery({
    queryKey: ['studies', 'patient-file', patientId],
    queryFn: () => listStudies(patientId),
    enabled: open && patientId !== '' && canViewStudies,
  });

  const sortedUpcoming = useMemo(
    () => sortAppointments(upcomingAppointments, 'asc'),
    [upcomingAppointments]
  );
  const sortedPast = useMemo(
    () => sortAppointments(pastAppointments, 'desc'),
    [pastAppointments]
  );

  const dialogTitle = useMemo<ReactElement>(() => {
    // Reads through an optional chain: a cache entry with an unexpected shape must degrade to the
    // plain title instead of taking the whole screen down.
    if (!patient?.lastName) {
      return <>{t('patientFile.title')}</>;
    }
    return (
      <span className="inline-flex items-center gap-3">
        <span>
          {patient.lastName.toUpperCase()}, {patient.firstName}
        </span>
        {patient.consentPending ? (
          <Badge tone="warn">{t('patientList.consentPending')}</Badge>
        ) : (
          <Badge tone="ok">{t('patientFile.consentRegistered')}</Badge>
        )}
      </span>
    );
  }, [patient]);

  const [editOpen, setEditOpen] = useState(false);

  return (
    <>
      <Dialog
      open={open}
      onClose={onClose}
      title={dialogTitle}
      titleId="patient-file-title"
      description={
        patient
          ? `${patient.documentType} ${patient.documentNumber} · ${calculateAge(
              patient.birthDate
            )} ${t('patientFile.years')}`
          : t('patientFile.readOnly')
      }
      descriptionId="patient-file-description"
      footer={
        <>
          {patient && (
            <Button
              type="button"
              variant="primary"
              onClick={() => setEditOpen(true)}
            >
              {t('common.edit')}
            </Button>
          )}
          <Button type="button" variant="secondary" onClick={onClose}>
            {t('patientFile.close')}
          </Button>
          <span className="ml-auto text-[12px] text-muted-2">
            {t('patientFile.disclaimer')}
          </span>
        </>
      }
    >
      <div className="grid grid-cols-1 gap-0 lg:grid-cols-[320px_1fr]">
        <div className="border-b border-line bg-canvas px-5 py-4 lg:border-b-0 lg:border-r">
          {isLoadingPatient ? (
            <p className="text-[13px] text-muted-2">{t('patientFile.loadingDetails')}</p>
          ) : isPatientError ? (
            <Alert>
              {(
                (
                  patientError as
                    | { response?: { data?: { message?: string } } }
                    | undefined
                )?.response?.data?.message ??
                t('patientFile.loadDetailsError')
              )}
            </Alert>
          ) : patient ? (
            <>
              <section className="mb-5">
                <h3 className="mb-2 text-[11px] font-semibold uppercase tracking-wide text-muted">
                  {t('patientFile.personalData')}
                </h3>
                <DefinitionList
                  items={[
                    { term: t('patientForm.documentType'), definition: patient.documentType },
                    {
                      term: t('patientForm.documentNumber'),
                      definition: (
                        <span className="font-mono">
                          {patient.documentNumber}
                        </span>
                      ),
                    },
                    {
                      term: t('patientForm.birthDate'),
                      definition: (
                        <span className="font-mono">
                          {new Date(patient.birthDate).toLocaleDateString(
                            'en-GB',
                            {
                              day: '2-digit',
                              month: '2-digit',
                              year: 'numeric',
                            }
                          )}
                        </span>
                      ),
                    },
                    {
                      term: t('patientFile.age'),
                      definition: `${calculateAge(patient.birthDate)} ${t('patientFile.years')}`,
                    },
                    {
                      term: t('patientFile.mobile'),
                      definition: (
                        <span className="font-mono">
                          {patient.contact.mobilePhone}
                        </span>
                      ),
                    },
                    ...(patient.contact.landlinePhone
                      ? [
                          {
                            term: t('patientFile.landline'),
                            definition: (
                              <span className="font-mono">
                                {patient.contact.landlinePhone}
                              </span>
                            ) as ReactNode,
                          },
                        ]
                      : []),
                    ...(patient.contact.email
                      ? [
                          {
                            term: t('patientForm.email'),
                            definition: patient.contact.email as ReactNode,
                          },
                        ]
                      : []),
                  ]}
                />
              </section>

              <section>
                <h3 className="mb-2 text-[11px] font-semibold uppercase tracking-wide text-muted">
                  {t('patientForm.address')}
                </h3>
                <DefinitionList
                  items={[
                    { term: t('newPatient.street'), definition: patient.address.street },
                    {
                      term: t('newPatient.number'),
                      definition: (
                        <span className="font-mono">
                          {patient.address.number}
                        </span>
                      ),
                    },
                    { term: t('patientForm.city'), definition: patient.address.city },
                    { term: t('patientForm.province'), definition: patient.address.province },
                    {
                      term: t('patientForm.postalCode'),
                      definition: (
                        <span className="font-mono">
                          {patient.address.postalCode}
                        </span>
                      ),
                    },
                  ]}
                />
              </section>
            </>
          ) : null}
        </div>

        <div className="px-5 py-4">
          <section className="mb-6">
            <h3 className="mb-3 flex items-center gap-2 text-[11px] font-semibold uppercase tracking-wide text-muted">
              {t('patientFile.upcoming')}
              {sortedUpcoming.length > 0 && (
                <Badge tone="brand">{sortedUpcoming.length}</Badge>
              )}
            </h3>
            {isUpcomingError && (
              <Alert>
                {(
                  (
                    upcomingError as
                      | { response?: { data?: { message?: string } } }
                      | undefined
                  )?.response?.data?.message ??
                  t('patientFile.upcomingError')
                )}
              </Alert>
            )}
            {isLoadingUpcoming ? (
              <p className="text-[13px] text-muted-2">{t('patientFile.loadingAppointments')}</p>
            ) : sortedUpcoming.length === 0 && !isUpcomingError ? (
              <p className="text-[13px] text-muted-2">{t('patientFile.noUpcoming')}</p>
            ) : (
              <AppointmentsTable
                appointments={sortedUpcoming}
                professionals={professionals}
                mode="datetime"
              />
            )}
          </section>

          <section>
            <h3 className="mb-3 text-[11px] font-semibold uppercase tracking-wide text-muted">
              {t('patientFile.previous')}
            </h3>
            {isPastError && (
              <Alert>
                {(
                  (
                    pastError as
                      | { response?: { data?: { message?: string } } }
                      | undefined
                  )?.response?.data?.message ??
                  t('patientFile.previousError')
                )}
              </Alert>
            )}
            {isLoadingPast ? (
              <p className="text-[13px] text-muted-2">{t('patientFile.loadingAttendances')}</p>
            ) : sortedPast.length === 0 && !isPastError ? (
              <p className="text-[13px] text-muted-2">
                {t('patientFile.noPrevious')}
              </p>
            ) : (
              <AppointmentsTable
                appointments={sortedPast}
                professionals={professionals}
                mode="date"
              />
            )}
          </section>

          {canViewStudies && (
            <section className="mt-6">
              <h3 className="mb-3 flex items-center gap-2 text-[11px] font-semibold uppercase tracking-wide text-muted">
                {t('studies.title')}
                {studies.length > 0 && (
                  <Badge tone="brand">{studies.length}</Badge>
                )}
              </h3>
              {studies.length === 0 ? (
                <p className="text-[13px] text-muted-2">
                  {t('studies.noStudies')}
                </p>
              ) : (
                <ul className="flex flex-col gap-1 text-[13px]">
                  {studies.map((study) => (
                    <li
                      key={study.id}
                      className="flex items-center justify-between gap-3 border-b border-dashed border-line py-1 last:border-b-0"
                    >
                      <span className="text-text">{study.title}</span>
                      <span className="text-muted">
                        {study.files.length} {t('studies.fileCount')}
                      </span>
                    </li>
                  ))}
                </ul>
              )}
              <Link
                to={`/studies?patientId=${patientId}`}
                className="mt-3 inline-block text-[13px] font-semibold text-brand hover:text-brand-ink"
              >
                {t('studies.viewAll')}
              </Link>
            </section>
          )}
        </div>
      </div>
      </Dialog>
      {patient && (
        <EditPatientDialog
          patient={patient}
          open={editOpen}
          onClose={() => setEditOpen(false)}
        />
      )}
    </>
  );
}
