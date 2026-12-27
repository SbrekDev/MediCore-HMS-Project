import { Badge, Button, EmptyState, Table, Td, Th } from '../../../components/ui';
import { useLanguage } from '../../../i18n/LanguageContext';
import type { PatientDto } from '../types';

interface PatientListProps {
  patients: PatientDto[];
  isLoading: boolean;
  onViewPatient: (patientId: string) => void;
}

export function PatientList({ patients, isLoading, onViewPatient }: PatientListProps) {
  const { t } = useLanguage();
  if (isLoading) {
    return (
      <p className="px-5 py-8 text-center text-[13px] text-muted-2">
        {t('patients.loadingList')}
      </p>
    );
  }

  if (patients.length === 0) {
    return <EmptyState>{t('patients.empty')}</EmptyState>;
  }

  return (
    <Table>
      <thead>
        <tr>
          <Th>{t('patientList.document')}</Th>
          <Th>{t('patientList.name')}</Th>
          <Th>{t('patientList.status')}</Th>
          <Th className="w-24">{t('my.actions')}</Th>
        </tr>
      </thead>
      <tbody>
        {patients.map((patient) => (
          <tr key={patient.id}>
            <Td>{`${patient.documentType} ${patient.documentNumber}`}</Td>
            <Td>{`${patient.firstName} ${patient.lastName}`}</Td>
            <Td>
              {patient.consentPending && (
                <Badge tone="warn">{t('patientList.consentPending')}</Badge>
              )}
            </Td>
            <Td>
              <Button
                type="button"
                variant="secondary"
                size="sm"
                onClick={() => onViewPatient(patient.id)}
              >
                {t('patientList.patientFile')}
              </Button>
            </Td>
          </tr>
        ))}
      </tbody>
    </Table>
  );
}
