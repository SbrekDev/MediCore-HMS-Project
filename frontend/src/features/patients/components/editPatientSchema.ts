import { z } from 'zod';
import { calculateAge, MINOR_AGE, parseIsoDate } from './patientFormSchema';

const RESPONSIBLE_ID_PATTERN =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

function todayUtc(): Date {
  const now = new Date();
  return new Date(Date.UTC(now.getFullYear(), now.getMonth(), now.getDate()));
}

/**
 * Editable patient fields. Document type and number are identity and stay read-only,
 * so they are absent from this schema (mirroring the `PUT /api/patients/{id}` contract).
 */
export const editPatientSchema = z
  .object({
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
          context.addIssue({ code: 'custom', message: 'Birth date cannot be in the future' });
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
    responsiblePatientId: z
      .string()
      .refine(
        (value) => value.trim().length === 0 || RESPONSIBLE_ID_PATTERN.test(value.trim()),
        'Enter a valid patient id (UUID)'
      ),
  })
  .refine(
    (values) => {
      const age = calculateAge(values.birthDate);
      if (age === null) {
        return false;
      }
      if (age < MINOR_AGE) {
        return values.responsiblePatientId.trim().length > 0;
      }
      return true;
    },
    {
      message: 'A responsible patient is required for minors',
      path: ['responsiblePatientId'],
    }
  );

export type EditPatientFormData = z.infer<typeof editPatientSchema>;
