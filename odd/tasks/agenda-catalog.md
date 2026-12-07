# agenda-catalog — multiple bookable agendas (turneras) with study services

Rework "agenda" from a per-professional availability config into a first-class, named agenda catalog. Each agenda owns its availability and may offer study services (imaging, cardiology, ultrasound, CT) performed by technicians or doctors. The booking screen selects an agenda instead of a specialty; specialty moves into the professional search as a filter plus pills.

## Specs

Quoted verbatim from the user (L1) plus the decisions made in this session:

- **S1** (verbatim): "En la seccion /booking, en la parte speciality eso esta mal, no era la idea original" — the top specialty selector is removed from `/booking`.
- **S2** (verbatim): "la especilaidad puede buscarse en el mismo campo de search professionals y debe aparecer la especialidad de los profesionales en la lista (pueden ser pills por ej)".
- **S3** (verbatim): "la seccion de arriba no debe ser para buscar la especialidad, sino para seleccionar el tipo de agenda, ya que debe haber multiples agendas (e inclusive el admin puede crear mas)".
- **S4** (verbatim): "no es lo mismo una agenda para la parte de consultas con especialistas de manera ambulatoria, o prequirurgicos, o turnos de estudios por ejemplo (diagnostico por imagenes, cardiología, ecógrafos, tomógrafos, etc). Debe ser un sistema para poder elegir las diversas agendas que abarcan todo lo del sanatorio."
- **S5** (user decision): each agenda owns its own availability (weekly blocks, sobreturnos cap, booking rules, notes, exceptions). A professional may belong to several agendas and therefore have different hours in each.
- **S6** (user decision): an agenda books **professionals + study services/resources** (imaging, ultrasound, CT); a new `Service` concept.
- **S7** (user clarification, verbatim): "hay estudios que los hace el mismo medico que da la consulta, tambien deben poder agregarse por ejemplo … pero en general por ej, en lo de ecografias son tecnicos, no medicos los que las realizan, es personal distinto". Technicians are a **separate entity** from doctors (user decision: two entities).
- **S8** (user decision, verbatim): "bien si, descarta la db y reseed" — the development database is disposable; the new schema is recreated and seeded rather than preserved.

## Proposed domain model

```
Agenda (first-class, named, active, owns availability)
├── Id, Name, Description?, IsActive
├── MaxSobreturnosPerDay, BookingNotes
├── Blocks[]          weekly availability template
├── Exceptions[]      per-date full-day / window exceptions
├── Rules[]           insurer/first-time/time-block booking rules
├── Services[]        → Service
├── Doctors[]         → AgendaProfessional (doctor membership)
├── Technicians[]     → AgendaTechnician (technician membership)
└── Appointments[]    → Appointment (AgendaId required)

Service (study type inside an agenda)
├── Id, AgendaId, Name, ResourceName?, DefaultDurationMinutes, IsActive
└── performers: doctors and/or technicians scoped to this service

Professional (doctor — unchanged)
├── FirstName, LastName, NationalLicenseMN, ProvincialLicenses, Specialties

Technician (new — non-medical staff)
├── Id, FirstName, LastName, RegistrationNumber?, IsActive
└── no specialties, no MN/MP

AgendaProfessional  → AgendaId, ProfessionalId, ServiceId?
AgendaTechnician    → AgendaId, TechnicianId, ServiceId?

Appointment
├── …existing fields…
├── AgendaId      (new, required)
├── ServiceId     (new, optional — set for studies)
├── ProfessionalId (becomes nullable — the doctor performer)
├── TechnicianId  (new, nullable — the technician performer)
└── SpecialtyId   (becomes nullable — required only for a doctor performer)
```

**Semantics (defaults to confirm):**

