# Theme and language: dark/light switch + English/Spanish toggle

Two switches in the top-right (next to Sign out): one toggles dark/light theme, the other toggles
English/Spanish UI language. Both persist and the whole app reacts.

## Specs

- **S1** (verbatim): "Tenemos que hacer un switch para alternar entre tema oscuro y tema claro"
- **S2** (verbatim): "otro switch al lado para alternar entre ingles y español"
- **S3** (verbatim): "apart e del switch, tambien hay que crear dicha funcionalidad obviamente" (place them next to Sign out, top-right)

## Tasks

| ID | Task | Specs | Route |
| --- | --- | --- | --- |
| T1 | Dark theme: semantic CSS variables + `html.dark` overrides + `@custom-variant dark` | S1 | parent |
| T2 | Theme context + persistence (localStorage) + switch | S1, S3 | parent |
| T3 | i18n infra: `en`/`es` dictionary + `LanguageProvider` + `t()` + persistence | S2 | parent |
| T4 | Wire both switches into the Layout header and translate the shell (nav, header, page titles) | S1-S3 | parent |
| T5 | Translate the booking/scheduling surface (SchedulingPage, DayAgenda, MonthCalendar, statuses, dialogs) | S2 | parent |
| T6 | Translate remaining pages (Patients, Professionals, Agenda, Technicians, Today, My appointments) + verification | S2 | parent |

## Log

- **L1** (verbatim): "ahora tenemos que hacer un switch en la parte superior derecha, al lado del sign out por ejemplo. Tenemos que hacer un switch para alternar entre tema oscuro y tema claro, y otro switch al lado para alternar entre ingles y español. aparte del switch, tambien hay que crear dicha funcionalidad obviamente"
- **L2** (T1-T5 delivered): dark theme via `html.dark` token overrides in `index.css`; `ThemeContext` (`medicore.theme` localStorage + `dark` class); `LanguageContext` (`medicore.lang` localStorage + `t()`); `App.tsx`/`renderWithProviders`/`App.test`/`PatientDialogs.test` wrapped with both providers. Both switches (`role=switch`) added to the Layout header next to Sign out. Shell (nav, page titles, sign out), `DayAgenda` (headers, Free/Schedule/Selected, Cancel/Reschedule/Confirm cancel/Keep, status select), `SchedulingPage` (labels, action hints, buttons), and `MonthCalendar` (legend + localized month/weekday labels) are translated via `t()`; status labels go through `status.<Status>` keys. New `ThemeLanguage.test.tsx` (2 tests). Frontend `tsc` clean, 131/131.
- **L3** (dark-mode fix): remaining `bg-white` → `bg-card` (buttons, field base, TodayPage date input) and `color-scheme: dark` on `html.dark` so native selects/options render dark. 131/131.
- **L4** (T6 progress): translated the page-level surfaces of `MyAppointmentsPage`, `TodayPage`, `PatientsPage`, `ProfessionalsPage`, `TechniciansPage`, `AgendasPage`.
- **L5** (T6 completion — visible surface): translated the nested components: `PatientForm`, `PatientList`, `NewPatientDialog`, `PatientFileDialog`, `EditPatientDialog`, `ProfessionalForm`, `ProfessionalList`, `SpecialtyAssignment`, `TechnicianForm`, `PerformerBlocksEditor`, `LoginPage`, plus the AgendasPage sub-editors (services/availability/exceptions/staff), calendar/day-agenda aria labels. Tests for LoginPage/PatientDialogs/App/PatientDialogs updated to wrap the Language+Theme providers. Frontend `tsc` clean, 131/131.
- **L6** (error/toast messages + delivery): moved the remaining API error/toast fallbacks and booking-conflict messages through the dictionary (added a non-hook `translate()` + `setCurrentLanguage` for module-level helpers like `describeBookingError` and `describeError`, wired from `LanguageContext`). Frontend `tsc` clean, 131/131. Committed on `main` and pushed to `origin/main` (HEAD `7d577f4`); the whole theme/i18n series sits on `main` (commits `77baccb`, `cf7762a`, `27579f8`, `82679d1`, `7d577f4`) — no PR/branch, committed directly to `main`.
- **L7** (validation polish): zod validation messages (required, valid date, future date, responsible UUID/minor, booking window) now resolve lazily through `translate()` via `{ error: () => ... }` and inside `superRefine`, so they follow the active language at parse time (added a test in `patientFormSchema.test.ts`). Frontend 132/132. Commit `0157835`.
- **L8** (retroactive PR attempt, resolved): a retroactive PR required rewinding `origin/main` and force-pushing; the harness safety policy blocked the force-push, and the user chose to keep `main` as-is (no retroactive PR). The validation commit was fast-forwarded into `main`; `main` and `origin/main` are at `0157835`. Branch `feat/theme-and-language` exists and is pushed as a reference (identical to `main`).

