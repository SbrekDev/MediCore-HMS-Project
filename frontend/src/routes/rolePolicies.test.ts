import { describe, it, expect } from 'vitest';
import { STUDIES_ACCESS } from './rolePolicies';

describe('STUDIES_ACCESS', () => {
  it('includes the medical-staff roles', () => {
    expect(STUDIES_ACCESS).toEqual(['Admin', 'Professional', 'Technician']);
  });

  it('excludes Receptionist', () => {
    expect(STUDIES_ACCESS).not.toContain('Receptionist');
  });
});
