# Patient Studies (estudios por paciente)

Feature: guardado y visualización de estudios clínicos por paciente (imágenes, informes, PDFs). Acceso: Admin + Professional + Technician cargan y ven; Receptionist excluida. Portal del paciente fuera de alcance (futuro).

## Specs

- S1 — "el guardado y visualizacion de los estudios de cada paciente, ya sean imágenes, informes, pdfs, etc." → estudio por paciente con múltiples archivos de distinto tipo.
- S2 — "tanto los medicos que realizan estudios como los técnicos realicen la carga de dichos datos" → upload: Professional + Technician (+ Admin, ver S3).
- S3 — "solo pueda visualizarlo el medico para cuando esté en la consulta con el paciente, por supuesto el admin tambien tiene que tener acceso, pero la recepción no" → view: Professional + Admin; Receptionist excluida. (L2 aclara: Technician también ve — "Carga y visualización".)
- S4 — "la seccion de carga de estudios y la seccion de visualización de estudios" → dos secciones de UI.
- S5 — "la informacion medica de cada paciente es privada y legalmente no se puede revisar si no es un medico" + "a futuro la idea es desarrollar un sistema portal del paciente ... pero eso será despues" → privacidad médica como requisito; portal del paciente fuera de alcance.
- S6 — "el admin (solo el admin) pueda borrar estudios" → borrar estudio (con sus archivos) = solo Admin.
- S7 — "que puedan modificarse por si hay algun error" → editar metadatos del estudio (título, descripción, fecha, estado) = ClinicalRecords (Admin + Professional + Technician), para corregir errores de carga.
- S8 — "si un paciente agenda y asiste a un turno ... ya debe crearse el item con los datos del paciente, la obra social ... fecha, profesional que atendio ... el registro debe ser automatico" → al completar un turno que tiene `ServiceId`, crear el `Study` automáticamente con PatientId, InsurerId, StudyDate, ProfessionalId/TechnicianId y ServiceId; solo la carga de archivos queda manual.

## Tasks

- T1 (S2,S3, backend): Add `Technician` Identity role + `ClinicalRecords` policy + technician demo account; tests. Commit: `feat(identity): add Technician role and clinical-records policy` (f9f55ab)
- T2 (S1, backend): Add `Study` + `StudyFile` entities, `StudyStatus`, EF configs, migration, audit registration; tests. Commit: `feat(domain): add Study and StudyFile entities` (d6450a1)
- T3 (S1, backend): Add `IStudyFileStorage` abstraction + `LocalStudyFileStorage` + options + DI + storage dir gitignore; tests. Commit: `feat(storage): add local study file storage` (0be2270)
- T4 (S1,S2, backend): Study use cases (create+files, add files, list by patient, get, download) + DTOs; tests. Commit: `feat(application): add study use cases` (9d47636)
- T5 (S2,S3, backend): `/api/studies` endpoints (multipart upload, stream download) + integration tests incl. Receptionist 403 and Technician access. Commit: `feat(api): add study endpoints` (64358a6)
- T6 (S3, frontend): Technician role + `ALL_STAFF`/`STUDIES_ACCESS` policies, role-aware landing, route + nav; tests. Commit: `feat(web): add patient studies module` (7f1f012)
- T7 (S2,S4, frontend): Study upload section (patient picker + multipart upload); tests. Commit: `feat(web): add patient studies module` (7f1f012)
- T8 (S3,S4, frontend): Study visualization section + patient-file link; tests. Commit: `feat(web): add patient studies module` (7f1f012)
- T9 (S1-S5, docs): README roles/feature documentation. Commit: `docs: document patient studies feature` (17a4181)
- T10-T14 (S6-S8, backend): Study attribution fields + migration (`AddStudyAttribution`), `UpdateStudy`, `DeleteStudy` (admin-only), auto-registration on appointment completion (`StudyAutoRegistration` hooked into `CompleteAppointment`/`SetAppointmentStatus`), and `ListStudies` attribution names. Commit: `feat(api): add study edit, delete and auto-registration` (351c026)
- T15 (S6-S8, frontend): Edit + delete (admin) actions + attribution fields. Commit: `feat(web): study edit, delete and attribution` (94918ff)
- T16 (S6-S8, docs): README documentation. Commit: `docs: document study edit, delete and auto-registration` (371e2b9)

## Log

- L1 (original request, verbatim): "buenas, ahora tenemos que continuar con otra feature, consiste en el guardado y visualizacion de los estudios de cada paciente, ya sean imágenes, informes, pdfs, etc. la idea es que tanto los medicos que realizan estudios como los técnicos realicen la carga de dichos datos, y que solo pueda visualizarlo el medico para cuando esté en la consulta con el paciente, por supuesto el admin tambien tiene que tener acceso, pero la recepción no, ya que la informacion medica de cada paciente es privada y legalmente no se puede revisar si no es un medico. asi que tenemos que hacer toda esa feature nueva, la seccion de carga de estudios y la seccion de visualización de estudios. hay que tener en cuenta que a futuro la idea es desarrollar un sistema portal del paciente, para que con su cuenta propia el paciente pueda ingresar al portal, agendar sus propios turnos y ver sus estudios/resultados, pero eso será despues, antes debemos crear la feature mencionada."
- L2 (decisiones, 2025-01 de sesión): Almacenamiento = carpeta local + metadatos en DB (abstracción `IStudyFileStorage` swappable a S3/MinIO). Técnicos = "Carga y visualización" (a diferencia de lo literal en L1, ahora también ven los estudios que cargan).
- L3 (ajuste técnico): No se agregó `ApplicationUser.TechnicianId`: la atribución de carga se cubre con auditoría (UserId); el acceso es por rol, no por vínculo de entidad. La migración `AddStudies` incluye snapshot auto-generado (Designer) que infla el conteo de líneas, no es código manual.
- L4 (cierre backend/frontend): Backend (T1-T5) y frontend (T6-T8) implementados con TDD. Docker no disponible localmente → las pruebas de integración Testcontainers (`StudySchemaTests`, `StudyEndpointTests`, `DemoDataSeederTests`) compilan pero no se ejecutaron local; se validaron las suites unit/arquitectura/integración-no-Docker. El diff supera las ~400 líneas por snapshots de migración auto-generados + módulo frontend; el shape de entrega (chained PRs) es decisión del usuario al publicar.
- L5 (continuación, verbatim): "Faltaría agregar una funcion para que el admin (solo el admin) pueda borrar estudios, o que puedan modificarse por si hay algun error. tambien debe actualizarse automaticamente por ejemplo, si un paciente agenda y asiste a un turno de alguna agenda, por ejemplo ecografia, ya debe crearse el item con los datos del paciente, la obra social con la que realizo el estudio, fecha, profesional que atendio y todos los datos, lo que debe estar manual por ejemplo es la carga de los estudios/imagenes/informes, pero el registro debe ser automatico"
- L6 (verificación independiente): `gentle-ai-verify` revisó la superficie de autorización (Risk: item 2) y dictaminó PASS en los 7 controles (policies ClinicalRecords/AdminOnly, auth por endpoint sin huecos, handlers sin auth por datos de cliente, descarga sin cruce entre estudios, delete admin-only con limpieza de storage, guard frontend UI-only, tests que fijan la matriz de permisos). Sin hallazgos de autorización; advisory menor documentado: archivo huérfano en disco si falla la limpieza best-effort tras borrar.
