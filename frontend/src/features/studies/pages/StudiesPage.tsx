import { useEffect, useState, type FormEvent, type ReactElement } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Alert,
  Badge,
  Button,
  Card,
  CardHeader,
  Dialog,
  EmptyState,
  Field,
  Input,
  PageHeader,
  Select,
  Textarea,
} from '../../../components/ui';
import { useLanguage } from '../../../i18n/LanguageContext';
import { useSession } from '../../../auth/session';
import { searchPatients } from '../../patients/api';
import type { PatientDto } from '../../patients/types';
import { createStudy, deleteStudy, fetchStudyFileBlob, listStudies, updateStudy } from '../api';
import type { StudyDto, StudyFileDto, StudyStatus } from '../types';

function formatStudyDate(value: string): string {
  return new Date(value).toLocaleDateString('en-GB', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
  });
}

function formatFileSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

async function downloadFile(studyId: string, file: StudyFileDto): Promise<void> {
  const blob = await fetchStudyFileBlob(studyId, file.id);
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement('a');
  anchor.href = url;
  anchor.download = file.fileName;
  document.body.appendChild(anchor);
  anchor.click();
  anchor.remove();
  URL.revokeObjectURL(url);
}

async function openFileInNewTab(studyId: string, file: StudyFileDto): Promise<void> {
  const blob = await fetchStudyFileBlob(studyId, file.id);
  const url = URL.createObjectURL(blob);
  window.open(url, '_blank', 'noopener');
  window.setTimeout(() => URL.revokeObjectURL(url), 60_000);
}

function StudyImagePreview({
  studyId,
  file,
}: {
  studyId: string;
  file: StudyFileDto;
}): ReactElement {
  const { t } = useLanguage();
  const [url, setUrl] = useState<string | null>(null);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let objectUrl: string | null = null;
    let cancelled = false;

    fetchStudyFileBlob(studyId, file.id)
      .then((blob) => {
        if (cancelled) return;
        objectUrl = URL.createObjectURL(blob);
        setUrl(objectUrl);
      })
      .catch(() => {
        if (!cancelled) setFailed(true);
      });

    return () => {
      cancelled = true;
      if (objectUrl) URL.revokeObjectURL(objectUrl);
    };
  }, [studyId, file.id]);

  if (failed) {
    return <span className="text-xs text-muted-2">{t('studies.loadError')}</span>;
  }

  if (!url) {
    return <span className="text-xs text-muted-2">{t('common.loading')}</span>;
  }

  return (
    <img
      src={url}
      alt={file.fileName}
      className="max-h-44 max-w-full rounded-control border border-line object-contain"
    />
  );
}

function StudyFiles({ study }: { study: StudyDto }): ReactElement {
  const { t } = useLanguage();

  return (
    <ul className="mt-3 flex flex-col gap-2">
      {study.files.map((file) => {
        const isImage = file.contentType.startsWith('image/');
        const isPdf = file.contentType === 'application/pdf';

        return (
          <li
            key={file.id}
            className="rounded-control border border-line bg-canvas p-3"
          >
            <div className="flex flex-wrap items-center gap-2">
              <span className="text-[13px] font-medium text-text">
                {file.fileName}
              </span>
              <span className="text-[12px] text-muted">
                {formatFileSize(file.sizeBytes)}
              </span>
              <div className="ml-auto flex items-center gap-2">
                {isPdf && (
                  <Button
                    type="button"
                    size="sm"
                    onClick={() => openFileInNewTab(study.id, file)}
                  >
                    {t('studies.open')}
                  </Button>
                )}
                <Button
                  type="button"
                  size="sm"
                  variant="secondary"
                  onClick={() => downloadFile(study.id, file)}
                >
                  {t('studies.download')}
                </Button>
              </div>
            </div>

            {isImage && (
              <div className="mt-2">
                <StudyImagePreview studyId={study.id} file={file} />
              </div>
            )}
          </li>
        );
      })}
    </ul>
  );
}

