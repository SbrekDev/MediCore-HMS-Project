import { useEffect, useState, type FormEvent, type ReactElement } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useNavigate, useSearchParams } from 'react-router';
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
import { getPatient, searchPatients } from '../../patients/api';
import type { PatientDto } from '../../patients/types';
import { createStudy, listStudies } from '../api';
import { formatStudyDate, StudyFilesList } from '../components/StudyFilesList';
import type { StudyStatus } from '../types';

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

export function StudiesPage(): ReactElement {
  const { t } = useLanguage();
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const [searchInput, setSearchInput] = useState('');
  const [search, setSearch] = useState('');
  const [patient, setPatient] = useState<PatientDto | null>(null);
  const [showUpload, setShowUpload] = useState(false);

  // Restore the selected patient when arriving back from a study detail page.
  useEffect(() => {
    const patientId = searchParams.get('patientId');
    if (patientId && patient?.id !== patientId) {
      getPatient(patientId)
        .then(setPatient)
        .catch(() => {});
    }
  }, [searchParams, patient]);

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
    navigate(`/studies?patientId=${selected.id}`, { replace: true });
  }

  function clearPatient(): void {
    setPatient(null);
    setShowUpload(false);
    navigate('/studies', { replace: true });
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
              onClick={clearPatient}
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
                      <Badge tone={study.status === 1 ? 'ok' : 'warn'}>
                        {study.status === 1
                          ? t('studies.statusCompleted')
                          : t('studies.statusPending')}
                      </Badge>
                      <span className="text-[12px] text-muted">
                        {formatStudyDate(study.studyDate)}
                      </span>
                      <div className="ml-auto">
                        <Button
                          type="button"
                          size="sm"
                          variant="primary"
                          onClick={() => navigate(`/studies/${study.id}`)}
                        >
                          {t('studies.view')}
                        </Button>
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

                    <StudyFilesList study={study} />
                  </article>
                ))}
              </div>
            )}
          </div>
        </Card>
      )}

      {!patient && <EmptyState>{t('studies.noPatient')}</EmptyState>}
    </div>
  );
}
