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
import { useLanguage } from '../../../i18n/LanguageContext';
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

function describeError(error: unknown, t: (key: string) => string): string {
  const axiosError = error as {
    response?: { status?: number; data?: { code?: string; message?: string } };
  };
  return (
    axiosError.response?.data?.message ??
    t('errors.savePatient')
  );
}

/** The form's persisted-state seed for a patient, used on mount and on reset. */
function seedForm(patient: PatientDto): EditPatientFormData {
  return {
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
  };
}

export function EditPatientDialog({
  patient,
  open,
  onClose,
}: EditPatientDialogProps): ReactElement | null {
  const { t } = useLanguage();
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
    defaultValues: seedForm(patient),
  });

  // Re-seed the form whenever a different patient is opened, so stale edits never leak.
  useEffect(() => {
    reset(seedForm(patient));
  }, [patient, reset]);

  // Closing (Cancel or overlay/Escape) discards unsaved edits: re-seed the form so
  // a later save never submits values the user already abandoned.
  useEffect(() => {
    if (!open) {
      setServerError(null);
      reset(seedForm(patient));
    }
  }, [open, patient, reset]);

  const save = useMutation({
    mutationFn: (request: UpdatePatientRequest) => updatePatient(patient.id, request),
    onSuccess: () => {
      setServerError(null);
      showToast(t('toast.patientSaved'), 'success');
      queryClient.invalidateQueries({ queryKey: ['patients'] });
      queryClient.invalidateQueries({ queryKey: ['patient', patient.id] });
      onClose();
    },
    onError: (error: unknown) => {
      setServerError(describeError(error, t));
      showToast(t('errors.savePatientToast'), 'error');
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
      title={`${t('editPatient.editPrefix')} ${patient.lastName.toUpperCase()}, ${patient.firstName}`}
      titleId="edit-patient-title"
      description={`${patient.documentType} ${patient.documentNumber} · ${t('editPatient.readOnlyFields')}`}
      descriptionId="edit-patient-description"
      footer={
        <>
          <Button
            type="submit"
            variant="primary"
            form="edit-patient-form"
            disabled={save.isPending}
          >
            {save.isPending ? t('editPatient.saving') : t('editPatient.savePatient')}
          </Button>
          <Button
            type="button"
            variant="secondary"
            onClick={onClose}
            disabled={save.isPending}
          >
            {t('common.cancel')}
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
            {t('newPatient.identity')}
          </legend>
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <Field label={t('patientForm.documentType')} htmlFor="edit-patient-document-type">
              <Input
                id="edit-patient-document-type"
                value={patient.documentType}
                disabled
              />
            </Field>

            <Field label={t('patientForm.documentNumber')} htmlFor="edit-patient-document-number">
              <Input
                id="edit-patient-document-number"
                value={patient.documentNumber}
                disabled
              />
            </Field>

            <Field
              label={t('patientForm.firstName')}
              htmlFor="edit-patient-first-name"
              error={errors.firstName?.message}
            >
              <Input id="edit-patient-first-name" {...register('firstName')} />
            </Field>

            <Field
              label={t('patientForm.lastName')}
              htmlFor="edit-patient-last-name"
              error={errors.lastName?.message}
            >
              <Input id="edit-patient-last-name" {...register('lastName')} />
            </Field>

            <Field
              label={t('patientForm.birthDate')}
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
              label={t('patientForm.responsibleId')}
              htmlFor="edit-patient-responsible"
              error={errors.responsiblePatientId?.message}
              hint={t('patientForm.responsibleHint')}
            >
              <Input
                id="edit-patient-responsible"
                placeholder={t('patientForm.responsibleHint')}
                {...register('responsiblePatientId')}
              />
            </Field>
          </div>
        </fieldset>

        <fieldset className="mb-5">
          <legend className="mb-3 text-[11px] font-semibold uppercase tracking-wide text-muted">
            {t('newPatient.contact')}
          </legend>
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <Field
              label={t('patientForm.mobilePhone')}
              htmlFor="edit-patient-mobile-phone"
              error={errors.contact?.mobilePhone?.message}
            >
              <Input
                id="edit-patient-mobile-phone"
                {...register('contact.mobilePhone')}
              />
            </Field>

            <Field
              label={t('patientForm.landlinePhone')}
              htmlFor="edit-patient-landline-phone"
            >
              <Input
                id="edit-patient-landline-phone"
                {...register('contact.landlinePhone')}
              />
            </Field>

            <div className="sm:col-span-2">
              <Field
                label={t('patientForm.email')}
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
            {t('patientForm.address')}
          </legend>
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <Field
              label={t('newPatient.street')}
              htmlFor="edit-patient-street"
              error={errors.address?.street?.message}
            >
              <Input id="edit-patient-street" {...register('address.street')} />
            </Field>

            <Field
              label={t('newPatient.number')}
              htmlFor="edit-patient-number"
              error={errors.address?.number?.message}
            >
              <Input id="edit-patient-number" {...register('address.number')} />
            </Field>

            <Field
              label={t('patientForm.city')}
              htmlFor="edit-patient-city"
              error={errors.address?.city?.message}
            >
              <Input id="edit-patient-city" {...register('address.city')} />
            </Field>

            <Field
              label={t('patientForm.province')}
              htmlFor="edit-patient-province"
              error={errors.address?.province?.message}
            >
              <Input id="edit-patient-province" {...register('address.province')} />
            </Field>

            <Field
              label={t('patientForm.postalCode')}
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
