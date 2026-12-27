import { useState } from 'react';
import { Button, EmptyState, Field, Input, Select } from '../../../components/ui';
import { DAYS_OF_WEEK, type AvailabilityBlockDto } from '../types';
import { useLanguage } from '../../../i18n/LanguageContext';

const NEW_BLOCK: AvailabilityBlockDto = { dayOfWeek: 'Monday', start: '08:00', end: '12:00' };

interface PerformerBlocksEditorProps {
  blocks: AvailabilityBlockDto[];
  isSaving: boolean;
  onSave: (blocks: AvailabilityBlockDto[]) => void;
}

/**
 * Edits one performer's weekly hours inside an agenda. Mount it with a `key` so the draft resets
 * when a different performer is chosen.
 */
export function PerformerBlocksEditor({
  blocks,
  isSaving,
  onSave,
}: PerformerBlocksEditorProps) {
  const { t } = useLanguage();
  const [draft, setDraft] = useState<AvailabilityBlockDto[]>(
    blocks.length > 0 ? blocks.map((b) => ({ ...b })) : [{ ...NEW_BLOCK }]
  );

  return (
    <div className="mt-2 rounded-control border border-line bg-canvas p-3">
      <div className="mb-2 text-[11px] font-semibold uppercase tracking-wide text-muted">
        Weekly hours
      </div>

      {draft.length === 0 && <EmptyState>{t('blocks.noHours')}</EmptyState>}

      {draft.map((block, index) => (
        <div
          key={index}
          className="mb-2 grid grid-cols-1 items-end gap-2 sm:grid-cols-[1.25fr_1fr_1fr_auto]"
        >
          <Field label={block.dayOfWeek} htmlFor={`performer-block-day-${index}`}>
            <Select
              id={`performer-block-day-${index}`}
              value={block.dayOfWeek}
              onChange={(event) =>
                setDraft((current) =>
                  current.map((b, i) =>
                    i === index
                      ? { ...b, dayOfWeek: event.target.value as AvailabilityBlockDto['dayOfWeek'] }
                      : b
                  )
                )
              }
            >
              {DAYS_OF_WEEK.map((day) => (
                <option key={day} value={day}>
                  {day}
                </option>
              ))}
            </Select>
          </Field>
          <Field label={t('blocks.start')} htmlFor={`performer-block-start-${index}`}>
            <Input
              id={`performer-block-start-${index}`}
              type="time"
              value={block.start}
              onChange={(event) =>
                setDraft((current) =>
                  current.map((b, i) => (i === index ? { ...b, start: event.target.value } : b))
                )
              }
            />
          </Field>
          <Field label={t('blocks.end')} htmlFor={`performer-block-end-${index}`}>
            <Input
              id={`performer-block-end-${index}`}
              type="time"
              value={block.end}
              onChange={(event) =>
                setDraft((current) =>
                  current.map((b, i) => (i === index ? { ...b, end: event.target.value } : b))
                )
              }
            />
          </Field>
          <Button
            type="button"
            variant="danger"
            size="sm"
            onClick={() => setDraft((current) => current.filter((_, i) => i !== index))}
          >
            {t('blocks.remove')}
          </Button>
        </div>
      ))}

      <div className="flex items-center gap-2">
        <Button
          type="button"
          variant="secondary"
          size="sm"
          onClick={() => setDraft((current) => [...current, { ...NEW_BLOCK }])}
        >
          {t('blocks.addBlock')}
        </Button>
        <Button
          type="button"
          variant="primary"
          size="sm"
          disabled={isSaving}
          onClick={() => onSave(draft)}
        >
          {t('blocks.saveHours')}
        </Button>
      </div>
    </div>
  );
}
