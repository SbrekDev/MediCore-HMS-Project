import { type ReactElement, type ReactNode } from 'react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router';
import { decodeProfessionalId, useSession } from '../auth/session';
import { logout } from '../features/auth/api';
import { useTheme } from '../theme/ThemeContext';
import { useLanguage } from '../i18n/LanguageContext';

const RECEPTION_STAFF = ['Admin', 'Receptionist'];
const STUDIES_ACCESS = ['Admin', 'Professional', 'Technician'];
const CLINICAL_STAFF = ['Admin', 'Receptionist', 'Professional'];

const PAGE_TITLE_KEYS: Record<string, string> = {
  '/': 'nav.today',
  '/today': 'nav.today',
  '/patients': 'nav.patients',
  '/professionals': 'nav.professionals',
  '/agenda-catalog': 'nav.agendaCatalog',
  '/technicians': 'nav.technicians',
  '/booking': 'nav.scheduling',
  '/my-appointments': 'nav.myAppointments',
  '/studies': 'nav.studies',
};

function usePageTitle(): string {
  const { pathname } = useLocation();
  const { t } = useLanguage();
  const key = PAGE_TITLE_KEYS[pathname];
  return key ? t(key) : 'MediCore HMS';
}

function hasAnyRole(roles: string[], allowed: string[]): boolean {
  return roles.some((role) => allowed.includes(role));
}

function initials(value: string): string {
  return value.slice(0, 2).toUpperCase();
}

export function Layout(): ReactElement {
  const session = useSession();
  const navigate = useNavigate();
  const pageTitle = usePageTitle();
  const { theme, toggleTheme } = useTheme();
  const { language, toggleLanguage, t } = useLanguage();

  if (!session) {
    return <Outlet />;
  }

  const professionalId = decodeProfessionalId(session.accessToken);
  const canViewPatients = hasAnyRole(session.roles, RECEPTION_STAFF);
  const canViewBooking = hasAnyRole(session.roles, RECEPTION_STAFF);
  const canViewAgenda = session.roles.includes('Admin');
  const canViewProfessionals = session.roles.includes('Admin');
  const canViewStudies = hasAnyRole(session.roles, STUDIES_ACCESS);
  const canViewToday = hasAnyRole(session.roles, CLINICAL_STAFF);

  async function handleSignOut(): Promise<void> {
    await logout();
    navigate('/login', { replace: true });
  }

  return (
    <div className="grid min-h-svh grid-cols-[72px_1fr] bg-canvas text-text">
      <a
        href="#main"
        className="sr-only focus:not-sr-only focus:absolute focus:left-3 focus:top-3 focus:z-50 focus:rounded-control focus:bg-card focus:px-3 focus:py-2 focus:text-text"
      >
        Skip to content
      </a>

      <aside className="flex flex-col gap-6 border-r border-line bg-sidebar px-4 py-5 text-sidebar-ink">
        <div className="flex items-center gap-2.5 px-2 pt-1">
          <div
            className="grid h-[34px] w-[34px] place-items-center rounded-[10px] bg-brand text-[15px] font-bold text-white"
            aria-hidden="true"
          >
            M
          </div>
          <div className="sr-only">
            <p className="text-[15px] font-semibold tracking-wide text-text">
              MediCore HMS
            </p>
            <p className="text-[11px] uppercase tracking-widest text-muted-2">
              Sanatorio Los Ceibos
            </p>
          </div>
        </div>

        <nav className="flex flex-col gap-0.5" aria-label="Main">
          {canViewToday && (
            <NavItem to="/today" icon={<TodayIcon />} end>
              {t('nav.today')}
            </NavItem>
          )}

          {canViewPatients && (
            <NavItem to="/patients" icon={<PatientsIcon />}>
              {t('nav.patients')}
            </NavItem>
          )}
          {canViewStudies && (
            <NavItem to="/studies" icon={<StudiesIcon />}>
              {t('nav.studies')}
            </NavItem>
          )}
          {canViewBooking && (
            <NavItem to="/booking" icon={<BookingIcon />}>
              {t('nav.scheduling')}
            </NavItem>
          )}

          {canViewAgenda && (
            <NavItem to="/agenda-catalog" icon={<AgendaIcon />}>
              {t('nav.agendaCatalog')}
            </NavItem>
          )}
          {canViewAgenda && (
            <NavItem to="/technicians" icon={<ProfessionalsIcon />}>
              {t('nav.technicians')}
            </NavItem>
          )}
          {professionalId && (
            <NavItem to="/my-appointments" icon={<ClockIcon />}>
              {t('nav.myAppointments')}
            </NavItem>
          )}

          {canViewProfessionals && (
            <NavItem to="/professionals" icon={<ProfessionalsIcon />}>
              {t('nav.professionals')}
            </NavItem>
          )}
        </nav>

        <div className="mt-auto flex items-center gap-2.5 border-t border-line pt-3.5">
          <div
            className="grid h-8 w-8 place-items-center rounded-full bg-brand-wash text-xs font-bold text-brand-ink"
            aria-hidden="true"
          >
            {initials(session.email)}
          </div>
          <div className="sr-only">
            <p className="text-[13px] text-text">{session.email}</p>
            <p className="text-[11px] text-muted-2">
              {session.roles.join(', ')}
            </p>
          </div>
        </div>
      </aside>

      <div className="flex min-w-0 flex-col">
        <header className="flex h-16 items-center gap-4 border-b border-line bg-card px-7">
          <div className="min-w-0">
            <p className="text-xs text-muted-2">MediCore HMS</p>
            <h1 className="truncate text-[17px] font-medium tracking-tight text-text">
              {pageTitle}
            </h1>
          </div>

          <div className="ml-auto flex items-center gap-4">
            <div className="hidden text-right sm:block">
              <p
                className="text-[13px] font-medium text-text"
                data-testid="current-user"
              >
                {session.email}
              </p>
              <p className="text-xs text-muted">
                {session.roles.join(', ')}
              </p>
            </div>
            <button
              type="button"
              role="switch"
              aria-checked={theme === 'dark'}
              aria-label={theme === 'dark' ? t('header.themeDark') : t('header.themeLight')}
              title={theme === 'dark' ? t('header.themeDark') : t('header.themeLight')}
              onClick={toggleTheme}
              className="flex items-center gap-1.5 rounded-control border border-line-strong bg-card px-3 py-2 text-[13px] font-semibold text-text hover:bg-canvas"
            >
              <span aria-hidden="true">{theme === 'dark' ? '🌙' : '☀️'}</span>
              {theme === 'dark' ? t('header.themeDark') : t('header.themeLight')}
            </button>
            <button
              type="button"
              role="switch"
              aria-checked={language === 'es'}
              aria-label="Language"
              title="Language / Idioma"
              onClick={toggleLanguage}
              className="rounded-control border border-line-strong bg-card px-3 py-2 text-[13px] font-semibold text-text hover:bg-canvas"
            >
              {language === 'es' ? t('header.langSpanish') : t('header.langEnglish')}
            </button>
            <button
              type="button"
              onClick={handleSignOut}
              className="rounded-control border border-line-strong bg-card px-3.5 py-2 text-[13px] font-semibold text-text hover:bg-canvas"
            >
              {t('header.signOut')}
            </button>
          </div>
        </header>

        <main id="main" className="flex-1 p-7">
          <Outlet />
        </main>
      </div>
    </div>
  );
}

