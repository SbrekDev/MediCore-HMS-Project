export type DocumentType = 'DNI' | 'Pasaporte' | 'DNIExtranjero' | 'LC' | 'LE';

export interface PatientContactDto {
  mobilePhone: string;
  landlinePhone?: string | null;
  email?: string | null;
}

export interface PatientAddressDto {
  street: string;
  number: string;
  city: string;
  province: string;
  postalCode: string;
}

export interface PatientDto {
  id: string;
  documentType: DocumentType;
  documentNumber: string;
  firstName: string;
  lastName: string;
  birthDate: string;
  contact: PatientContactDto;
  address: PatientAddressDto;
  consentPending: boolean;
  responsiblePatientId?: string | null;
  activeCoverage?: {
    insurerId: string | null;
    insurerName: string | null;
    type: string;
  } | null;
}

export interface CreatePatientRequest {
  documentType: DocumentType;
  documentNumber: string;
  firstName: string;
  lastName: string;
  birthDate: string;
  contact: {
    mobilePhone: string;
    landlinePhone?: string | null;
    email?: string | null;
  };
  address: {
    street: string;
    number: string;
    city: string;
    province: string;
    postalCode: string;
  };
  responsiblePatientId?: string | null;
}

export interface UpdatePatientRequest {
  firstName: string;
  lastName: string;
  birthDate: string;
  contact: {
    mobilePhone: string;
    landlinePhone?: string | null;
    email?: string | null;
  };
  address: {
    street: string;
    number: string;
    city: string;
    province: string;
    postalCode: string;
  };
  responsiblePatientId?: string | null;
}
