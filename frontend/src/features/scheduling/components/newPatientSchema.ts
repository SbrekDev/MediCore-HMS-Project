import { z } from 'zod';
import type { DocumentType } from '../../patients/types';
import { DOCUMENT_TYPES, parseIsoDate } from '../../patients/components/patientFormSchema';
import { translate } from '../../../i18n/messages';

function todayUtc(): Date {
  const now = new Date();
  return new Date(Date.UTC(now.getFullYear(), now.getMonth(), now.getDate()));
}

export const newPatientSchema = z
  .object({
    documentType: z.enum(DOCUMENT_TYPES as [DocumentType, ...DocumentType[]]),
    documentNumber: z.string().min(1, { error: () => translate('validation.required') }),
    firstName: z.string().min(1, { error: () => translate('validation.required') }),
    lastName: z.string().min(1, { error: () => translate('validation.required') }),
    birthDate: z
      .string()
      .min(1, { error: () => translate('validation.required') })
      .superRefine((value, context) => {
        const parsed = parseIsoDate(value);
        if (!parsed) {
          context.addIssue({ code: 'custom', message: translate('validation.validDate') });
          return;
        }
        if (parsed > todayUtc()) {
          context.addIssue({
            code: 'custom',
            message: translate('validation.futureDate'),
          });
        }
      }),
    contact: z.object({
      mobilePhone: z.string().min(1, { error: () => translate('validation.required') }),
      landlinePhone: z.string(),
      email: z.string(),
    }),
    address: z.object({
      street: z.string().min(1, { error: () => translate('validation.required') }),
      number: z.string().min(1, { error: () => translate('validation.required') }),
      city: z.string().min(1, { error: () => translate('validation.required') }),
      province: z.string().min(1, { error: () => translate('validation.required') }),
      postalCode: z.string().min(1, { error: () => translate('validation.required') }),
    }),
  });

export type NewPatientFormData = z.infer<typeof newPatientSchema>;

export function emptyToNull(value: string): string | null {
  return value.trim().length > 0 ? value : null;
}
