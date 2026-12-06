import { useEffect } from 'react';
import { useFieldArray, useForm, useWatch } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import {
  Alert,
  Button,
  Card,
  CardHeader,
  EmptyState,
  Field,
  Input,
  Select,
  Textarea,
} from '../../../components/ui';
import {
  agendaFormSchema,
  toUpdateAgendaRequest,
  type AgendaFormData,
} from './agendaSchema';
import { DAYS_OF_WEEK, type AgendaDto, type UpdateAgendaRequest } from '../types';
import type { InsurerDto } from '../../insurers/types';
import { useToast } from '../../../components/ui/toast';

const NEW_BLOCK = { dayOfWeek: 'Monday', start: '08:00', end: '12:00' } as const;

const NEW_RULE = {
  ruleType: 'InsurerDailyCap',
  insurerId: '',
  maxPerDay: '',
  startTime: '',
  endTime: '',
} as const;

const RULE_TYPE_OPTIONS = [
  { value: 'InsurerDailyCap', label: 'Insurer daily cap' },
  { value: 'FirstTimeDailyCap', label: 'First-time patients per day' },
  { value: 'FirstTimeTimeBlock', label: 'No first-time patients in a time block' },
  { value: 'InsurerTimeBlock', label: 'No patients of an insurer in a time block' },
] as const;

function toFormValues(agenda: AgendaDto): AgendaFormData {
  return {
    maxSobreturnosPerDay: agenda.maxSobreturnosPerDay,
    blocks: agenda.blocks.map((block) => ({ ...block })),
    bookingNotes: agenda.bookingNotes ?? '',
    rules: (agenda.rules ?? []).map((rule) => ({
      ruleType: rule.ruleType,
      insurerId: rule.insurerId ?? '',
      maxPerDay: rule.maxPerDay?.toString() ?? '',
      startTime: rule.startTime ?? '',
      endTime: rule.endTime ?? '',
    })),
  };
}

interface AgendaBlocksEditorProps {
  agenda: AgendaDto;
  insurers: InsurerDto[];
  isSaving: boolean;
  serverError: string | null;
  onSave: (request: UpdateAgendaRequest) => void;
}

