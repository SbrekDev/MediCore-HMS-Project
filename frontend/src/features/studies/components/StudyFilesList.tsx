import { useEffect, useState, type ReactElement } from 'react';
import { Button } from '../../../components/ui';
import { useLanguage } from '../../../i18n/LanguageContext';
import { fetchStudyFileBlob } from '../api';
import type { StudyDto, StudyFileDto } from '../types';

export function formatStudyDate(value: string): string {
  return new Date(value).toLocaleDateString('en-GB', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
  });
}

export function formatFileSize(bytes: number): string {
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

export function StudyFilesList({ study }: { study: StudyDto }): ReactElement {
  const { t } = useLanguage();

  return (
    <ul className="flex flex-col gap-2">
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
