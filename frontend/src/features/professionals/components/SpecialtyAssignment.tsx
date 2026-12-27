import type { ChangeEvent } from 'react';
import { useState, type FormEvent } from 'react';
import {
  Button,
  Field,
  Input,
  Select,
  Checkbox,
} from '../../../components/ui';
import type {
  AssignSpecialtyRequest,
  ProfessionalDto,
  SpecialtyDto,
} from '../types';
import { useLanguage } from '../../../i18n/LanguageContext';

interface SpecialtyAssignmentProps {
  professional: ProfessionalDto;
  specialties: SpecialtyDto[];
  isLoading: boolean;
  onAssign: (specialtyId: string, request: AssignSpecialtyRequest) => void;
  onCancel: () => void;
}

export function SpecialtyAssignment({
  professional,
  specialties,
  isLoading,
  onAssign,
  onCancel,
}: SpecialtyAssignmentProps) {
  const { t } = useLanguage();
  const [specialtyId, setSpecialtyId] = useState('');
  const [isPrimary, setIsPrimary] = useState(false);
  const [durationOverride, setDurationOverride] = useState('');

  function handleSubmit(event: FormEvent<HTMLFormElement>): void {
    event.preventDefault();
    if (specialtyId === '') return;
    const parsed = durationOverride === '' ? null : Number(durationOverride);
    onAssign(specialtyId, {
      isPrimary,
      durationOverrideMinutes: parsed,
    });
  }

  return (
    <form onSubmit={handleSubmit} className="flex flex-col gap-4">
      <Field label={t('specialtyAssignment.specialty')} htmlFor="specialty">
        <Select
          id="specialty"
          value={specialtyId}
          onChange={(event) => setSpecialtyId(event.target.value)}
          required
        >
          <option value="">{t('specialtyAssignment.selectSpecialty')}</option>
          {specialties.map((specialty) => (
            <option key={specialty.id} value={specialty.id}>
              {specialty.name}
            </option>
          ))}
        </Select>
      </Field>

      <div className="rounded-card border border-line bg-canvas p-4">
        <Checkbox
          id="isPrimary"
          checked={isPrimary}
          onChange={(event: ChangeEvent<HTMLInputElement>) => setIsPrimary(event.target.checked)}
          label={`${t('specialtyAssignment.primary')} ${professional.firstName} ${professional.lastName}${t('specialtyAssignment.primarySuffix')}`}
        />
      </div>

      <Field
        label={t('specialtyAssignment.durationOverride')}
        htmlFor="durationOverride"
      >
        <Input
          id="durationOverride"
          type="number"
          value={durationOverride}
          onChange={(event) => setDurationOverride(event.target.value)}
          placeholder={t('specialtyAssignment.durationPlaceholder')}
        />
      </Field>

      <div className="flex items-center gap-2">
        <Button
          type="submit"
          variant="primary"
          disabled={isLoading || specialtyId === ''}
        >
          {t('specialtyAssignment.saveAssignment')}
        </Button>
        <Button type="button" variant="secondary" onClick={onCancel}>
          {t('common.cancel')}
        </Button>
      </div>
    </form>
  );
}
