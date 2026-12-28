import { useState, type FormEvent, type ReactElement } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useNavigate, useParams } from 'react-router';
import {
  Alert,
  Badge,
  Button,
  Card,
  CardHeader,
  EmptyState,
  Field,
  Input,
  PageHeader,
  Select,
  Textarea,
} from '../../../components/ui';
import { useLanguage } from '../../../i18n/LanguageContext';
import { useSession } from '../../../auth/session';
import { addStudyFiles, deleteStudy, getStudy, updateStudy } from '../api';
import { formatStudyDate, StudyFilesList } from '../components/StudyFilesList';
import type { StudyDto, StudyStatus } from '../types';

function StudyEditForm({
  study,
  onSaved,
}: {
  study: StudyDto;
  onSaved: () => void;
}): ReactElement {
  const { t } = useLanguage();
  const queryClient = useQueryClient();
  const [title, setTitle] = useState(study.title);
  const [description, setDescription] = useState(study.description ?? '');
  const [studyDate, setStudyDate] = useState(study.studyDate.slice(0, 10));
  const [status, setStatus] = useState<StudyStatus>(study.status);
  const [error, setError] = useState<string | null>(null);

  const update = useMutation({
    mutationFn: () =>
      updateStudy(study.id, {
        title,
        description: description.trim() ? description.trim() : null,
        studyDate,
        status,
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['study', study.id] });
      queryClient.invalidateQueries({ queryKey: ['studies'] });
      onSaved();
    },
    onError: () => setError(t('studies.uploadError')),
  });

  function handleSubmit(event: FormEvent<HTMLFormElement>): void {
    event.preventDefault();
    if (!title || !studyDate) return;
    setError(null);
    update.mutate();
  }

  return (
    <form
      onSubmit={handleSubmit}
      className="flex flex-col gap-4 rounded-control border border-line bg-card p-5"
    >
      {error && <Alert>{error}</Alert>}

      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
        <Field label={t('studies.titleLabel')} htmlFor="study-detail-title">
          <Input
            id="study-detail-title"
            value={title}
            onChange={(event) => setTitle(event.target.value)}
            required
          />
        </Field>

        <Field label={t('studies.studyDate')} htmlFor="study-detail-date">
          <Input
            id="study-detail-date"
            type="date"
            value={studyDate}
            onChange={(event) => setStudyDate(event.target.value)}
            required
          />
        </Field>
      </div>

      <Field label={t('studies.descriptionLabel')} htmlFor="study-detail-description">
        <Textarea
          id="study-detail-description"
          value={description}
          onChange={(event) => setDescription(event.target.value)}
          rows={2}
        />
      </Field>

      <Field label={t('studies.status')} htmlFor="study-detail-status">
        <Select
          id="study-detail-status"
          value={status.toString()}
          onChange={(event) =>
            setStatus(Number(event.target.value) as StudyStatus)
          }
        >
          <option value="0">{t('studies.statusPending')}</option>
          <option value="1">{t('studies.statusCompleted')}</option>
        </Select>
      </Field>

      <div className="flex justify-end gap-2">
        <Button type="button" variant="secondary" onClick={onSaved}>
          {t('common.cancel')}
        </Button>
        <Button type="submit" variant="primary" disabled={update.isPending}>
          {t('common.save')}
        </Button>
      </div>
    </form>
  );
}

function AddStudyFilesForm({
  studyId,
}: {
  studyId: string;
}): ReactElement {
  const { t } = useLanguage();
  const queryClient = useQueryClient();
  const [files, setFiles] = useState<File[]>([]);
  const [error, setError] = useState<string | null>(null);

  const add = useMutation({
    mutationFn: (data: FormData) => addStudyFiles(studyId, data),
    onSuccess: () => {
      setFiles([]);
      setError(null);
      queryClient.invalidateQueries({ queryKey: ['study', studyId] });
      queryClient.invalidateQueries({ queryKey: ['studies'] });
    },
    onError: () => setError(t('studies.uploadError')),
  });

  function handleSubmit(event: FormEvent<HTMLFormElement>): void {
    event.preventDefault();
    if (files.length === 0) return;

    const data = new FormData();
    for (const file of files) data.append('files', file);

    setError(null);
    add.mutate(data);
  }

  return (
    <form
      onSubmit={handleSubmit}
      className="flex flex-col gap-4 rounded-control border border-line bg-canvas p-4"
    >
      {error && <Alert>{error}</Alert>}

      <Field label={t('studies.files')} htmlFor="study-detail-files">
        <Input
          id="study-detail-files"
          type="file"
          accept="image/jpeg,image/png,application/pdf,text/plain"
          multiple
          onChange={(event) => setFiles(Array.from(event.target.files ?? []))}
          required
        />
      </Field>

      <div className="flex justify-end">
        <Button type="submit" variant="primary" disabled={add.isPending}>
          {add.isPending ? t('studies.uploading') : t('studies.addFiles')}
        </Button>
      </div>
    </form>
  );
}

