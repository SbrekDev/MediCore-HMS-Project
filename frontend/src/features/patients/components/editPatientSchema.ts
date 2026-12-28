import { z } from 'zod';
import { calculateAge, MINOR_AGE, parseIsoDate } from './patientFormSchema';
import { translate } from '../../../i18n/messages';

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
          context.addIssue({ code: 'custom', message: translate('validation.futureDate') });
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
    responsiblePatientId: z
      .string()
      .refine(
        (value) => value.trim().length === 0 || RESPONSIBLE_ID_PATTERN.test(value.trim()),
        { error: () => translate('validation.responsibleUuid') }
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
      error: () => translate('validation.responsibleRequired'),
      path: ['responsiblePatientId'],
    }
  );

export type EditPatientFormData = z.infer<typeof editPatientSchema>;
