import { createBrowserRouter } from 'react-router';
import { Layout } from '../components/Layout';
import { RequireRole } from '../auth/RequireRole';
import { IndexRedirect } from './IndexRedirect';
import { ADMIN_ONLY, ALL_STAFF, CLINICAL_STAFF, RECEPTION_STAFF, STUDIES_ACCESS } from './rolePolicies';
import { LoginPage } from '../features/auth/pages/LoginPage';
import { PatientsPage } from '../features/patients/pages/PatientsPage';
import { ProfessionalsPage } from '../features/professionals/pages/ProfessionalsPage';
import { AgendasPage } from '../features/agenda/pages/AgendasPage';
import { TechniciansPage } from '../features/technicians/pages/TechniciansPage';
import { SchedulingPage } from '../features/scheduling/pages/SchedulingPage';
import { MyAppointmentsPage } from '../features/my-appointments/pages/MyAppointmentsPage';
import { TodayPage } from '../features/today/pages/TodayPage';
import { StudiesPage } from '../features/studies/pages/StudiesPage';
import { StudyDetailPage } from '../features/studies/pages/StudyDetailPage';

export const routes = [
  {
    path: '/login',
    element: <LoginPage />,
  },
  {
    path: '/',
    element: (
      <RequireRole allowed={ALL_STAFF}>
        <Layout />
      </RequireRole>
    ),
    children: [
      { index: true, element: <IndexRedirect /> },
      {
        path: 'today',
        element: (
          <RequireRole allowed={CLINICAL_STAFF}>
            <TodayPage />
          </RequireRole>
        ),
      },
      {
        path: 'patients',
        element: (
          <RequireRole allowed={RECEPTION_STAFF}>
            <PatientsPage />
          </RequireRole>
        ),
      },
      {
        path: 'professionals',
        element: (
          <RequireRole allowed={ADMIN_ONLY}>
            <ProfessionalsPage />
          </RequireRole>
        ),
      },
      {
        path: 'agenda-catalog',
        element: (
          <RequireRole allowed={ADMIN_ONLY}>
            <AgendasPage />
          </RequireRole>
        ),
      },
      {
        path: 'technicians',
        element: (
          <RequireRole allowed={ADMIN_ONLY}>
            <TechniciansPage />
          </RequireRole>
        ),
      },
      {
        path: 'booking',
        element: (
          <RequireRole allowed={RECEPTION_STAFF}>
            <SchedulingPage />
          </RequireRole>
        ),
      },
      {
        path: 'my-appointments',
        element: (
          <RequireRole allowed={CLINICAL_STAFF}>
            <MyAppointmentsPage />
          </RequireRole>
        ),
      },
      {
        path: 'studies',
        element: (
          <RequireRole allowed={STUDIES_ACCESS}>
            <StudiesPage />
          </RequireRole>
        ),
      },
      {
        path: 'studies/:studyId',
        element: (
          <RequireRole allowed={STUDIES_ACCESS}>
            <StudyDetailPage />
          </RequireRole>
        ),
      },
    ],
  },
];

export const router = createBrowserRouter(routes);