1. Availability lives on the **Agenda**; the per-professional `Agenda` of today is retired. A person's bookable time is the union of the agendas they belong to.
2. **Performer** is exactly one of `ProfessionalId` (doctor) or `TechnicianId`, enforced by a check constraint.
3. `SpecialtyId` is required **only** when the performer is a doctor (consultation, or a study the doctor performs). For a technician it is always null; the `Service` names what is being done.
4. Duration: `Service.DefaultDurationMinutes` for studies; `ProfessionalSpecialty` duration (override → specialty default) for consultations.
5. Overlap prevention: patient (global), performer (doctor globally across agendas; technician globally), and service/resource (per service — the machine/room), plus agenda grid capacity (blocks − exceptions ÷ duration) and per-agenda sobreturno/rule logic.
6. **Booking flow:** agenda → (service, if the agenda has studies) → performer (search: doctors with specialty pills + technicians) → (specialty, only if doctor) → date/time → confirm.
7. **Migration (demo):** integration tests already use fresh Testcontainers DBs; the dev DB is disposable. Default agendas (`Consultas ambulatorias`, `Prequirúrgicos`, `Diagnóstico por imágenes`) and study services are seeded idempotently; demo doctors and technicians are re-linked. The seed catalog gains study specialties (Radiología, Ecografía) for doctors who perform studies.

## Tasks

| ID | Task | Specs | Route | Profile | Critical |
| --- | --- | --- | --- | --- | --- |
| T1 | Introduce the named `Agenda` catalog entity and `Service`, keeping the legacy per-professional API compatible during the cutover | S3, S4, S5, S6 | parent | **pro (kimi)** | yes |
| T2 | Add `Technician` entity + application/endpoints (register/list/edit) | S7 | worker | pro | yes |
| T3 | Membership joins `AgendaProfessional` + `AgendaTechnician` with `ServiceId` scoping; agenda assignment use cases | S4, S7 | worker | **pro (kimi)** | yes |
| T4 | `Appointment` performer model (`ProfessionalId` nullable + `TechnicianId`, exactly one; `SpecialtyId` nullable; `AgendaId`/`ServiceId`) | S7 | worker | **pro (kimi)** | yes |
| T5 | `AppointmentScheduler` + `BookAppointment`: agenda capacity, service duration, performer/service overlap, specialty only for doctors, per-agenda sobreturnos/reglas | S4, S5, S7 | worker | **pro (kimi)** | yes |
| T6 | EF Core migration (existing data → new model) + idempotent seeders (default agendas, study services, study specialties, demo doctors/technicians) | S4, S6, S7 | worker | **pro (kimi)** | yes |
| T7 | Agenda catalog + service CRUD application layer + endpoints (Admin) | S3, S4, S6 | worker | pro | yes |
| T8 | Booking contract: availability per agenda, performers per agenda/service (doctors with specialties + technicians), `BookAppointment` accepts `agendaId`/`serviceId`/performer/`specialtyId?` | S1, S2, S4, S7 | worker | pro | yes |
| T9 | `ListProfessionals`/`ListTechnicians` expose specialties/services for the pills | S2 | worker | balanced | no |
| T10 | `/booking` (`SchedulingPage`): agenda selector replaces specialty; performer search (doctors + technicians) with specialty pills; service selector; flow update | S1, S2, S3, S7 | worker | pro | yes |
| T11 | Admin: Agendas catalog screen (CRUD + availability + assign doctors/technicians + services) + Technicians screen | S3, S4, S5, S6, S7 | worker | pro | yes |
| T12 | Booking schema/flow (`bookingSchema`, `CreateAppointmentRequest`) for `agendaId`/`serviceId`/performer/`specialtyId?` | S1, S2 | worker | balanced | no |
| T13 | Backend tests: domain, application, integration for the new model and scheduling semantics | S1-S7 | worker | pro | yes |
| T14 | Frontend tests for the reworked booking board and agenda catalog | S1, S2, S3 | worker | balanced | no |
| T15 | Independent verification + native review of the high-risk slices (T1-T8) | S1-S7 | verify + native | — | yes |
| T16 | Retire the legacy per-professional agenda UI/endpoints after the catalog cutover and prove the remaining contract | S3, S5 | parent | **pro (kimi)** | yes |

Model routing note: **pro (kimi)** = strongest model, for domain redesign, scheduling correctness, migration, booking pipeline, performer modelling, and the booking/admin rewrites. `balanced` is enough for DTO/pills/schema plumbing and frontend tests.

## Log

