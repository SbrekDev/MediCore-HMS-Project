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
- **Pending (T6)**: the other pages (Patients, Professionals, Agenda catalog, Technicians, Today, My appointments, patient/professional dialogs) still render English strings; they need dictionary keys + `t()` wiring in a follow-up pass. English default keeps existing tests green.
