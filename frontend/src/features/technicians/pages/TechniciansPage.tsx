import { useState } from 'react';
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
  Table,
  Td,
  Th,
} from '../../../components/ui';
import { useLanguage } from '../../../i18n/LanguageContext';
import { createTechnician, listTechnicians, updateTechnician } from '../api';
import { useToast } from '../../../components/ui/toast';
import type {
  CreateTechnicianRequest,
  TechnicianDto,
  UpdateTechnicianRequest,
} from '../types';

function errorMessage(error: unknown, fallback: string): string {
  const data = (error as { response?: { data?: { message?: string } } } | undefined)
    ?.response?.data;
  return data?.message ?? fallback;
}

interface TechnicianFormProps {
  initial: { firstName: string; lastName: string; registrationNumber: string } | null;
  isSaving: boolean;
  serverError: string | null;
  onCancel: () => void;
  onSubmit: (request: CreateTechnicianRequest) => void;
}

function TechnicianForm({
  initial,
  isSaving,
  serverError,
  onCancel,
  onSubmit,
}: TechnicianFormProps) {
  const [firstName, setFirstName] = useState(initial?.firstName ?? '');
  const [lastName, setLastName] = useState(initial?.lastName ?? '');
  const [registrationNumber, setRegistrationNumber] = useState(
    initial?.registrationNumber ?? ''
  );

  return (
    <form
      noValidate
      onSubmit={(event) => {
        event.preventDefault();
        onSubmit({
          firstName: firstName.trim(),
          lastName: lastName.trim(),
          registrationNumber: registrationNumber.trim() === '' ? null : registrationNumber.trim(),
        });
      }}
      className="flex flex-col gap-5 p-5"
    >
      {serverError && <Alert>{serverError}</Alert>}

      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
        <Field label="First name" htmlFor="technician-first-name">
          <Input
            id="technician-first-name"
            value={firstName}
            onChange={(event) => setFirstName(event.target.value)}
            required
          />
        </Field>
        <Field label="Last name" htmlFor="technician-last-name">
          <Input
            id="technician-last-name"
            value={lastName}
            onChange={(event) => setLastName(event.target.value)}
            required
          />
        </Field>
      </div>

      <div className="max-w-xs">
        <Field
          label="Registration number"
          htmlFor="technician-registration"
          hint="Optional. Identifies the technician in their professional body."
        >
          <Input
            id="technician-registration"
            value={registrationNumber}
            onChange={(event) => setRegistrationNumber(event.target.value)}
            placeholder="e.g. TEC-1001"
          />
        </Field>
      </div>

      <div className="flex justify-end gap-2">
        <Button type="button" variant="ghost" onClick={onCancel}>
          Cancel
        </Button>
        <Button type="submit" variant="primary" disabled={isSaving || firstName.trim() === '' || lastName.trim() === ''}>
          Save technician
        </Button>
      </div>
    </form>
  );
}

export function TechniciansPage() {
  const queryClient = useQueryClient();
  const { showToast } = useToast();
  const { t } = useLanguage();
  const [showForm, setShowForm] = useState(false);
  const [editing, setEditing] = useState<TechnicianDto | null>(null);
  const [formError, setFormError] = useState<string | null>(null);

  const {
    data: technicians = [],
    isLoading,
    isError,
  } = useQuery({ queryKey: ['technicians'], queryFn: listTechnicians });

  const create = useMutation({
    mutationFn: createTechnician,
    onSuccess: () => {
      setShowForm(false);
      setFormError(null);
      showToast('Technician registered', 'success');
      queryClient.invalidateQueries({ queryKey: ['technicians'] });
    },
    onError: (error) => {
      setFormError(errorMessage(error, 'Unable to register the technician. Please try again.'));
    },
  });

  const update = useMutation({
    mutationFn: ({ id, request }: { id: string; request: UpdateTechnicianRequest }) =>
      updateTechnician(id, request),
    onSuccess: () => {
      setEditing(null);
      setFormError(null);
      showToast('Technician updated', 'success');
      queryClient.invalidateQueries({ queryKey: ['technicians'] });
    },
    onError: (error) => {
      setFormError(errorMessage(error, 'Unable to update the technician. Please try again.'));
    },
  });

  function handleEditSubmit(request: CreateTechnicianRequest): void {
    if (!editing) return;
    update.mutate({
      id: editing.id,
      request: { ...request, isActive: editing.isActive },
    });
  }

  return (
    <div data-testid="technicians-page" className="flex flex-col gap-5">
      <PageHeader
        title={t('technicians.title')}
        description={t('technicians.description')}
        actions={
          !showForm && !editing ? (
            <Button type="button" variant="primary" onClick={() => setShowForm(true)}>
              {t('technicians.new')}
            </Button>
          ) : undefined
        }
      />

      {showForm && (
        <Card>
          <CardHeader title={t('technicians.new')} />
          <TechnicianForm
            initial={null}
            isSaving={create.isPending}
            serverError={formError}
            onCancel={() => {
              setShowForm(false);
              setFormError(null);
            }}
            onSubmit={(request) => create.mutate(request)}
          />
        </Card>
      )}

      {editing && (
        <Card>
          <CardHeader title={`Edit ${editing.firstName} ${editing.lastName}`} />
          <TechnicianForm
            initial={{
              firstName: editing.firstName,
              lastName: editing.lastName,
              registrationNumber: editing.registrationNumber ?? '',
            }}
            isSaving={update.isPending}
            serverError={formError}
            onCancel={() => {
              setEditing(null);
              setFormError(null);
            }}
            onSubmit={handleEditSubmit}
          />
        </Card>
      )}

      <Card>
        <CardHeader title={t('technicians.directory')} />
        {isError ? (
          <div className="p-5">
            <Alert>Unable to load technicians. Please try again.</Alert>
          </div>
        ) : isLoading ? (
          <div className="p-5 text-[13px] text-muted-2">Loading technicians…</div>
        ) : technicians.length === 0 ? (
          <EmptyState>No technicians registered.</EmptyState>
        ) : (
          <Table>
            <thead>
              <tr>
                <Th>Name</Th>
                <Th>Registration</Th>
                <Th>Services</Th>
                <Th>Status</Th>
                <Th>Action</Th>
              </tr>
            </thead>
            <tbody>
              {technicians.map((technician) => (
                <tr key={technician.id}>
                  <Td>
                    <span className="font-semibold">
                      {technician.lastName.toUpperCase()}, {technician.firstName}
                    </span>
                  </Td>
                  <Td>{technician.registrationNumber ?? '—'}</Td>
                  <Td>
                    <div className="flex flex-wrap gap-1.5">
                      {technician.services.length === 0 ? (
                        <span className="text-muted-2">—</span>
                      ) : (
                        technician.services.map((service) => (
                          <Badge key={service.id} tone="brand">
                            {service.name}
                          </Badge>
                        ))
                      )}
                    </div>
                  </Td>
                  <Td>
                    <Badge tone={technician.isActive ? 'ok' : 'neutral'}>
                      {technician.isActive ? 'Active' : 'Inactive'}
                    </Badge>
                  </Td>
                  <Td>
                    <Button
                      type="button"
                      size="sm"
                      variant="secondary"
                      onClick={() => {
                        setEditing(technician);
                        setShowForm(false);
                        setFormError(null);
                      }}
                    >
                      Edit
                    </Button>
                  </Td>
                </tr>
              ))}
            </tbody>
          </Table>
        )}
      </Card>
    </div>
  );
}