function StudyUploadForm({
  patientId,
  onUploaded,
}: {
  patientId: string;
  onUploaded: () => void;
}): ReactElement {
  const { t } = useLanguage();
  const queryClient = useQueryClient();
  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [studyDate, setStudyDate] = useState('');
  const [status, setStatus] = useState<StudyStatus>(0);
  const [files, setFiles] = useState<File[]>([]);
  const [serverError, setServerError] = useState<string | null>(null);

  const create = useMutation({
    mutationFn: createStudy,
    onSuccess: () => {
      setTitle('');
      setDescription('');
      setStudyDate('');
      setStatus(0);
      setFiles([]);
      setServerError(null);
      queryClient.invalidateQueries({ queryKey: ['studies', patientId] });
      onUploaded();
    },
    onError: () => setServerError(t('studies.uploadError')),
  });

  function handleSubmit(event: FormEvent<HTMLFormElement>): void {
    event.preventDefault();
    if (!title || !studyDate || files.length === 0) return;

    const data = new FormData();
    data.append('patientId', patientId);
    data.append('title', title);
    if (description.trim()) data.append('description', description.trim());
    data.append('studyDate', studyDate);
    data.append('status', status.toString());
    for (const file of files) data.append('files', file);

    setServerError(null);
    create.mutate(data);
  }

  return (
    <form onSubmit={handleSubmit} className="flex flex-col gap-4">
      {serverError && <Alert>{serverError}</Alert>}

      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
        <Field label={t('studies.titleLabel')} htmlFor="study-title">
          <Input
            id="study-title"
            value={title}
            onChange={(event) => setTitle(event.target.value)}
            required
          />
        </Field>

        <Field label={t('studies.studyDate')} htmlFor="study-date">
          <Input
            id="study-date"
            type="date"
            value={studyDate}
            onChange={(event) => setStudyDate(event.target.value)}
            required
          />
        </Field>
      </div>

      <Field label={t('studies.descriptionLabel')} htmlFor="study-description">
        <Textarea
          id="study-description"
          value={description}
          onChange={(event) => setDescription(event.target.value)}
          rows={2}
        />
      </Field>

      <Field label={t('studies.status')} htmlFor="study-status">
        <Select
          id="study-status"
          value={status.toString()}
          onChange={(event) =>
            setStatus(Number(event.target.value) as StudyStatus)
          }
        >
          <option value="0">{t('studies.statusPending')}</option>
          <option value="1">{t('studies.statusCompleted')}</option>
        </Select>
      </Field>

      <Field label={t('studies.files')} htmlFor="study-files">
        <Input
          id="study-files"
          type="file"
          accept="image/jpeg,image/png,application/pdf,text/plain"
          multiple
          onChange={(event) => setFiles(Array.from(event.target.files ?? []))}
          required
        />
      </Field>

      <div className="flex justify-end">
        <Button type="submit" variant="primary" disabled={create.isPending}>
          {create.isPending ? t('studies.uploading') : t('studies.submit')}
        </Button>
      </div>
    </form>
  );
}

function StudyEditDialog({
  study,
  onClose,
  onSaved,
}: {
  study: StudyDto;
  onClose: () => void;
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
      queryClient.invalidateQueries({ queryKey: ['studies', study.patientId] });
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
    <Dialog
      open
      onClose={onClose}
      title={t('common.edit')}
      titleId="study-edit-title"
      footer={
        <>
          <Button type="button" variant="secondary" onClick={onClose}>
            {t('common.cancel')}
          </Button>
          <Button
            type="submit"
            variant="primary"
            form="study-edit-form"
            disabled={update.isPending}
          >
            {t('common.save')}
          </Button>
        </>
      }
    >
      <form id="study-edit-form" onSubmit={handleSubmit} className="flex flex-col gap-4">
        {error && <Alert>{error}</Alert>}

        <Field label={t('studies.titleLabel')} htmlFor="study-edit-title-input">
          <Input
            id="study-edit-title-input"
            value={title}
            onChange={(event) => setTitle(event.target.value)}
            required
          />
        </Field>

        <Field label={t('studies.descriptionLabel')} htmlFor="study-edit-description">
          <Textarea
            id="study-edit-description"
            value={description}
            onChange={(event) => setDescription(event.target.value)}
            rows={2}
          />
        </Field>

        <Field label={t('studies.studyDate')} htmlFor="study-edit-date">
          <Input
            id="study-edit-date"
            type="date"
            value={studyDate}
            onChange={(event) => setStudyDate(event.target.value)}
            required
          />
        </Field>

        <Field label={t('studies.status')} htmlFor="study-edit-status">
          <Select
            id="study-edit-status"
            value={status.toString()}
            onChange={(event) =>
              setStatus(Number(event.target.value) as StudyStatus)
            }
          >
            <option value="0">{t('studies.statusPending')}</option>
            <option value="1">{t('studies.statusCompleted')}</option>
          </Select>
        </Field>
      </form>
    </Dialog>
  );
}

