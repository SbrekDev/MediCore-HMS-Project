import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Alert,
  Badge,
  Button,
  Card,
  CardHeader,
  EmptyState,
  Field,
  Input,
  PageHeader,
  Select,
  Table,
  Td,
  Textarea,
  Th,
} from '../../../components/ui';
import { useLanguage } from '../../../i18n/LanguageContext';
import { getProfessionals } from '../../professionals/api';
import { listTechnicians } from '../../technicians/api';
import {
  assignProfessional,
  assignTechnician,
  createCatalogAgenda,
  createCatalogAgendaException,
  createService,
  deleteCatalogAgenda,
  deleteCatalogAgendaException,
  deleteService,
  getCatalogAgenda,
  listAgendaPerformers,
  listAgendaServices,
  listAgendas,
  unassignProfessional,
  unassignTechnician,
  updateAgendaProfessionalBlocks,
  updateAgendaTechnicianBlocks,
  updateCatalogAgenda,
  updateCatalogAgendaAvailability,
} from '../api';
import { type AvailabilityBlockDto } from '../types';
import { PerformerBlocksEditor } from '../components/PerformerBlocksEditor';
import { useToast } from '../../../components/ui/toast';

function errorMessage(error: unknown, fallback: string): string {
  const data = (error as { response?: { data?: { message?: string } } } | undefined)
    ?.response?.data;
  return data?.message ?? fallback;
}

