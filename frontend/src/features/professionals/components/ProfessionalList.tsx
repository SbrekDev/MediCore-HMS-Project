import {
  Button,
  EmptyState,
  Table,
  Td,
  Th,
} from '../../../components/ui';
import type { ProfessionalDto } from '../types';
import { useLanguage } from '../../../i18n/LanguageContext';

interface ProfessionalListProps {
  professionals: ProfessionalDto[];
  isLoading: boolean;
  onAssign: (professional: ProfessionalDto) => void;
}

export function ProfessionalList({
  professionals,
  isLoading,
  onAssign,
}: ProfessionalListProps) {
  const { t } = useLanguage();
  if (isLoading) {
    return (
      <p className="px-5 py-8 text-center text-[13px] text-muted-2">
        {t('professionalList.loading')}
      </p>
    );
  }

  if (professionals.length === 0) {
    return <EmptyState>{t('professionalList.empty')}</EmptyState>;
  }

  return (
    <Table>
      <thead>
        <tr>
          <Th>{t('patientList.name')}</Th>
          <Th>{t('professionalList.mn')}</Th>
          <Th>{t('professionalList.mps')}</Th>
          <Th>{t('my.actions')}</Th>
        </tr>
      </thead>
      <tbody>
        {professionals.map((professional) => (
          <tr key={professional.id}>
            <Td>{`${professional.firstName} ${professional.lastName}`}</Td>
            <Td>{professional.nationalLicenseMN}</Td>
            <Td>{`${professional.provincialLicenses.length} ${t('professionalList.mps')}`}</Td>
            <Td>
              <Button
                type="button"
                variant="secondary"
                size="sm"
                onClick={() => onAssign(professional)}
              >
                Assign specialty
              </Button>
            </Td>
          </tr>
        ))}
      </tbody>
    </Table>
  );
}
