import { z } from 'zod';
import type { DocumentType } from '../../patients/types';
import { DOCUMENT_TYPES, parseIsoDate } from '../../patients/components/patientFormSchema';

function todayUtc(): Date {
  const now = new Date();
  return new Date(Date.UTC(now.getFullYear(), now.getMonth(), now.getDate()));
}

export const newPatientSchema = z
  .object({
    documentType: z.enum(DOCUMENT_TYPES as [DocumentType, ...DocumentType[]]),
    documentNumber: z.string().min(1, 'Required'),
    firstName: z.string().min(1, 'Required'),
    lastName: z.string().min(1, 'Required'),
    birthDate: z
      .string()
      .min(1, 'Required')
      .superRefine((value, context) => {
        const parsed = parseIsoDate(value);
        if (!parsed) {
          context.addIssue({ code: 'custom', message: 'Enter a valid date' });
          return;
        }
        if (parsed > todayUtc()) {
          context.addIssue({
            code: 'custom',
            message: 'Birth date cannot be in the future',
          });
        }
      }),
    contact: z.object({
      mobilePhone: z.string().min(1, 'Required'),
      landlinePhone: z.string(),
      email: z.string(),
    }),
    address: z.object({
      street: z.string().min(1, 'Required'),
      number: z.string().min(1, 'Required'),
      city: z.string().min(1, 'Required'),
      province: z.string().min(1, 'Required'),
      postalCode: z.string().min(1, 'Required'),
    }),
  });

export type NewPatientFormData = z.infer<typeof newPatientSchema>;

export function emptyToNull(value: string): string | null {
  return value.trim().length > 0 ? value : null;
}
