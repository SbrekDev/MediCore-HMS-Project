import { Badge, Button, EmptyState, Table, Td, Th } from '../../../components/ui';
import type { PatientDto } from '../types';

interface PatientListProps {
  patients: PatientDto[];
  isLoading: boolean;
  onViewPatient: (patientId: string) => void;
}

export function PatientList({ patients, isLoading, onViewPatient }: PatientListProps) {
  if (isLoading) {
    return (
      <p className="px-5 py-8 text-center text-[13px] text-muted-2">
        Loading patients…
      </p>
    );
  }

  if (patients.length === 0) {
    return <EmptyState>No patients found.</EmptyState>;
  }

  return (
    <Table>
      <thead>
        <tr>
          <Th>Document</Th>
          <Th>Name</Th>
          <Th>Status</Th>
          <Th className="w-24">Actions</Th>
        </tr>
      </thead>
      <tbody>
        {patients.map((patient) => (
          <tr key={patient.id}>
            <Td>{`${patient.documentType} ${patient.documentNumber}`}</Td>
            <Td>{`${patient.firstName} ${patient.lastName}`}</Td>
            <Td>
              {patient.consentPending && (
                <Badge tone="warn">Consent pending</Badge>
              )}
            </Td>
            <Td>
              <Button
                type="button"
                variant="secondary"
                size="sm"
                onClick={() => onViewPatient(patient.id)}
              >
                Patient file
              </Button>
            </Td>
          </tr>
        ))}
      </tbody>
    </Table>
  );
}