export function StudiesPage(): ReactElement {
  const { t } = useLanguage();
  const [searchInput, setSearchInput] = useState('');
  const [search, setSearch] = useState('');
  const [patient, setPatient] = useState<PatientDto | null>(null);
  const [showUpload, setShowUpload] = useState(false);
  const [editingStudy, setEditingStudy] = useState<StudyDto | null>(null);
  const session = useSession();
  const isAdmin = session?.roles.includes('Admin') ?? false;
  const queryClient = useQueryClient();

  const removeStudy = useMutation({
    mutationFn: deleteStudy,
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: ['studies', patient?.id ?? ''] }),
  });

  function handleDeleteStudy(study: StudyDto): void {
    if (window.confirm(t('studies.confirmDelete'))) {
      removeStudy.mutate(study.id);
    }
  }

  const { data: results = [], isFetching } = useQuery({
    queryKey: ['patients', 'studies-picker', search],
    queryFn: () => searchPatients(search),
    enabled: search.length > 0,
  });

  const {
    data: studies = [],
    isLoading,
    isError,
  } = useQuery({
    queryKey: ['studies', patient?.id ?? ''],
    queryFn: () => listStudies(patient!.id),
    enabled: patient !== null,
  });

  function handleSearch(event: FormEvent<HTMLFormElement>): void {
    event.preventDefault();
    setSearch(searchInput);
  }

  function selectPatient(selected: PatientDto): void {
    setPatient(selected);
    setSearchInput('');
    setSearch('');
    setShowUpload(false);
  }

  return (
    <div data-testid="studies-page" className="flex flex-col gap-5">
      <PageHeader
        title={t('studies.title')}
        description={t('studies.description')}
        actions={
          patient && !showUpload ? (
            <Button
              type="button"
              variant="primary"
              onClick={() => setShowUpload(true)}
            >
              {t('studies.upload')}
            </Button>
          ) : undefined
        }
      />

      <Card>
        <CardHeader
          title={t('studies.selectPatient')}
          actions={
            <form onSubmit={handleSearch} className="flex items-end gap-2">
              <div className="min-w-[200px] sm:min-w-[260px]">
                <Field label={t('common.search')} htmlFor="study-patient-search">
                  <Input
                    id="study-patient-search"
                    value={searchInput}
                    onChange={(event) => setSearchInput(event.target.value)}
                    placeholder={t('studies.searchPlaceholder')}
                  />
                </Field>
              </div>
              <Button type="submit" variant="primary">
                {t('common.search')}
              </Button>
            </form>
          }
        />

        {search.length > 0 && !patient && (
          <div className="p-5">
            {isFetching ? (
              <p className="text-[13px] text-muted-2">{t('common.loading')}</p>
            ) : results.length === 0 ? (
              <EmptyState>{t('patients.empty')}</EmptyState>
            ) : (
              <ul className="flex flex-col gap-1">
                {results.map((result) => (
                  <li key={result.id}>
                    <button
                      type="button"
                      onClick={() => selectPatient(result)}
                      className="w-full rounded-control border border-line bg-canvas px-4 py-3 text-left text-[13px] text-text hover:bg-card"
                    >
                      <span className="font-semibold">
                        {result.lastName.toUpperCase()}, {result.firstName}
                      </span>{' '}
                      <span className="text-muted">
                        · {result.documentType} {result.documentNumber}
                      </span>
                    </button>
                  </li>
                ))}
              </ul>
            )}
          </div>
        )}

        {patient && (
          <div className="flex items-center gap-3 border-t border-line px-5 py-3">
            <span className="text-[13px] font-semibold text-text">
              {patient.lastName.toUpperCase()}, {patient.firstName}
            </span>
            <span className="text-[12px] text-muted">
              {patient.documentType} {patient.documentNumber}
            </span>
            <Button
              type="button"
              size="sm"
              variant="ghost"
              onClick={() => {
                setPatient(null);
                setShowUpload(false);
              }}
            >
              {t('common.cancel')}
            </Button>
          </div>
        )}
      </Card>

      {patient && showUpload && (
        <Card>
          <CardHeader title={t('studies.upload')} />
          <div className="p-5">
            <StudyUploadForm
              patientId={patient.id}
              onUploaded={() => setShowUpload(false)}
            />
          </div>
        </Card>
      )}

      {patient && !showUpload && (
        <Card>
          <CardHeader
            title={t('studies.title')}
            actions={
              studies.length > 0 ? (
                <Badge tone="brand">{studies.length}</Badge>
              ) : undefined
            }
          />
          <div className="p-5">
            {isError ? (
              <Alert>{t('studies.loadError')}</Alert>
            ) : isLoading ? (
              <p className="text-[13px] text-muted-2">{t('studies.loading')}</p>
            ) : studies.length === 0 ? (
              <EmptyState>{t('studies.noStudies')}</EmptyState>
            ) : (
              <div className="flex flex-col gap-4">
                {studies.map((study) => (
                  <article
                    key={study.id}
                    className="rounded-control border border-line p-4"
                  >
                    <div className="flex flex-wrap items-center gap-2">
                      <h3 className="text-[14px] font-semibold text-text">
                        {study.title}
                      </h3>
                      <Badge
                        tone={study.status === 1 ? 'ok' : 'warn'}
                      >
                        {study.status === 1
                          ? t('studies.statusCompleted')
                          : t('studies.statusPending')}
                      </Badge>
                      <span className="text-[12px] text-muted">
                        {formatStudyDate(study.studyDate)}
                      </span>
                      <div className="ml-auto flex items-center gap-2">
                        <Button
                          type="button"
                          size="sm"
                          variant="secondary"
                          onClick={() => setEditingStudy(study)}
                        >
                          {t('common.edit')}
                        </Button>
                        {isAdmin && (
                          <Button
                            type="button"
                            size="sm"
                            variant="danger"
                            disabled={removeStudy.isPending}
                            onClick={() => handleDeleteStudy(study)}
                          >
                            {t('common.delete')}
                          </Button>
                        )}
                      </div>
                    </div>

                    {(study.serviceName ||
                      study.insurerName ||
                      study.professionalName ||
                      study.technicianName) && (
                      <div className="mt-2 flex flex-wrap gap-x-4 gap-y-1 text-[12px] text-muted">
                        {study.serviceName && (
                          <span>
                            {t('studies.service')}: {study.serviceName}
                          </span>
                        )}
                        {study.insurerName && (
                          <span>
                            {t('studies.insurer')}: {study.insurerName}
                          </span>
                        )}
                        {study.professionalName && (
                          <span>
                            {t('studies.professional')}: {study.professionalName}
                          </span>
                        )}
                        {study.technicianName && (
                          <span>
                            {t('studies.technician')}: {study.technicianName}
                          </span>
                        )}
                      </div>
                    )}

                    {study.description && (
                      <p className="mt-1 text-[13px] text-muted">
                        {study.description}
                      </p>
                    )}

                    <p className="mt-2 text-[12px] text-muted-2">
                      {study.files.length} {t('studies.fileCount')}
                    </p>

                    <StudyFiles study={study} />
                  </article>
                ))}
              </div>
            )}
          </div>
        </Card>
      )}

      {!patient && (
        <EmptyState>{t('studies.noPatient')}</EmptyState>
      )}

      {editingStudy && (
        <StudyEditDialog
          study={editingStudy}
          onClose={() => setEditingStudy(null)}
          onSaved={() => setEditingStudy(null)}
        />
      )}
    </div>
  );
}
