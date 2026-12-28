import type { ReactElement } from 'react';
import { Navigate } from 'react-router';
import { useSession } from '../auth/session';

/**
 * Technicians only operate the studies module, so they land there; every other
 * staff role lands on the Today overview.
 */
export function IndexRedirect(): ReactElement {
  const session = useSession();
  const landing = session?.roles.includes('Technician') ? '/studies' : '/today';
  return <Navigate to={landing} replace />;
}