interface NavItemProps {
  to: string;
  icon: ReactElement;
  children: ReactNode;
  end?: boolean;
}

function NavItem({ to, icon, children, end }: NavItemProps): ReactElement {
  const label = typeof children === 'string' ? children : '';
  return (
    <NavLink
      to={to}
      end={end}
      title={label}
      className={({ isActive }) =>
        `relative flex items-center justify-center gap-2.5 rounded-control px-2.5 py-2 text-[13.5px] transition-colors ${
          isActive
            ? 'bg-brand-wash font-semibold text-brand-ink'
            : 'text-sidebar-ink hover:bg-sidebar-hover hover:text-text'
        }`
      }
    >
      {({ isActive }) => (
        <>
          {isActive && (
            <span
              className="absolute left-0 top-1/2 h-8 w-[3px] -translate-y-1/2 rounded-r-full bg-brand"
              aria-hidden="true"
            />
          )}
          <span
            className={isActive ? 'text-brand' : 'text-muted-2'}
            aria-hidden="true"
          >
            {icon}
          </span>
          <span className="sr-only">{children}</span>
        </>
      )}
    </NavLink>
  );
}

function TodayIcon(): ReactElement {
  return (
    <svg
      viewBox="0 0 24 24"
      className="h-[19px] w-[19px]"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.7"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <rect x="3" y="5" width="18" height="16" rx="3" />
      <path d="M8 3v4M16 3v4M3 11h18" />
    </svg>
  );
}

function PatientsIcon(): ReactElement {
  return (
    <svg
      viewBox="0 0 24 24"
      className="h-[19px] w-[19px]"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.7"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <circle cx="12" cy="8" r="3.5" />
      <path d="M5 20c0-3.5 3.1-6 7-6s7 2.5 7 6" />
    </svg>
  );
}

function StudiesIcon(): ReactElement {
  return (
    <svg
      viewBox="0 0 24 24"
      className="h-[19px] w-[19px]"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.7"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <path d="M7 3h7l4 4v14H7z" />
      <path d="M14 3v4h4" />
      <path d="M10 12h4M10 16h4" />
    </svg>
  );
}

function BookingIcon(): ReactElement {
  return (
    <svg
      viewBox="0 0 24 24"
      className="h-[19px] w-[19px]"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.7"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <path d="M4 6h16M4 12h16M4 18h10" />
    </svg>
  );
}

function AgendaIcon(): ReactElement {
  return (
    <svg
      viewBox="0 0 24 24"
      className="h-[19px] w-[19px]"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.7"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <path d="M6 4v6a6 6 0 0 0 12 0V4" />
      <path d="M12 16v4" />
    </svg>
  );
}

function ClockIcon(): ReactElement {
  return (
    <svg
      viewBox="0 0 24 24"
      className="h-[19px] w-[19px]"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.7"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <circle cx="12" cy="12" r="8" />
      <path d="M12 8v4l3 2" />
    </svg>
  );
}

function ProfessionalsIcon(): ReactElement {
  return (
    <svg
      viewBox="0 0 24 24"
      className="h-[19px] w-[19px]"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.7"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <rect x="4" y="4" width="16" height="16" rx="3" />
      <path d="M9 9h6M9 13h6M9 17h3" />
    </svg>
  );
}