- **L1** (verbatim, this session): "En la seccion /booking, en la parte speciality eso esta mal, no era la idea original, la especilaidad puede buscarse en el mismo campo de search professionals y debe aparecer la especialidad de los profesionales en la lista (pueden ser pills por ej). pero la seccion de arriba no debe ser para buscar la especialidad, sino para seleccionar el tipo de agenda, ya que debe haber multiples agendas (e inclusive el admin puede crear mas). ya que no es lo mismo una agenda para la parte de consultas con especialistas de manera ambulatoria, o prequirurgicos, o turnos de estudios por ejemplo (diagnostico por imagenes, cardiología, ecógrafos, tomógrafos, etc). Debe ser un sistema para poder elegir las diversas agendas que abarcan todo lo del sanatorio. es un cambio grande, debe planificarse muy bien"
- **L2** (user decisions): (1) cada agenda tiene su propia disponibilidad; (2) se reservan profesionales + servicios/estudios.
- **L3** (user clarification, verbatim): "hmm no entendi bien la 1 y la 2, la idea es que haya varias agendas y haya profesionales distintos cargados en diversas agendas, (pero como hay estudios que los hace el mismo medico que da la consulta, tambien deben poder agregarse por ejemplo) pero en general por ej, en lo de ecografias son tecnicos, no medicos los que las realizan, es personal distinto". Decision: technicians are a **separate entity** from doctors.
- **L4**: domain/API/frontend audit evidence: today `Agenda` is 1:1 with `Professional` (`src/Domain/Entities/Agenda.cs:15`), no name/type; `/booking` = `SchedulingPage` with a global specialty `Select` (`SchedulingPage.tsx:448-474`) and a name/license-only search (`SchedulingPage.tsx:201-208`); `ProfessionalDto` has no specialties (`frontend/src/features/professionals/types.ts:7-12`); no `CreateAgenda`/`DeleteAgenda` use cases exist (upsert only, `UpdateAgenda.cs:141-160`). Original "turnera" intent recorded in `odd/tasks/scheduling-workbench.md` L1/S6.
- **L5** (verbatim, implementation authorization): "bien si, descarta la db y reseed, ahi cambie a kimi k3, mandale nomas". Runtime confirmed `PI_MODEL=kimi-k3`; branch `feat/agenda-catalog` created from `main`.
- **L6** (T1 delivery): commit `ccf087d` (`feat(agenda): introduce named catalog services`). Evidence: domain AgendaTests 4/4, application Agenda tests 26/26, integration AgendaEndpointTests 7/7. Independent verifier launch was rejected for a missing Risk declaration and was not retried; focused checks ran inline. Native review initially returned correction R3-002 (legacy full name could exceed Agenda.Name nvarchar(120)); fixed with the bounded name `Consultas ambulatorias` plus a long-name regression test. Human authorized the required `scope_changed` recovery; successor lineage `review-6babfd1f0dc66067` approved and was acknowledged. Non-blocking advisories recorded for the design-time SA password (pre-existing), empty legacy-name backfill (irrelevant under S8 disposable DB), Down migration with null ProfessionalId (refuted), and unguarded service duration (validation assigned to T7).
- **L7** (T2 implementation and verification): delegated writer was unavailable and made zero tool calls/edits, so T2 was implemented inline with kimi-k3. TechnicianRegistrationTests 6/6 and technician integration tests 9/9 (including four verifier-proposed validation probes) pass. Independent `gentle-ai-verify` returned **S7 MET, no blockers**, with full build and real SQL Server execution in scratch. Advisory accepted: PUT is a full replacement, so an omitted non-nullable `isActive` binds false; the admin client must always send it. No unauthenticated test was added because that is standard ASP.NET Core authorization behavior.
- **L8** (T2 delivery and native review): commit `6ebe10d` (`feat(technicians): add non-medical staff management`). Native lineage `review-dc571861d9c63a8b` approved after risk+reliability review and was acknowledged. Non-blocking follow-ups assigned to T11: reject an omitted `isActive` instead of silently deactivating, and add GET-by-id so the POST Location header resolves.
- **L9** (T3 implementation and independent verification): commit `4a9d339`. AgendaMembershipTests 8/8 and integration AgendaMembershipSchemaTests + AgendaEndpointTests 9/9 pass. A real SQL probe caught duplicate general memberships because EF had filtered the composite unique index to `ServiceId IS NOT NULL`; complementary unique indexes for `ServiceId IS NULL` fixed it and the probe passed. Independent `gentle-ai-verify` returned **S4/S5/S7 MET, no blockers**, plus `has-pending-model-changes` clean and an empty scratch DriftProbe. Advisories: general and service-scoped memberships may coexist (allowed); duplicate assignment has a DB backstop but a race would surface 500 until T7 maps `DbUpdateException` to Conflict; technician negative-path probes were incorporated, bringing the application suite to 8/8.
- **L10** (verbatim, explicit stop boundary): "FRENA CUANDO TERMINES T3". T4 must not start in this session; stop after T3 delivery, verification, native review and session handoff.
- **L11** (T3 native review and checkpoint): lineage `review-69dafd98db974eb4` approved after risk+reliability review and was acknowledged. Non-blocking advisories assigned to T7 (translate duplicate-assignment unique-index races to domain Conflict) and T13 (add SQL coverage for service-scoped professional and both technician uniqueness paths). Slice boundary at the user-requested stop: T1 `ccf087d`, T2 `6ebe10d`, T3 `4a9d339`; 5684 authored changed lines, dominated by generated EF Designer/snapshot files. Any later publishing should use these commits as chained review slices; push/PR/merge were not requested and were not performed.
- **L12** (T4, resumed session, model `deepseek-v4-pro`): `Appointment` performer model implemented. `ProfessionalId` and `SpecialtyId` become nullable; `TechnicianId` and `ServiceId` added; exactly-one performer enforced by a domain invariant (`HasExactlyOnePerformer` / `IsSpecialtyValidForPerformer`) and an EF check constraint `CK_Appointments_ExactlyOnePerformer`. **Decision:** `AgendaId` is `Guid?` (nullable) in T4 as a transitional cutover state, not `required` as the target model states; making it required now would force the legacy booking integration tests (which book without an agenda) to be rewritten, and that belongs to T5/T8/T13. T5 reworks `BookAppointment` and makes `AgendaId` required. Migration `20261207190259_AddAppointmentPerformerModel` adds the nullable columns, FKs (Agendas/Services/Specialties/Technicians, all Restrict) and the check constraint. Application cutover shims: `BookAppointment` writes `AgendaId = legacy agenda?.Id` + `TechnicianId = null`; `ListAppointments`/`RescheduleAppointment` project through `GetValueOrDefault()`/`.Value`; `DemoClinicSeeder` resolves the professional's legacy agenda. Evidence: build clean; domain 38/38 (8 new `AppointmentPerformerModelTests`), application 65/65, architecture 3/3, integration 153/153 (green after Docker Desktop was started). Committed as `c70e90e`.
- **L13** (T5, scheduler rework, inline — worker `provider_unavailable` again): `AppointmentScheduler` reworked to the performer model. `SchedulingRequest`/`ExistingAppointment` now carry `ProfessionalId`/`TechnicianId`/`ServiceId` nullable plus nullable `SpecialtyId`. New rules: exactly-one performer (`Appointment.InvalidPerformer`), doctor-requires-specialty (`Appointment.SpecialtyRequiredForDoctor`), technician-forbids-specialty (`Appointment.SpecialtyNotAllowedForTechnician`), technician overlap (`Appointment.TechnicianOverlap`), service/resource overlap (`Appointment.ServiceOverlap`); doctor overlap and patient overlap and all sobreturno semantics preserved. `BookAppointment` and `RescheduleAppointment` build the new records on the legacy doctor path (`TechnicianId`/`ServiceId` null). **Decision:** service duration (`Service.DefaultDurationMinutes`) and `agendaId`/`serviceId` in `BookAppointment.Command` are deferred to T8 (they need the booking-contract change); the scheduler already owns the service-overlap rule for when T8 reaches it. Evidence: build clean; domain 46/46 (12 updated + 8 new scheduler tests), application 65/65, integration 153/153.
- **L14** (T6, catalog seeders, inline): `SpecialtySeedData` gains the study specialties `RADIOLOGY` (Radiología) and `ULTRASOUND` (Ecografía). `DemoClinicSeeder` gains three named catalog agendas (`Consultas ambulatorias`, `Prequirúrgicos`, `Diagnóstico por imágenes`) with weekly blocks, two study services on the imaging agenda (`Ecografía`, `Radiología`), two demo technicians, and memberships: all six demo doctors into `Consultas ambulatorias` (general), the cardiologist into `Diagnóstico por imágenes` scoped to `Ecografía` (she now also holds `ULTRASOUND`), and the two technicians scoped to their service. Idempotent (keyed on name / registration number / membership triple). **Decision:** the schema migration was already produced in T4 (`AddAppointmentPerformerModel`), so T6's "existing data → new model" is folded into the reseed under S8 (disposable DB) rather than a separate data migration; making `AgendaId` required remains T8. Evidence: build clean; new `DemoClinicSeederTests` (catalog + idempotency) pass, seed-related integration tests 14/14.
- **L19** (T9, performer pills data): `ListProfessionals` now exposes `SpecialtyDto` (`Id`, `Name`, `Code`, `IsPrimary`) on `ProfessionalDto` (via `ProfessionalSpecialty` → `Specialty` join), and `GetProfessional` returns the same specialties. `ListTechnicians` exposes `ServiceDto` (`Id`, `Name`) on `TechnicianDto` (via `AgendaTechnician` → `Service` join, distinct). The frontend type updates are T10/T12.
- **L18** (T8, booking contract): `BookAppointment.Command` now accepts `AgendaId` (required) + `ServiceId`/`ProfessionalId`/`TechnicianId`/`SpecialtyId` (all nullable, exactly one performer). `Appointment.AgendaId` becomes required (`Guid`), migration `MakeAppointmentAgendaRequired`. The handler resolves the agenda by id, locks the performer (new `LockTechnicianAnchorRowsAsync` for technicians), computes duration from the study `Service` or the doctor specialty, and keys the insurer/first-time daily caps by agenda instead of professional. `CreateAppointmentRequest` and the POST endpoint updated; booking integration tests migrated to the new contract (`SeedScenarioAsync` now creates a catalog agenda).
- **L17** (RDD off + T7 correction): the T7 native review (`review-540200931e3a5b38`) found two real findings — R1/R3 (service routes ignored the parent agenda id) — which I fixed by scoping `UpdateService`/`DeleteService` to their agenda (commit `87b6e03`). The review closure (targeted validator) is blocked by a host binding defect (`collectBinding missing or stale`); per user decision, `gentle-ai review mode disable --scope clone` was run (RDD now off) and the correction lineage is left for the host to resolve later. Continue T8-T9; the user asked to STOP after T9.
- **L16** (T7, agenda catalog + service CRUD, inline): added the catalog CRUD use cases `CreateAgenda`, `ListAgendas`, `UpdateCatalogAgenda`, `DeleteAgenda` (named agendas, `ProfessionalId` null) and `CreateService`, `ListServices`, `UpdateService`, `DeleteService` (services scoped to an agenda), plus `/api/agendas` and `/api/agendas/{id}/services` endpoints (list: ReceptionStaff; mutations: AdminOnly) and DI registrations. `UpdateCatalogAgenda` is a new name to avoid the legacy per-professional `UpdateAgenda`. Delete is guarded (Conflict when the agenda/service still has appointments); agenda delete cascades blocks/rules/services/memberships. Validation: agenda name ≤120, description ≤500; service name/resource ≤120, duration 1–480. Evidence: build clean; domain 46/46, application 65/65, architecture 3/3; new `AgendaCatalogEndpointTests` 5/5.
- **L15** (native review, T4-T6 committed range): the earlier accumulated candidate (base `ccf087d`, T1→T6) hit `lens_context_budget_exceeded`; re-started with a smaller explicit `baseRef` `4a9d339` (T3) so the candidate is the unreviewed T4-T6 slice (15 files, 2299 lines). Lineage `review-b2a2946d603eb4bc` (medium tier, `review-risk` + `review-reliability`) **approved and acknowledged**; authority burned. Non-blocking advisories (all WARNING, no correction): **R1-down-migration-performer-data-loss** and **R3-001** (the `Down` migration drops the new columns and makes `ProfessionalId`/`SpecialtyId` NOT NULL, so rolling back after a technician appointment fails or loses the performer — acceptable under S8 disposable DB, down migrations not exercised); **R3-002** (`ListAppointments` projects via `GetValueOrDefault`, so a technician appointment would surface `Guid.Empty` instead of null — follow-up with the T8/T9 DTO rework); **R3-003** (`RescheduleAppointment` still assumes a doctor performer — follow-up with T8 technician booking).
