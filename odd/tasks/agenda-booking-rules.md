# Feature: agenda observaciones + booking rules

Add a free-text "Observaciones" field to a professional's agenda, and a configurable per-agenda booking-rule engine (per-insurer daily cap first, first-time-patient rules next) enforced at booking time: hard block for Receptionist, warning + override for Admin.

## Specs

- S1 — Observaciones field, requested verbatim: "falta un campo llamado \"observaciones\" que iría entre el calendario y la agenda exceptions, en donde se especifican cosas que indique cada profesional para su turnera, es un simple campo de texto donde por ejemplo el admin pueda poner lo que el medico requiere, por ejemplo \"solo 3 pacientes de swiss medical por día\" o cosas por el estilo para que los agentes que reserven turnos sepan."
- S2 — Placement: the Observaciones input renders between the weekly calendar editor and the agenda exceptions editor on the admin agenda page. Admin edits it; it is saved with the agenda and readable by whoever books.
- S3 — Cap behaviour, user decision verbatim: "el recepcionista no puede, un bloqueo duro. pero el admin solo un warning, el puede agendar para casos particulares".
- S4 — Coverage source, user decision: "Elegible por turno, precargada" — the booking form shows a coverage field pre-filled from the patient's active coverage and editable for that appointment. The selected insurer is what counts against the cap.
- S5 — Rule configuration, user decision verbatim: "la primera opcion, tabla por obra social, pero tambien debe quedar la config para otras cosas como por ejemplo, un cupo para pacientes de primera vez por dia, o por ejemplo no pacientes de primera vez por la tarde". A per-agenda table of rules, one row per (insurer, max/day); insurers without a row are unlimited. The model must be a generic rule list, not a single-purpose cap table.
- S6 — Rule types to support now: `InsurerDailyCap` (insurer + max per day), `FirstTimeDailyCap` (max first-time patients per day), `FirstTimeTimeBlock` (no first-time patients inside a time range, e.g. afternoons).
- S7 — Blocking semantics: when a rule is violated, a Receptionist gets a hard rejection (HTTP 409, no appointment created, no state mutated); an Admin gets a warning the UI shows, and may confirm to book anyway via an explicit override flag. Override is Admin-only; a Receptionist sending the flag must still be rejected.
- S8 — "First time" definition (technical decision, documented): the patient has no prior appointment with that professional before the requested day, excluding cancelled appointments.
- S9 — Counting semantics: the daily cap counts that professional's appointments on that calendar day with the same insurer, excluding cancelled ones. Confirmed, completed and no-show all consumed the slot.

## Tasks

- T1 [S1, S2] Observaciones end to end: `Agenda.BookingNotes`, UpdateAgenda/GetAgenda + EF migration `20261203005340_AddAgendaBookingNotes`, admin agenda textarea between calendar and exceptions, shown on the scheduling board via `GetAvailability`. Route: inline. Commit: `de53bfb`.
- T2 [S5, S6] Generic `AgendaBookingRule` entity + EF config/migration + admin CRUD (list/replace rules through the agenda endpoint). Route: inline. Commit: pending.
- T3 [S4] Per-appointment coverage: expose the patient's active coverage, add insurer to `Appointment` + `BookAppointment`, migration, booking form coverage select pre-filled from the patient. Route: inline. Commit: pending.
- T4 [S3, S6, S7, S8, S9] Rule evaluation in the scheduling pipeline + role-aware block/override + error codes and HTTP mapping + frontend warning/confirm flow. Route: inline. Commit: pending.
- T5 [S6] First-time rules (daily cap and time block) evaluation + admin UI for all three rule types. Route: inline. Commit: pending.
- T6 Verification: focused backend suites, full backend suite, frontend suite, independent verification (high risk: concurrency in booking, public DTO contracts, migration). Commit: pending.

## Log

- L1 — Original request verbatim: "bien, tenemos que cambiar algunas cosas tanto en front como en back, como lo hablado en sesiones previas, falta un campo llamado \"observaciones\" que iría entre el calendario y la agenda exceptions, en donde se especifican cosas que indique cada profesional para su turnera, es un simple campo de texto donde por ejemplo el admin pueda poner lo que el medico requiere, por ejemplo \"solo 3 pacientes de swiss medical por día\" o cosas por el estilo para que los agentes que reserven turnos sepan. Tambien, del lado del admin, por ejemplo si el medico dice que solo se puede 3 de swiss por dia, que la agenda se bloquee cuando se quiera agendar a un 4to paciente con esa obra social en un dia ya completo, que salga algun warning o algo asi"
- L2 — User decisions (structured answers): (1) cap exceeded → Receptionist hard block, Admin warning + can book for particular cases; (2) coverage selectable per appointment, pre-filled from the patient; (3) per-insurer table AND a generic config that also covers first-time-patient daily cap and no-first-time-in-the-afternoon rules.
- L3 — Prior state discovered: booking was coverage-blend end to end (`BookAppointment` never read `CoverageEntries`; `PatientDto` exposes no coverage). `AppointmentEndpoints.MapErrorResult` returns 400 for `Appointment.SobreturnoCapExceeded`/`SobreturnoWithinNormalCapacity` while `frontend/src/features/booking/errors.ts` expects 409 — a pre-existing mismatch to fix while touching that mapping.
- L4 — T1 evidence: Application 38/38, Domain 29/29, Architecture 3/3, frontend 111/111 (18 files), `tsc -b` clean, solution build 0 errors. Base branch moved from `main` to `feat/scheduling-workbench` (unmerged work the user is actively using); every file T1 touched was identical across both. Pre-existing defect found and NOT fixed (out of scope): `GET /api/professionals/{id}/agenda` is `AdminOnly` yet `SchedulingPage` calls it for reception users, so the calendar/exceptions panel 403s for Receptionist. Observaciones therefore ship through `GetAvailability` (ClinicalStaff).
- L5 — User profile decision: balanced for T1/T2/T3/T5, **pro for T4** (rule engine inside the lock-guarded booking pipeline, role security, cap counting under concurrency) plus independent verification and a native review with risk+reliability lenses. The user will switch profiles when T4 starts.