export function AgendaBlocksEditor({
  agenda,
  insurers,
  isSaving,
  serverError,
  onSave,
}: AgendaBlocksEditorProps) {
  const {
    register,
    control,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<AgendaFormData>({
    resolver: zodResolver(agendaFormSchema),
    defaultValues: toFormValues(agenda),
  });

  const { fields, append, remove } = useFieldArray({ control, name: 'blocks' });
  const {
    fields: ruleFields,
    append: appendRule,
    remove: removeRule,
  } = useFieldArray({ control, name: 'rules' });
  const watchedRules = useWatch({ control, name: 'rules' });
  const watchedBlocks = useWatch({ control, name: 'blocks' });
  const { showToast } = useToast();

  // The template is the server's copy: whenever a save or a refetch replaces it, the
  // editor starts from the persisted blocks instead of keeping unsaved ones.
  useEffect(() => {
    reset(toFormValues(agenda));
  }, [agenda, reset]);

  return (
    <div className="flex flex-col gap-5">
      <Card>
        <CardHeader title="Sobreturno cap" />
        <div className="p-5">
          <p className="text-[13px] text-muted">
            This is the maximum number of extra appointments the professional can
            accept in a single day.
          </p>
          <div className="mt-4 max-w-[200px]">
            <Field
              label="Max sobreturnos per day"
              htmlFor="maxSobreturnosPerDay"
              error={errors.maxSobreturnosPerDay?.message}
            >
              <Input
                id="maxSobreturnosPerDay"
                type="number"
                min={0}
                {...register('maxSobreturnosPerDay', { valueAsNumber: true })}
              />
            </Field>
          </div>
        </div>
      </Card>

      <form
        onSubmit={handleSubmit((values) => onSave(toUpdateAgendaRequest(values)))}
        noValidate
      >
        <Card>
          <CardHeader title="Weekly availability" />
          <div className="p-5">
            {serverError && (
              <div className="mb-5">
                <Alert>{serverError}</Alert>
              </div>
            )}

            {fields.length === 0 && (
              <EmptyState>No blocks configured yet.</EmptyState>
            )}

            {fields.map((field, index) => (
              <div
                key={field.id}
                className="grid grid-cols-1 items-start gap-4 border-b border-line pb-4 last:border-b-0 last:pb-0 sm:grid-cols-[1.25fr_1fr_1fr_auto] sm:items-end"
              >
                <Field
                  label={watchedBlocks?.[index]?.dayOfWeek ?? `Day ${index + 1}`}
                  htmlFor={`block-day-${index}`}
                  error={errors.blocks?.[index]?.dayOfWeek?.message}
                >
                  <Select
                    id={`block-day-${index}`}
                    {...register(`blocks.${index}.dayOfWeek`)}
                  >
                    {DAYS_OF_WEEK.map((day) => (
                      <option key={day} value={day}>
                        {day}
                      </option>
                    ))}
                  </Select>
                </Field>

                <Field
                  label={`Start ${index + 1}`}
                  htmlFor={`block-start-${index}`}
                  error={errors.blocks?.[index]?.start?.message}
                >
                  <Input
                    id={`block-start-${index}`}
                    type="time"
                    {...register(`blocks.${index}.start`)}
                  />
                </Field>

                <Field
                  label={`End ${index + 1}`}
                  htmlFor={`block-end-${index}`}
                  error={errors.blocks?.[index]?.end?.message}
                >
                  <Input
                    id={`block-end-${index}`}
                    type="time"
                    {...register(`blocks.${index}.end`)}
                  />
                </Field>

                <Button
                  type="button"
                  variant="danger"
                  size="sm"
                  onClick={() => remove(index)}
                >
                  Remove block {index + 1}
                </Button>
              </div>
            ))}

            <div className="mt-5 flex items-center gap-2">
              <Button
                type="button"
                variant="secondary"
                onClick={() => append({ ...NEW_BLOCK })}
              >
                Add block
              </Button>
            </div>
          </div>
        </Card>

        <Card className="mt-5">
          <CardHeader title="Booking rules" />
          <div className="p-5">
            <p className="text-[13px] text-muted">
              Rules enforced when a booking is created. Receptionists are
              hard-blocked; admins get a warning and can override.
            </p>

            {ruleFields.length === 0 && (
              <EmptyState>No booking rules configured.</EmptyState>
            )}

            {ruleFields.map((field, index) => {
              const ruleType = watchedRules?.[index]?.ruleType;
              return (
                <div
                  key={field.id}
                  className="flex flex-wrap items-end gap-4 border-b border-line py-4 last:border-b-0"
                >
                  <div className="w-full sm:w-60">
                    <Field
                      label={`Rule type ${index + 1}`}
                      htmlFor={`rule-type-${index}`}
                    >
                      <Select
                        id={`rule-type-${index}`}
                        {...register(`rules.${index}.ruleType`)}
                      >
                        {RULE_TYPE_OPTIONS.map((option) => (
                          <option key={option.value} value={option.value}>
                            {option.label}
                          </option>
                        ))}
                      </Select>
                    </Field>
                  </div>

                  {ruleType === 'InsurerDailyCap' && (
                    <>
                      <div className="w-full sm:w-56">
                        <Field
                          label="Insurer"
                          htmlFor={`rule-insurer-${index}`}
                          error={errors.rules?.[index]?.insurerId?.message}
                        >
                          <Select
                            id={`rule-insurer-${index}`}
                            {...register(`rules.${index}.insurerId`)}
                          >
                            <option value="">Select an insurer</option>
                            {insurers.map((insurer) => (
                              <option key={insurer.id} value={insurer.id}>
                                {insurer.name}
                              </option>
                            ))}
                          </Select>
                        </Field>
                      </div>
                      <div className="w-full sm:w-32">
                        <Field
                          label="Max per day"
                          htmlFor={`rule-max-${index}`}
                          error={errors.rules?.[index]?.maxPerDay?.message}
                        >
                          <Input
                            id={`rule-max-${index}`}
                            type="number"
                            min={1}
                            {...register(`rules.${index}.maxPerDay`)}
                          />
                        </Field>
                      </div>
                    </>
                  )}

                  {ruleType === 'InsurerTimeBlock' && (
                    <>
                      <div className="w-full sm:w-56">
                        <Field
                          label="Insurer"
                          htmlFor={`rule-insurer-${index}`}
                          error={errors.rules?.[index]?.insurerId?.message}
                        >
                          <Select
                            id={`rule-insurer-${index}`}
                            {...register(`rules.${index}.insurerId`)}
                          >
                            <option value="">Select an insurer</option>
                            {insurers.map((insurer) => (
                              <option key={insurer.id} value={insurer.id}>
                                {insurer.name}
                              </option>
                            ))}
                          </Select>
                        </Field>
                      </div>
                      <div className="w-full sm:w-32">
                        <Field
                          label="Start"
                          htmlFor={`rule-start-${index}`}
                          error={errors.rules?.[index]?.startTime?.message}
                        >
                          <Input
                            id={`rule-start-${index}`}
                            type="time"
                            {...register(`rules.${index}.startTime`)}
                          />
                        </Field>
                      </div>
                      <div className="w-full sm:w-32">
                        <Field
                          label="End"
                          htmlFor={`rule-end-${index}`}
                          error={errors.rules?.[index]?.endTime?.message}
                        >
                          <Input
                            id={`rule-end-${index}`}
                            type="time"
                            {...register(`rules.${index}.endTime`)}
                          />
                        </Field>
                      </div>
                    </>
                  )}

                  {ruleType === 'FirstTimeDailyCap' && (
                    <div className="w-full sm:w-32">
                      <Field
                        label="Max per day"
                        htmlFor={`rule-max-${index}`}
                        error={errors.rules?.[index]?.maxPerDay?.message}
                      >
                        <Input
                          id={`rule-max-${index}`}
                          type="number"
                          min={1}
                          {...register(`rules.${index}.maxPerDay`)}
                        />
                      </Field>
                    </div>
                  )}

                  {ruleType === 'FirstTimeTimeBlock' && (
                    <>
                      <div className="w-full sm:w-32">
                        <Field
                          label="Start"
                          htmlFor={`rule-start-${index}`}
                          error={errors.rules?.[index]?.startTime?.message}
                        >
                          <Input
                            id={`rule-start-${index}`}
                            type="time"
                            {...register(`rules.${index}.startTime`)}
                          />
                        </Field>
                      </div>
                      <div className="w-full sm:w-32">
                        <Field
                          label="End"
                          htmlFor={`rule-end-${index}`}
                          error={errors.rules?.[index]?.endTime?.message}
                        >
                          <Input
                            id={`rule-end-${index}`}
                            type="time"
                            {...register(`rules.${index}.endTime`)}
                          />
                        </Field>
                      </div>
                    </>
                  )}

                  <div className="pb-0.5">
                    <Button
                      type="button"
                      variant="danger"
                      size="sm"
                      onClick={() => removeRule(index)}
                    >
                      Remove rule {index + 1}
                    </Button>
                  </div>
                </div>
              );
            })}

            <div className="mt-5 flex items-center gap-2">
              <Button
                type="button"
                variant="secondary"
                onClick={() => {
                  appendRule({ ...NEW_RULE });
                  showToast('Rule added', 'success');
                }}
              >
                Add rule
              </Button>
            </div>
          </div>
        </Card>

        <Card className="mt-5">
          <CardHeader title="Observaciones" />
          <div className="p-5">
            <p className="text-[13px] text-muted">
              Instructions from the professional for the agents booking appointments.
              They are shown on the scheduling screen.
            </p>
            <div className="mt-4">
              <Field
                label="Observaciones"
                htmlFor="bookingNotes"
                error={errors.bookingNotes?.message}
                hint="e.g. Solo 3 pacientes de Swiss Medical por día"
              >
                <Textarea
                  id="bookingNotes"
                  rows={3}
                  maxLength={1000}
                  placeholder="e.g. Solo 3 pacientes de Swiss Medical por día"
                  {...register('bookingNotes')}
                />
              </Field>
            </div>
          </div>
        </Card>

        <div className="mt-5 flex justify-end">
          <Button type="submit" variant="primary" disabled={isSaving}>
            Save agenda
          </Button>
        </div>
      </form>
    </div>
  );
}
