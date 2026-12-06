import { apiClient } from '../../api/axios';
import type { InsurerDto } from './types';

export async function getInsurers(): Promise<InsurerDto[]> {
  const response = await apiClient.get<InsurerDto[]>('/insurers');
  return response.data;
}
