import { useEffect, useState, type ReactElement } from 'react';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import {
  Alert,
  Button,
  Dialog,
  Field,
  Input,
} from '../../../components/ui';
import { useToast } from '../../../components/ui/toast';
import { updatePatient } from '../api';
import type { PatientDto, UpdatePatientRequest } from '../types';
import {
  editPatientSchema,
  type EditPatientFormData,
} from './editPatientSchema';

interface EditPatientDialogProps {
  patient: PatientDto;
  open: boolean;
  onClose: () => void;
}

function emptyToNull(value: string): string | null {
  return value.trim().length > 0 ? value.trim() : null;
}

/** `yyyy-MM-dd` for the date input, from the API's ISO timestamp. */
function toDateInputValue(birthDate: string): string {
  return birthDate.slice(0, 10);
}

function describeError(error: unknown): string {
  const axiosError = error as {
    response?: { status?: number; data?: { code?: string; message?: string } };
  };
  return (
    axiosError.response?.data?.message ??
    'Unable to save the patient. Please try again.'
  );
}

export function EditPatientDialog({
  patient,
  open,
  onClose,
}: EditPatientDialogProps): ReactElement | null {
  const queryClient = useQueryClient();
  const { showToast } = useToast();
  const [serverError, setServerError] = useState<string | null>(null);

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<EditPatientFormData>({
    resolver: zodResolver(editPatientSchema),
    defaultValues: {
      firstName: patient.firstName,
      lastName: patient.lastName,
      birthDate: toDateInputValue(patient.birthDate),
      contact: {
        mobilePhone: patient.contact.mobilePhone,
        landlinePhone: patient.contact.landlinePhone ?? '',
        email: patient.contact.email ?? '',
      },
      address: {
        street: patient.address.street,
        number: patient.address.number,
        city: patient.address.city,
        province: patient.address.province,
        postalCode: patient.address.postalCode,
      },
      responsiblePatientId: patient.responsiblePatientId ?? '',
    },
  });

  // Re-seed the form whenever a different patient is opened, so stale edits never leak.
  useEffect(() => {
    reset({
      firstName: patient.firstName,
      lastName: patient.lastName,
      birthDate: toDateInputValue(patient.birthDate),
      contact: {
        mobilePhone: patient.contact.mobilePhone,
        landlinePhone: patient.contact.landlinePhone ?? '',
        email: patient.contact.email ?? '',
      },
      address: {
        street: patient.address.street,
        number: patient.address.number,
        city: patient.address.city,
        province: patient.address.province,
        postalCode: patient.address.postalCode,
      },
      responsiblePatientId: patient.responsiblePatientId ?? '',
    });
  }, [patient, reset]);

  const save = useMutation({
    mutationFn: (request: UpdatePatientRequest) => updatePatient(patient.id, request),
    onSuccess: () => {
      setServerError(null);
      showToast('Patient saved', 'success');
      queryClient.invalidateQueries({ queryKey: ['patients'] });
      queryClient.invalidateQueries({ queryKey: ['patient', patient.id] });
      onClose();
    },
    onError: (error: unknown) => {
      setServerError(describeError(error));
      showToast('Unable to save the patient', 'error');
    },
  });

  function submitForm(values: EditPatientFormData): void {
    setServerError(null);
    const request: UpdatePatientRequest = {
      firstName: values.firstName,
      lastName: values.lastName,
      birthDate: values.birthDate,
      contact: {
        mobilePhone: values.contact.mobilePhone,
        landlinePhone: emptyToNull(values.contact.landlinePhone),
        email: emptyToNull(values.contact.email),
      },
      address: values.address,
      responsiblePatientId: emptyToNull(values.responsiblePatientId),
    };
    save.mutate(request);
  }

  return (
    <Dialog
      open={open}
      onClose={onClose}
      title={`Edit ${patient.lastName.toUpperCase()}, ${patient.firstName}`}
      titleId="edit-patient-title"
      description={`${patient.documentType} ${patient.documentNumber} · identity fields are read-only`}
      descriptionId="edit-patient-description"
      footer={
        <>
          <Button
            type="submit"
            variant="primary"
            form="edit-patient-form"
            disabled={save.isPending}
          >
            {save.isPending ? 'Saving…' : 'Save patient'}
          </Button>
          <Button
            type="button"
            variant="secondary"
            onClick={onClose}
            disabled={save.isPending}
          >
            Cancel
          </Button>
        </>
      }
    >
      <form
        id="edit-patient-form"
        onSubmit={handleSubmit(submitForm)}
        noValidate
        className="px-5 py-4"
      >
        {serverError && (
          <div className="mb-4">
            <Alert>{serverError}</Alert>
          </div>
        )}

        <fieldset className="mb-5">
          <legend className="mb-3 text-[11px] font-semibold uppercase tracking-wide text-muted">
            Identity
          </legend>
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <Field label="Document type" htmlFor="edit-patient-document-type">
              <Input
                id="edit-patient-document-type"
                value={patient.documentType}
                disabled
              />
            </Field>

            <Field label="Document number" htmlFor="edit-patient-document-number">
              <Input
                id="edit-patient-document-number"
                value={patient.documentNumber}
                disabled
              />
            </Field>

            <Field
              label="First name"
              htmlFor="edit-patient-first-name"
              error={errors.firstName?.message}
            >
              <Input id="edit-patient-first-name" {...register('firstName')} />
            </Field>

            <Field
              label="Last name"
              htmlFor="edit-patient-last-name"
              error={errors.lastName?.message}
            >
              <Input id="edit-patient-last-name" {...register('lastName')} />
            </Field>

            <Field
              label="Birth date"
              htmlFor="edit-patient-birth-date"
              error={errors.birthDate?.message}
            >
              <Input
                id="edit-patient-birth-date"
                type="date"
                {...register('birthDate')}
              />
            </Field>

            <Field
              label="Responsible patient ID"
              htmlFor="edit-patient-responsible"
              error={errors.responsiblePatientId?.message}
              hint="Patient id (UUID), required for minors"
            >
              <Input
                id="edit-patient-responsible"
                placeholder="Patient id (UUID), required for minors"
                {...register('responsiblePatientId')}
              />
            </Field>
          </div>
        </fieldset>

        <fieldset className="mb-5">
          <legend className="mb-3 text-[11px] font-semibold uppercase tracking-wide text-muted">
            Contact
          </legend>
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <Field
              label="Mobile phone"
              htmlFor="edit-patient-mobile-phone"
              error={errors.contact?.mobilePhone?.message}
            >
              <Input
                id="edit-patient-mobile-phone"
                {...register('contact.mobilePhone')}
              />
            </Field>

            <Field
              label="Landline phone"
              htmlFor="edit-patient-landline-phone"
            >
              <Input
                id="edit-patient-landline-phone"
                {...register('contact.landlinePhone')}
              />
            </Field>

            <div className="sm:col-span-2">
              <Field
                label="Email"
                htmlFor="edit-patient-email"
                error={errors.contact?.email?.message}
              >
                <Input
                  id="edit-patient-email"
                  type="email"
                  {...register('contact.email')}
                />
              </Field>
            </div>
          </div>
        </fieldset>

        <fieldset>
          <legend className="mb-3 text-[11px] font-semibold uppercase tracking-wide text-muted">
            Address
          </legend>
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <Field
              label="Street"
              htmlFor="edit-patient-street"
              error={errors.address?.street?.message}
            >
              <Input id="edit-patient-street" {...register('address.street')} />
            </Field>

            <Field
              label="Number"
              htmlFor="edit-patient-number"
              error={errors.address?.number?.message}
            >
              <Input id="edit-patient-number" {...register('address.number')} />
            </Field>

            <Field
              label="City"
              htmlFor="edit-patient-city"
              error={errors.address?.city?.message}
            >
              <Input id="edit-patient-city" {...register('address.city')} />
            </Field>

            <Field
              label="Province"
              htmlFor="edit-patient-province"
              error={errors.address?.province?.message}
            >
              <Input id="edit-patient-province" {...register('address.province')} />
            </Field>

            <Field
              label="Postal code"
              htmlFor="edit-patient-postal-code"
              error={errors.address?.postalCode?.message}
            >
              <Input id="edit-patient-postal-code" {...register('address.postalCode')} />
            </Field>
          </div>
        </fieldset>
      </form>
    </Dialog>
  );
}
