# agenda-booking-ux — booking/agenda/patient UX polish

Polish the booking workflow end to end: toast feedback on agenda saves, a per-insurer time-block booking rule, a clearer weekly-availability label, and patient data view/edit from /patients and /booking.

## Specs

- S1 — Toast on save, verbatim: "un toast de exito o error al guardar cambios".
- S2 — Insurer time-block rule, verbatim: "en booking rules tambien por ejemplo debe poder editarse en que horario no pacientes de tal obra social, por si algun medico quiere restringir pacientes de tal obra social solo de tarde por ejemplo". Semantics (technical, mirrors `FirstTimeTimeBlock`): a rule keyed by insurer + `[StartTime, EndTime)` blocks that insurer's patients inside the window. Blocking follows the existing S3/S7 convention of agenda-booking-rules: hard block for Receptionist (409, no mutation), warning + override for Admin.
- S3 — Add-rule confirmation toast, verbatim: "al poner add rule debe saltar el toast de confirmacion".
- S4 — Weekly availability label, verbatim: "en weekly availability no se poraue dice day 1 o day 2 cuando es de mañana o de tarde, siendo que es realmente el mismo dia". The block row label must reflect the selected weekday (e.g. "Monday"), not a "Day N" counter that implies distinct days.
- S5 — Patient data button, verbatim: "en /patients debe haber un boton para entrar a los datos del paciente".
- S6 — Edit patient data, verbatim: "tanto en /patients como en /booking deben poder modificarse los datos de los pacientes (admins y recepcionistas)". Reuse the existing `PUT /api/patients/{id}` (ReceptionStaff) contract: first name, last name, birth date, contact, address, responsible patient id. Document type/number are identity and stay read-only.

## Tasks

- T1 [S1, S3] Toast system (success/error/confirm) wired into the agenda save and the "Add rule" action. Profile: balanced. Route: writer.
- T2 [S2] `InsurerTimeBlock` rule type end to end: domain enum, agenda CRUD validation, `BookAppointment` evaluation under the lock, 409 error code + mapping, rule editor (insurer + start/end), override recognition. Profile: pro. Route: writer + independent verify + native review.
- T3 [S4] Weekly availability block label shows the selected weekday. Profile: balanced. Route: writer.
- T4 [S5] Patient detail button in /patients opening the patient file. Profile: balanced. Route: writer.
- T5 [S6] Edit patient data from /patients and /booking via the existing `PUT /api/patients/{id}`. Profile: balanced. Route: writer.

## Log

- L1 — Original request, verbatim: "genial, ahora falta arreglar algunas otras cosas. por ejemplo, un toast de exito o error al guardar cambios, en booking rules tambien por ejemplo debe poder editarse en que horario no pacientes de tal obra social, por si algun medico quiere restringir pacientes de tal obra social solo de tarde por ejemplo. tambien al poner add rule debe saltar el toast de confirmacion. en weekly availability no se poraue dice day 1 o day 2 cuando es de mañana o de tarde, siendo que es realmente el mismo dia. Tambien por otra parte, en /patients debe haber un boton para entrar a los datos del paciente y tanto en /patients como en /booking deben poder modificarse los datos de los pacientes (admins y recepcionistas)"
- L2 — Delivery instruction, verbatim: "si consideras necesario pushear y mergear lo que tenemos actualmente hacelo, para dividir bien las features". Done before this feature: `scheduling-workbench` merged via PR #39 and `agenda-booking-rules` via PR #40; `main` is clean and this feature branches from it.
- L3 — Scope decision: all five tasks together in one feature. Profile per task decided here: T1 balanced, T2 pro (rule evaluation inside the lock-guarded booking pipeline, role security, new error contract), T3 balanced, T4 balanced, T5 balanced.
