import { useMemo, useState, type ReactElement } from 'react';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import {
  Alert,
  Button,
  Dialog,
  Field,
  Input,
  Select,
} from '../../../components/ui';
import { createPatient, getPatient } from '../../patients/api';
import type { CreatePatientRequest, PatientDto } from '../../patients/types';
import {
  calculateAge,
  MINOR_AGE,
} from '../../patients/components/patientFormSchema';
import {
  emptyToNull,
  newPatientSchema,
  type NewPatientFormData,
} from './newPatientSchema';
import { useLanguage } from '../../../i18n/LanguageContext';

interface NewPatientDialogProps {
  open: boolean;
  onClose: () => void;
  onSuccess: (patient: PatientDto) => void;
}

function describeError(error: unknown): string {
  const axiosError = error as {
    response?: { status?: number; data?: { code?: string; message?: string } };
  };
  if (
    axiosError.response?.status === 409 &&
    axiosError.response.data?.code === 'Patient.DuplicateDocument'
  ) {
    return 'A patient with this document already exists.';
  }
  return (
    axiosError.response?.data?.message ??
    'Unable to register the patient. Please try again.'
  );
}

export function NewPatientDialog({
  open,
  onClose,
  onSuccess,
}: NewPatientDialogProps): ReactElement | null {
  const queryClient = useQueryClient();
  const { t } = useLanguage();
  const [serverError, setServerError] = useState<string | null>(null);

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<NewPatientFormData>({
    resolver: zodResolver(newPatientSchema),
    defaultValues: {
      documentType: 'DNI',
      documentNumber: '',
      firstName: '',
      lastName: '',
      birthDate: '',
      contact: { mobilePhone: '', landlinePhone: '', email: '' },
      address: {
        street: '',
        number: '',
        city: '',
        province: '',
        postalCode: '',
      },
    },
  });

  function resetAndClose(): void {
    setServerError(null);
    reset();
    onClose();
  }

  const create = useMutation({
    mutationFn: createPatient,
    onSuccess: async ({ patientId }) => {
      queryClient.invalidateQueries({ queryKey: ['patients'] });

      try {
        const patient = await getPatient(patientId);
        onSuccess(patient);
        resetAndClose();
      } catch {
        setServerError(
          'Patient was created but could not be loaded. Please try again.'
        );
      }
    },
    onError: (error: unknown) => {
      setServerError(describeError(error));
    },
  });

  const documentTypeOptions = useMemo(
    () => ['DNI', 'Pasaporte', 'DNIExtranjero', 'LC', 'LE'] as const,
    []
  );

  function submitForm(values: NewPatientFormData): void {
    const age = calculateAge(values.birthDate);
    if (age === null || age < MINOR_AGE) {
      setServerError(
        'A responsible adult must be recorded first before creating a minor patient.'
      );
      return;
    }

    const request: CreatePatientRequest = {
      documentType: values.documentType,
      documentNumber: values.documentNumber,
      firstName: values.firstName,
      lastName: values.lastName,
      birthDate: values.birthDate,
      contact: {
        mobilePhone: values.contact.mobilePhone,
        landlinePhone: emptyToNull(values.contact.landlinePhone),
        email: emptyToNull(values.contact.email),
      },
      address: values.address,
      responsiblePatientId: null,
    };
    create.mutate(request);
  }

  return (
    <Dialog
      open={open}
      onClose={resetAndClose}
      title={t('newPatient.title')}
      titleId="new-patient-title"
      description={t('newPatient.description')}
      descriptionId="new-patient-description"
      footer={
        <>
          <Button
            type="submit"
            variant="primary"
            form="new-patient-form"
            disabled={create.isPending}
          >
            {create.isPending ? t('newPatient.creating') : t('newPatient.create')}
          </Button>
          <Button
            type="button"
            variant="secondary"
            onClick={onClose}
            disabled={create.isPending}
          >
            {t('common.cancel')}
          </Button>
          <span className="ml-auto text-[12px] text-muted-2">
            {t('newPatient.afterCreate')}
          </span>
        </>
      }
    >
      <form
        id="new-patient-form"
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
            <Field
              label={t('patientForm.documentType')}
              htmlFor="new-patient-document-type"
              error={errors.documentType?.message}
            >
              <Select
                id="new-patient-document-type"
                {...register('documentType')}
              >
                {documentTypeOptions.map((type) => (
                  <option key={type} value={type}>
                    {type}
                  </option>
                ))}
              </Select>
            </Field>

            <Field
              label={t('patientForm.documentNumber')}
              htmlFor="new-patient-document-number"
              error={errors.documentNumber?.message}
              hint={t('newPatient.documentHint')}
            >
              <Input
                id="new-patient-document-number"
                {...register('documentNumber')}
              />
            </Field>

            <Field
              label={t('patientForm.firstName')}
              htmlFor="new-patient-first-name"
              error={errors.firstName?.message}
            >
              <Input id="new-patient-first-name" {...register('firstName')} />
            </Field>

            <Field
              label={t('patientForm.lastName')}
              htmlFor="new-patient-last-name"
              error={errors.lastName?.message}
            >
              <Input id="new-patient-last-name" {...register('lastName')} />
            </Field>

            <Field
              label={t('patientForm.birthDate')}
              htmlFor="new-patient-birth-date"
              error={errors.birthDate?.message}
              hint={t('newPatient.birthDateHint')}
            >
              <Input
                id="new-patient-birth-date"
                type="date"
                {...register('birthDate')}
              />
            </Field>

            <Field
              label={t('newPatient.responsibleAdult')}
              htmlFor="new-patient-responsible-note"
            >
              <div
                id="new-patient-responsible-note"
                className="rounded-control border border-line bg-canvas px-3 py-2 text-[13px] text-muted"
              >
                {t('newPatient.responsibleHint')}
              </div>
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
              htmlFor="new-patient-mobile-phone"
              error={errors.contact?.mobilePhone?.message}
            >
              <Input
                id="new-patient-mobile-phone"
                {...register('contact.mobilePhone')}
              />
            </Field>

            <Field
              label={t('patientForm.landlinePhone')}
              htmlFor="new-patient-landline-phone"
            >
              <Input
                id="new-patient-landline-phone"
                {...register('contact.landlinePhone')}
              />
            </Field>

            <div className="sm:col-span-2">
              <Field
                label={t('patientForm.email')}
                htmlFor="new-patient-email"
                error={errors.contact?.email?.message}
              >
                <Input
                  id="new-patient-email"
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
              htmlFor="new-patient-street"
              error={errors.address?.street?.message}
            >
              <Input id="new-patient-street" {...register('address.street')} />
            </Field>

            <Field
              label={t('newPatient.number')}
              htmlFor="new-patient-number"
              error={errors.address?.number?.message}
            >
              <Input id="new-patient-number" {...register('address.number')} />
            </Field>

            <Field
              label={t('patientForm.city')}
              htmlFor="new-patient-city"
              error={errors.address?.city?.message}
            >
              <Input id="new-patient-city" {...register('address.city')} />
            </Field>

            <Field
              label={t('patientForm.province')}
              htmlFor="new-patient-province"
              error={errors.address?.province?.message}
            >
              <Input
                id="new-patient-province"
                {...register('address.province')}
              />
            </Field>

            <Field
              label={t('patientForm.postalCode')}
              htmlFor="new-patient-postal-code"
              error={errors.address?.postalCode?.message}
            >
              <Input
                id="new-patient-postal-code"
                {...register('address.postalCode')}
              />
            </Field>

            <Field label={t('newPatient.medicalRecord')} htmlFor="new-patient-record-note">
              <div
                id="new-patient-record-note"
                className="rounded-control border border-line bg-canvas px-3 py-2 text-[13px] text-muted"
              >
                {t('newPatient.medicalRecordNote')}
              </div>
            </Field>
          </div>
        </fieldset>
      </form>
    </Dialog>
  );
}