export function AgendasPage() {
  const queryClient = useQueryClient();
  const { t } = useLanguage();
  const { showToast } = useToast();

  const [showCreate, setShowCreate] = useState(false);
  const [selectedAgendaId, setSelectedAgendaId] = useState('');
  const [formError, setFormError] = useState<string | null>(null);

  const [createName, setCreateName] = useState('');
  const [createDescription, setCreateDescription] = useState('');

  const [editName, setEditName] = useState('');
  const [editDescription, setEditDescription] = useState('');
  const [editIsActive, setEditIsActive] = useState(true);

  const [serviceName, setServiceName] = useState('');
  const [serviceDuration, setServiceDuration] = useState('30');

  const [maxSobreturnos, setMaxSobreturnos] = useState('2');
  const [bookingNotes, setBookingNotes] = useState('');

  const [assignDoctorId, setAssignDoctorId] = useState('');
  const [assignTechnicianId, setAssignTechnicianId] = useState('');
  const [assignServiceId, setAssignServiceId] = useState('');
  const [editingHours, setEditingHours] = useState<
    { kind: 'professional' | 'technician'; id: string } | null
  >(null);

  const [exceptionDate, setExceptionDate] = useState('');
  const [exceptionReason, setExceptionReason] = useState('');
  const [exceptionStart, setExceptionStart] = useState('');
  const [exceptionEnd, setExceptionEnd] = useState('');

  const { data: agendas = [], isLoading: isLoadingAgendas } = useQuery({
    queryKey: ['agendas'],
    queryFn: listAgendas,
  });

  const { data: professionals = [] } = useQuery({
    queryKey: ['professionals'],
    queryFn: getProfessionals,
  });

  const { data: technicians = [] } = useQuery({
    queryKey: ['technicians'],
    queryFn: listTechnicians,
  });

  const { data: detail } = useQuery({
    queryKey: ['agenda', selectedAgendaId],
    queryFn: () => getCatalogAgenda(selectedAgendaId),
    enabled: selectedAgendaId !== '',
  });

  const { data: services = [] } = useQuery({
    queryKey: ['agenda-services', selectedAgendaId],
    queryFn: () => listAgendaServices(selectedAgendaId),
    enabled: selectedAgendaId !== '',
  });

  const { data: performers } = useQuery({
    queryKey: ['agenda-performers', selectedAgendaId],
    queryFn: () => listAgendaPerformers(selectedAgendaId),
    enabled: selectedAgendaId !== '',
  });

  // Re-seed the local availability form whenever the selected agenda changes.
  useEffect(() => {
    setMaxSobreturnos(detail ? String(detail.maxSobreturnosPerDay) : '2');
    setBookingNotes(detail?.bookingNotes ?? '');
    setEditName(detail?.name ?? '');
    setEditDescription(detail?.description ?? '');
    setEditIsActive(detail?.isActive ?? true);
    setAssignServiceId('');
    setAssignDoctorId('');
    setAssignTechnicianId('');
    setEditingHours(null);
    setExceptionDate('');
    setExceptionReason('');
    setExceptionStart('');
    setExceptionEnd('');
    setFormError(null);
  }, [detail]);

  function invalidateCatalog(): void {
    queryClient.invalidateQueries({ queryKey: ['agendas'] });
    queryClient.invalidateQueries({ queryKey: ['agenda', selectedAgendaId] });
    queryClient.invalidateQueries({ queryKey: ['agenda-services', selectedAgendaId] });
    queryClient.invalidateQueries({ queryKey: ['agenda-performers', selectedAgendaId] });
  }

  const create = useMutation({
    mutationFn: createCatalogAgenda,
    onSuccess: (data) => {
      setShowCreate(false);
      setCreateName('');
      setCreateDescription('');
      setFormError(null);
      queryClient.invalidateQueries({ queryKey: ['agendas'] });
      setSelectedAgendaId(data.agendaId);
      showToast('Agenda created', 'success');
    },
    onError: (error) => setFormError(errorMessage(error, 'Unable to create the agenda.')),
  });

  const update = useMutation({
    mutationFn: () =>
      updateCatalogAgenda(selectedAgendaId, {
        name: editName.trim(),
        description: editDescription.trim() === '' ? null : editDescription.trim(),
        isActive: editIsActive,
      }),
    onSuccess: () => {
      setFormError(null);
      showToast('Agenda updated', 'success');
      invalidateCatalog();
    },
    onError: (error) => setFormError(errorMessage(error, 'Unable to update the agenda.')),
  });

  const remove = useMutation({
    mutationFn: deleteCatalogAgenda,
    onSuccess: () => {
      setSelectedAgendaId('');
      setFormError(null);
      showToast('Agenda deleted', 'success');
      queryClient.invalidateQueries({ queryKey: ['agendas'] });
    },
    onError: (error) => setFormError(errorMessage(error, 'Unable to delete the agenda.')),
  });

  const addService = useMutation({
    mutationFn: () =>
      createService(selectedAgendaId, {
        name: serviceName.trim(),
        resourceName: null,
        defaultDurationMinutes: Number(serviceDuration),
      }),
    onSuccess: () => {
      setServiceName('');
      setServiceDuration('30');
      setFormError(null);
      showToast('Service added', 'success');
      queryClient.invalidateQueries({ queryKey: ['agenda-services', selectedAgendaId] });
      queryClient.invalidateQueries({ queryKey: ['agendas'] });
    },
    onError: (error) => setFormError(errorMessage(error, 'Unable to add the service.')),
  });

  const removeService = useMutation({
    mutationFn: (serviceId: string) => deleteService(selectedAgendaId, serviceId),
    onSuccess: () => {
      setFormError(null);
      queryClient.invalidateQueries({ queryKey: ['agenda-services', selectedAgendaId] });
      queryClient.invalidateQueries({ queryKey: ['agendas'] });
    },
    onError: (error) => setFormError(errorMessage(error, 'Unable to remove the service.')),
  });

  const saveAvailability = useMutation({
    mutationFn: () =>
      updateCatalogAgendaAvailability(selectedAgendaId, {
        maxSobreturnosPerDay: Number(maxSobreturnos),
        bookingNotes: bookingNotes.trim() === '' ? null : bookingNotes.trim(),
      }),
    onSuccess: () => {
      setFormError(null);
      showToast('Policy saved', 'success');
      invalidateCatalog();
    },
    onError: (error) => setFormError(errorMessage(error, 'Unable to save the policy.')),
  });

  const saveProfessionalBlocks = useMutation({
    mutationFn: ({ professionalId, blocks }: { professionalId: string; blocks: AvailabilityBlockDto[] }) =>
      updateAgendaProfessionalBlocks(selectedAgendaId, professionalId, { blocks }),
    onSuccess: () => {
      setFormError(null);
      setEditingHours(null);
      showToast('Hours saved', 'success');
      queryClient.invalidateQueries({ queryKey: ['agenda-performers', selectedAgendaId] });
    },
    onError: (error) => setFormError(errorMessage(error, 'Unable to save the hours.')),
  });

  const saveTechnicianBlocks = useMutation({
    mutationFn: ({ technicianId, blocks }: { technicianId: string; blocks: AvailabilityBlockDto[] }) =>
      updateAgendaTechnicianBlocks(selectedAgendaId, technicianId, { blocks }),
    onSuccess: () => {
      setFormError(null);
      setEditingHours(null);
      showToast('Hours saved', 'success');
      queryClient.invalidateQueries({ queryKey: ['agenda-performers', selectedAgendaId] });
    },
    onError: (error) => setFormError(errorMessage(error, 'Unable to save the hours.')),
  });

  const addException = useMutation({
    mutationFn: (): Promise<{ exceptionId: string }> =>
      createCatalogAgendaException(selectedAgendaId, {
        date: exceptionDate,
        start: exceptionStart === '' ? null : exceptionStart,
        end: exceptionEnd === '' ? null : exceptionEnd,
        reason: exceptionReason.trim(),
      }),
    onSuccess: () => {
      setExceptionDate('');
      setExceptionReason('');
      setExceptionStart('');
      setExceptionEnd('');
      setFormError(null);
      showToast('Exception added', 'success');
      invalidateCatalog();
    },
    onError: (error) => setFormError(errorMessage(error, 'Unable to add the exception.')),
  });

  const removeException = useMutation({
    mutationFn: (exceptionId: string) => deleteCatalogAgendaException(selectedAgendaId, exceptionId),
    onSuccess: () => {
      setFormError(null);
      invalidateCatalog();
    },
    onError: (error) => setFormError(errorMessage(error, 'Unable to remove the exception.')),
  });

  const assignDoctor = useMutation({
    mutationFn: () =>
      assignProfessional(selectedAgendaId, {
        professionalId: assignDoctorId,
        serviceId: assignServiceId === '' ? null : assignServiceId,
      }),
    onSuccess: () => {
      setAssignDoctorId('');
      setAssignServiceId('');
      setFormError(null);
      showToast('Professional assigned', 'success');
      queryClient.invalidateQueries({ queryKey: ['agenda-performers', selectedAgendaId] });
    },
    onError: (error) => setFormError(errorMessage(error, 'Unable to assign the professional.')),
  });

  const assignTech = useMutation({
    mutationFn: () =>
      assignTechnician(selectedAgendaId, {
        technicianId: assignTechnicianId,
        serviceId: assignServiceId === '' ? null : assignServiceId,
      }),
    onSuccess: () => {
      setAssignTechnicianId('');
      setAssignServiceId('');
      setFormError(null);
      showToast('Technician assigned', 'success');
      queryClient.invalidateQueries({ queryKey: ['agenda-performers', selectedAgendaId] });
    },
    onError: (error) => setFormError(errorMessage(error, 'Unable to assign the technician.')),
  });

  const unassignDoctor = useMutation({
    mutationFn: (professionalId: string) => unassignProfessional(selectedAgendaId, professionalId),
    onSuccess: () => {
      setFormError(null);
      queryClient.invalidateQueries({ queryKey: ['agenda-performers', selectedAgendaId] });
    },
    onError: (error) => setFormError(errorMessage(error, 'Unable to unassign the professional.')),
  });

  const unassignTech = useMutation({
    mutationFn: (technicianId: string) => unassignTechnician(selectedAgendaId, technicianId),
    onSuccess: () => {
      setFormError(null);
      queryClient.invalidateQueries({ queryKey: ['agenda-performers', selectedAgendaId] });
    },
    onError: (error) => setFormError(errorMessage(error, 'Unable to unassign the technician.')),
  });

  return (
    <div data-testid="agendas-page" className="flex flex-col gap-5">
      <PageHeader
        title={t('agenda.title')}
        description="Named agendas (turneras) with their study services, staff and availability."
        actions={
          !showCreate ? (
            <Button type="button" variant="primary" onClick={() => setShowCreate(true)}>
              {t('agenda.new')}
            </Button>
          ) : undefined
        }
      />

      {formError && <Alert>{formError}</Alert>}

      {showCreate && (
        <Card>
          <CardHeader
            title={t('agenda.new')}
            actions={
              <Button type="button" variant="ghost" onClick={() => setShowCreate(false)}>
                {t('common.cancel')}
              </Button>
            }
          />
          <form
            className="flex flex-col gap-5 p-5"
            noValidate
            onSubmit={(event) => {
              event.preventDefault();
              if (createName.trim() === '') return;
              create.mutate({
                name: createName.trim(),
                description: createDescription.trim() === '' ? null : createDescription.trim(),
              });
            }}
          >
            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
              <Field label={t('agenda.name')} htmlFor="catalog-create-name">
                <Input
                  id="catalog-create-name"
                  value={createName}
                  onChange={(event) => setCreateName(event.target.value)}
                  required
                />
              </Field>
              <Field label={t('agenda.description')} htmlFor="catalog-create-description">
                <Input
                  id="catalog-create-description"
                  value={createDescription}
                  onChange={(event) => setCreateDescription(event.target.value)}
                />
              </Field>
            </div>
            <div className="flex justify-end">
              <Button type="submit" variant="primary" disabled={create.isPending || createName.trim() === ''}>
                Create agenda
              </Button>
            </div>
          </form>
        </Card>
      )}

      <Card>
        <CardHeader title={t('agenda.list')} />
        {isLoadingAgendas ? (
          <div className="p-5 text-[13px] text-muted-2">{t('agenda.loading')}</div>
        ) : agendas.length === 0 ? (
          <EmptyState>{t('agenda.empty')}</EmptyState>
        ) : (
          <Table>
            <thead>
              <tr>
                <Th>{t('agenda.name')}</Th>
                <Th>{t('agenda.description')}</Th>
                <Th>{t('agenda.studies')}</Th>
                <Th>{t('scheduling.status')}</Th>
                <Th>{t('agenda.action')}</Th>
              </tr>
            </thead>
            <tbody>
              {agendas.map((agenda) => (
                <tr key={agenda.id}>
                  <Td>
                    <button
                      type="button"
                      className="font-semibold text-brand hover:underline"
                      onClick={() => setSelectedAgendaId(agenda.id)}
                    >
                      {agenda.name}
                    </button>
                  </Td>
                  <Td>{agenda.description ?? '—'}</Td>
                  <Td>{agenda.serviceCount}</Td>
                  <Td>
                    <Badge tone={agenda.isActive ? 'ok' : 'neutral'}>
                      {agenda.isActive ? t('agenda.active') : t('agenda.inactive')}
                    </Badge>
                  </Td>
                  <Td>
                    <Button
                      type="button"
                      size="sm"
                      variant="secondary"
                      onClick={() => setSelectedAgendaId(agenda.id)}
                    >
                      {t('common.edit')}
                    </Button>
                  </Td>
                </tr>
              ))}
            </tbody>
          </Table>
        )}
      </Card>

      {selectedAgendaId !== '' && detail && (
        <>
          <Card>
            <CardHeader title={`${t('common.edit')} ${detail.name}`} />
            <form
              className="flex flex-col gap-5 p-5"
              noValidate
              onSubmit={(event) => {
                event.preventDefault();
                if (editName.trim() === '') return;
                update.mutate();
              }}
            >
              <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                <Field label={t('agenda.name')} htmlFor="catalog-edit-name">
                  <Input
                    id="catalog-edit-name"
                    value={editName}
                    onChange={(event) => setEditName(event.target.value)}
                    required
                  />
                </Field>
                <Field label={t('agenda.description')} htmlFor="catalog-edit-description">
                  <Input
                    id="catalog-edit-description"
                    value={editDescription}
                    onChange={(event) => setEditDescription(event.target.value)}
                  />
                </Field>
              </div>
              <div className="flex items-end justify-between">
                <label className="inline-flex cursor-pointer items-center gap-2.5 text-[13px] text-text">
                  <input
                    type="checkbox"
                    className="h-4 w-4 rounded-[4px] accent-brand"
                    checked={editIsActive}
                    onChange={(event) => setEditIsActive(event.target.checked)}
                  />
                  Active
                </label>
                <div className="flex gap-2">
                  <Button
                    type="button"
                    variant="danger"
                    disabled={remove.isPending}
                    onClick={() => remove.mutate(selectedAgendaId)}
                  >
                    Delete agenda
                  </Button>
                  <Button type="submit" variant="primary" disabled={update.isPending || editName.trim() === ''}>
                    Save
                  </Button>
                </div>
              </div>
            </form>
          </Card>

          <Card>
            <CardHeader title={t('agenda.studyServices')} />
            <div className="p-5">
              <div className="mb-4 flex flex-wrap items-end gap-3">
                <div className="w-full sm:w-64">
                  <Field label={t('agenda.serviceName')} htmlFor="catalog-service-name">
                    <Input
                      id="catalog-service-name"
                      value={serviceName}
                      onChange={(event) => setServiceName(event.target.value)}
                      placeholder={t('agenda.servicePlaceholder')}
                    />
                  </Field>
                </div>
                <div className="w-full sm:w-32">
                  <Field label={t('agenda.serviceDuration')} htmlFor="catalog-service-duration">
                    <Input
                      id="catalog-service-duration"
                      type="number"
                      min={1}
                      max={480}
                      value={serviceDuration}
                      onChange={(event) => setServiceDuration(event.target.value)}
                    />
                  </Field>
                </div>
                <Button
                  type="button"
                  variant="primary"
                  disabled={addService.isPending || serviceName.trim() === ''}
                  onClick={() => addService.mutate()}
                >
                  Add service
                </Button>
              </div>

              {services.length === 0 ? (
                <EmptyState>{t('agenda.noServices')}</EmptyState>
              ) : (
                <div className="flex flex-col gap-2">
                  {services.map((service) => (
                    <div
                      key={service.id}
                      className="flex items-center justify-between rounded-control border border-line px-3 py-2"
                    >
                      <div>
                        <span className="text-[13px] font-semibold">{service.name}</span>
                        <span className="ml-2 text-[12px] text-muted">
                          {service.defaultDurationMinutes} min
                        </span>
                      </div>
                      <Button
                        type="button"
                        size="sm"
                        variant="danger"
                        disabled={removeService.isPending}
                        onClick={() => removeService.mutate(service.id)}
                      >
                        Remove
                      </Button>
                    </div>
                  ))}
                </div>
              )}
            </div>
          </Card>

          <Card>
            <CardHeader title={t('agenda.availabilityPolicy')} />
            <div className="p-5">
              <div className="mb-5 grid grid-cols-1 gap-4 sm:grid-cols-2">
                <div className="max-w-[200px]">
                  <Field
                    label={t('agenda.maxSobreturnos')}
                    htmlFor="catalog-sobreturnos"
                  >
                    <Input
                      id="catalog-sobreturnos"
                      type="number"
                      min={0}
                      value={maxSobreturnos}
                      onChange={(event) => setMaxSobreturnos(event.target.value)}
                    />
                  </Field>
                </div>
              </div>

              <div className="mb-5">
                <Field
                  label={t('scheduling.observations')}
                  htmlFor="catalog-notes"
                  hint="Shown to whoever books in this agenda."
                >
                  <Textarea
                    id="catalog-notes"
                    rows={3}
                    maxLength={1000}
                    value={bookingNotes}
                    onChange={(event) => setBookingNotes(event.target.value)}
                  />
                </Field>
              </div>

              <div className="flex justify-end">
                <Button
                  type="button"
                  variant="primary"
                  disabled={saveAvailability.isPending}
                  onClick={() => saveAvailability.mutate()}
                >
                  Save policy
                </Button>
              </div>
            </div>
          </Card>

          <Card>
            <CardHeader title={t('agenda.exceptions')} />
            <div className="p-5">
              <div className="mb-4 flex flex-wrap items-end gap-3">
                <div className="w-full sm:w-40">
                  <Field label={t('agenda.date')} htmlFor="catalog-exception-date">
                    <Input
                      id="catalog-exception-date"
                      type="date"
                      value={exceptionDate}
                      onChange={(event) => setExceptionDate(event.target.value)}
                    />
                  </Field>
                </div>
                <div className="w-full sm:w-40">
                  <Field label={t('agenda.reason')} htmlFor="catalog-exception-reason">
                    <Input
                      id="catalog-exception-reason"
                      value={exceptionReason}
                      onChange={(event) => setExceptionReason(event.target.value)}
                      placeholder={t('agenda.reasonPlaceholder')}
                    />
                  </Field>
                </div>
                <div className="w-full sm:w-32">
                  <Field label={t('agenda.startOptional')} htmlFor="catalog-exception-start">
                    <Input
                      id="catalog-exception-start"
                      type="time"
                      value={exceptionStart}
                      onChange={(event) => setExceptionStart(event.target.value)}
                    />
                  </Field>
                </div>
                <div className="w-full sm:w-32">
                  <Field label={t('agenda.endOptional')} htmlFor="catalog-exception-end">
                    <Input
                      id="catalog-exception-end"
                      type="time"
                      value={exceptionEnd}
                      onChange={(event) => setExceptionEnd(event.target.value)}
                    />
                  </Field>
                </div>
                <Button
                  type="button"
                  variant="primary"
                  disabled={addException.isPending || exceptionDate === '' || exceptionReason.trim() === ''}
                  onClick={() => addException.mutate()}
                >
                  Add exception
                </Button>
              </div>

              {detail.exceptions.length === 0 ? (
                <EmptyState>{t('agenda.noExceptions')}</EmptyState>
              ) : (
                <div className="flex flex-col gap-2">
                  {detail.exceptions.map((exception) => {
                    const windowText =
                      exception.start && exception.end
                        ? `${exception.start.slice(0, 5)}–${exception.end.slice(0, 5)}`
                        : 'All day';
                    return (
                      <div
                        key={exception.id}
                        className="flex items-center justify-between rounded-control border border-line px-3 py-2"
                      >
                        <div>
                          <span className="font-mono text-[13px]">{exception.date}</span>
                          <span className="ml-2 text-[12px] text-muted">
                            {windowText} · {exception.reason}
                          </span>
                        </div>
                        <Button
                          type="button"
                          size="sm"
                          variant="danger"
                          disabled={removeException.isPending}
                          onClick={() => removeException.mutate(exception.id)}
                        >
                          Remove
                        </Button>
                      </div>
                    );
                  })}
                </div>
              )}
            </div>
          </Card>

          <Card>
            <CardHeader title={t('agenda.staff')} />
            <div className="p-5">
              <div className="mb-5">
                <div className="mb-2 text-xs font-semibold uppercase tracking-wide text-muted">
                  Assign
                </div>
                <div className="grid grid-cols-1 gap-3 sm:grid-cols-[1fr_1fr_1fr_auto]">
                  <Field label={t('agenda.doctor')} htmlFor="catalog-assign-doctor">
                    <Select
                      id="catalog-assign-doctor"
                      value={assignDoctorId}
                      onChange={(event) => {
                        setAssignDoctorId(event.target.value);
                        setAssignTechnicianId('');
                      }}
                    >
                      <option value="">{t('agenda.selectDoctor')}</option>
                      {professionals.map((professional) => (
                        <option key={professional.id} value={professional.id}>
                          {professional.firstName} {professional.lastName}
                        </option>
                      ))}
                    </Select>
                  </Field>
                  <Field label={t('agenda.technician')} htmlFor="catalog-assign-technician">
                    <Select
                      id="catalog-assign-technician"
                      value={assignTechnicianId}
                      onChange={(event) => {
                        setAssignTechnicianId(event.target.value);
                        setAssignDoctorId('');
                      }}
                    >
                      <option value="">{t('agenda.selectTechnician')}</option>
                      {technicians.map((technician) => (
                        <option key={technician.id} value={technician.id}>
                          {technician.firstName} {technician.lastName}
                        </option>
                      ))}
                    </Select>
                  </Field>
                  <Field label={t('agenda.studyOptional')} htmlFor="catalog-assign-service">
                    <Select
                      id="catalog-assign-service"
                      value={assignServiceId}
                      onChange={(event) => setAssignServiceId(event.target.value)}
                    >
                      <option value="">{t('agenda.allStudies')}</option>
                      {services.map((service) => (
                        <option key={service.id} value={service.id}>
                          {service.name}
                        </option>
                      ))}
                    </Select>
                  </Field>
                  <div className="flex items-end">
                    {assignDoctorId !== '' ? (
                      <Button
                        type="button"
                        variant="primary"
                        disabled={assignDoctor.isPending}
                        onClick={() => assignDoctor.mutate()}
                      >
                        Assign doctor
                      </Button>
                    ) : assignTechnicianId !== '' ? (
                      <Button
                        type="button"
                        variant="primary"
                        disabled={assignTech.isPending}
                        onClick={() => assignTech.mutate()}
                      >
                        Assign technician
                      </Button>
                    ) : null}
                  </div>
                </div>
              </div>

              <div className="mb-2 text-xs font-semibold uppercase tracking-wide text-muted">
                Doctors
              </div>
              {(performers?.professionals.length ?? 0) === 0 ? (
                <p className="mb-4 text-[13px] text-muted-2">{t('agenda.noDoctors')}</p>
              ) : (
                <div className="mb-4 flex flex-col gap-2">
                  {performers?.professionals.map((professional) => (
                    <div key={professional.id} className="rounded-control border border-line">
                      <div className="flex items-center justify-between px-3 py-2">
                        <span className="text-[13px] font-semibold">
                          {professional.lastName.toUpperCase()}, {professional.firstName}
                        </span>
                        <div className="flex gap-2">
                          <Button
                            type="button"
                            size="sm"
                            variant="secondary"
                            onClick={() =>
                              setEditingHours((current) =>
                                current?.id === professional.id
                                  ? null
                                  : { kind: 'professional', id: professional.id }
                              )
                            }
                          >
                            Hours
                          </Button>
                          <Button
                            type="button"
                            size="sm"
                            variant="danger"
                            disabled={unassignDoctor.isPending}
                            onClick={() => unassignDoctor.mutate(professional.id)}
                          >
                            Remove
                          </Button>
                        </div>
                      </div>
                      {editingHours?.id === professional.id && (
                        <PerformerBlocksEditor
                          key={professional.id}
                          blocks={professional.blocks}
                          isSaving={saveProfessionalBlocks.isPending}
                          onSave={(blocks) =>
                            saveProfessionalBlocks.mutate({ professionalId: professional.id, blocks })
                          }
                        />
                      )}
                    </div>
                  ))}
                </div>
              )}

              <div className="mb-2 text-xs font-semibold uppercase tracking-wide text-muted">
                Technicians
              </div>
              {(performers?.technicians.length ?? 0) === 0 ? (
                <p className="text-[13px] text-muted-2">{t('agenda.noTechnicians')}</p>
              ) : (
                <div className="flex flex-col gap-2">
                  {performers?.technicians.map((technician) => (
                    <div key={technician.id} className="rounded-control border border-line">
                      <div className="flex items-center justify-between px-3 py-2">
                        <span className="text-[13px] font-semibold">
                          {technician.lastName.toUpperCase()}, {technician.firstName}
                        </span>
                        <div className="flex gap-2">
                          <Button
                            type="button"
                            size="sm"
                            variant="secondary"
                            onClick={() =>
                              setEditingHours((current) =>
                                current?.id === technician.id
                                  ? null
                                  : { kind: 'technician', id: technician.id }
                              )
                            }
                          >
                            Hours
                          </Button>
                          <Button
                            type="button"
                            size="sm"
                            variant="danger"
                            disabled={unassignTech.isPending}
                            onClick={() => unassignTech.mutate(technician.id)}
                          >
                            Remove
                          </Button>
                        </div>
                      </div>
                      {editingHours?.id === technician.id && (
                        <PerformerBlocksEditor
                          key={technician.id}
                          blocks={technician.blocks}
                          isSaving={saveTechnicianBlocks.isPending}
                          onSave={(blocks) =>
                            saveTechnicianBlocks.mutate({ technicianId: technician.id, blocks })
                          }
                        />
                      )}
                    </div>
                  ))}
                </div>
              )}
            </div>
          </Card>
        </>
      )}
    </div>
  );
}