export function StudyDetailPage(): ReactElement {
  const { studyId = '' } = useParams();
  const { t } = useLanguage();
  const navigate = useNavigate();
  const session = useSession();
  const isAdmin = session?.roles.includes('Admin') ?? false;
  const [showEdit, setShowEdit] = useState(false);

  const { data: study, isLoading, isError } = useQuery({
    queryKey: ['study', studyId],
    queryFn: () => getStudy(studyId),
    enabled: studyId !== '',
  });

  const remove = useMutation({
    mutationFn: deleteStudy,
    onSuccess: () => navigate('/studies'),
  });

  function handleDelete(): void {
    if (!study) return;
    if (window.confirm(t('studies.confirmDelete'))) {
      remove.mutate(study.id);
    }
  }

  if (isLoading) {
    return (
      <p className="p-7 text-[13px] text-muted-2">{t('studies.loading')}</p>
    );
  }

  if (isError || !study) {
    return (
      <div className="p-7">
        <Alert>{t('studies.loadError')}</Alert>
      </div>
    );
  }

  return (
    <div data-testid="study-detail-page" className="flex flex-col gap-5">
      <PageHeader
        title={study.title}
        description={study.description ?? undefined}
        actions={
          <>
            <Button
              type="button"
              variant="secondary"
              onClick={() => navigate(`/studies?patientId=${study.patientId}`)}
            >
              {t('studies.back')}
            </Button>
            {isAdmin && (
              <Button
                type="button"
                variant="danger"
                disabled={remove.isPending}
                onClick={handleDelete}
              >
                {t('common.delete')}
              </Button>
            )}
          </>
        }
      />

      <Card>
        <CardHeader
          title={t('studies.details')}
          actions={
            <Badge tone={study.status === 1 ? 'ok' : 'warn'}>
              {study.status === 1
                ? t('studies.statusCompleted')
                : t('studies.statusPending')}
            </Badge>
          }
        />
        <div className="p-5">
          <dl className="grid grid-cols-1 gap-x-6 gap-y-2 text-[13px] sm:grid-cols-2">
            <div className="flex justify-between gap-3 border-b border-dashed border-line py-1">
              <dt className="text-muted">{t('studies.studyDate')}</dt>
              <dd className="font-semibold">{formatStudyDate(study.studyDate)}</dd>
            </div>
            {study.serviceName && (
              <div className="flex justify-between gap-3 border-b border-dashed border-line py-1">
                <dt className="text-muted">{t('studies.service')}</dt>
                <dd className="font-semibold">{study.serviceName}</dd>
              </div>
            )}
            {study.insurerName && (
              <div className="flex justify-between gap-3 border-b border-dashed border-line py-1">
                <dt className="text-muted">{t('studies.insurer')}</dt>
                <dd className="font-semibold">{study.insurerName}</dd>
              </div>
            )}
            {study.professionalName && (
              <div className="flex justify-between gap-3 border-b border-dashed border-line py-1">
                <dt className="text-muted">{t('studies.professional')}</dt>
                <dd className="font-semibold">{study.professionalName}</dd>
              </div>
            )}
            {study.technicianName && (
              <div className="flex justify-between gap-3 border-b border-dashed border-line py-1">
                <dt className="text-muted">{t('studies.technician')}</dt>
                <dd className="font-semibold">{study.technicianName}</dd>
              </div>
            )}
          </dl>

          <div className="mt-4">
            {!showEdit && (
              <Button
                type="button"
                size="sm"
                variant="secondary"
                onClick={() => setShowEdit(true)}
              >
                {t('common.edit')}
              </Button>
            )}
          </div>

          {showEdit && (
            <div className="mt-4">
              <StudyEditForm study={study} onSaved={() => setShowEdit(false)} />
            </div>
          )}
        </div>
      </Card>

      <Card>
        <CardHeader
          title={t('studies.files')}
          actions={
            study.files.length > 0 ? (
              <Badge tone="brand">{study.files.length}</Badge>
            ) : undefined
          }
        />
        <div className="p-5">
          <AddStudyFilesForm studyId={study.id} />

          <div className="mt-5">
            {study.files.length === 0 ? (
              <EmptyState>{t('studies.noStudies')}</EmptyState>
            ) : (
              <StudyFilesList study={study} />
            )}
          </div>
        </div>
      </Card>
    </div>
  );
}
