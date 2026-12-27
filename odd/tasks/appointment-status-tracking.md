# Appointment status tracking: waiting-room states + color indicator

Track where an appointment is in the waiting room: currently only Confirmed / Completed /
Cancelled / NoShow exist. Add "siendo atendido" (who the doctor is attending right now), plus
"médico atrasado" and "paciente atrasado", show a colored dot before the time in the day agenda
and a legend/tooltip for the colors.

## Specs

- **S1** (verbatim): "vamos a necesitar agregar un estado de siendo atendido, para que se pueda saber a quien esta en ese momento atendiendo el médico"
- **S2** (verbatim): "si el horario del turno por ej ya pasó y el medico viene atrasado, tiene que estar ese estado"
- **S3** (verbatim): "si paso la hora del turno y el paciente no se presentó (y el médico lo llamó a su consultorio), tiene que estar en estado de paciente no se presento"
- **S4** (verbatim): "agregar en la agenda al principio (antes del horario) un pequeño círculo con el color correspondiente al estado y tambien agregar una pequeña leyenda... o sino que aparezca el nombre del estado al pasar el mouse arriba del circulo"
- **S5** (decisions): new states = Siendo atendido + Médico atrasado + Paciente atrasado (NoShow ya existe). Mechanics = mixta: transiciones manuales; "atrasado" y "no show" time-gated (solo habilitados cuando ya pasó la hora del turno); "siendo atendido" y "atendido" siempre disponibles. Permisos = Admin + Recepción + Médico.

## Tasks

| ID | Task | Specs | Route |
| --- | --- | --- | --- |
| T1 | Backend: `AppointmentStatus` + `PatientLate`/`DoctorLate`/`BeingAttended`, a `SetAppointmentStatus` transition (valid transitions + time-gating + permissions) + endpoint + error mapping | S1-S3, S5 | parent |
| T2 | Frontend: status colors/labels for the new states; colored dot before Time in `DayAgenda` + legend/tooltip | S4 | parent |
| T3 | Frontend: transition controls (start attending, late states, no show, complete) in the booking board and the doctor's My appointments view | S1-S3, S5 | parent |
| T4 | Tests (domain/application/integration + frontend) and verification | S1-S5 | parent |

## Log

- **L1** (verbatim): "si, vamos a necesitar agregar un estado de siendo atendido, para que se pueda saber a quien esta en ese momento atendiendo el médico, tambien, si el horario del turno por ej ya pasó y el medico viene atrasado, tiene que estar ese estado. o si paso la hora del turno y el paciente no se presentó (y el médico lo llamó a su consultorio), tiene que estar en estado de paciente no se presento. Luego que tengamos esto, tenemos que agregar en la agenda al principio (antes del horario) un pequeño círculo con el color correspondiente al estado y tambien agregar una pequeña leyenda donde consideres mejor que indique que significa cada color, o sino que aparezca el nombre del estado al pasar el mouse arriba del circulo o algo asi"
- **L2** (user decisions): estados = los dos + Paciente atrasado; mecánica = mixta; permisos = todos.
- **L3** (T1): `AppointmentStatus` gains `PatientLate`, `DoctorLate`, `BeingAttended` + `IsTerminal()` extension. New `SetAppointmentStatus` use case (Admin/Receptionist any, Professional own only; terminal states can no longer change; `PatientLate`/`DoctorLate`/`NoShow` require `StartDateTime <= now`) + `POST /api/appointments/{id}/status` + `Appointment.NotYetDue` conflict mapping. Overlap scans in `BookAppointment`/`RescheduleAppointment` now treat all non-terminal states as occupying (was `== Confirmed`); `CompleteAppointment`/`CancelAppointment`/`MarkNoShow`/`RescheduleAppointment` guards now reject only terminal states. Backend build clean; Domain 46/46, Application 35/35, Architecture 3/3.
- **L4** (T2/T3): `appointmentStatus.ts` maps the new states (tones + labels + 7 distinct dot colors + legend order + transitions). `DayAgenda` shows a colored dot before the time (with `title` tooltip) and a legend; its Status cell is now a status `<select>` for non-terminal appointments. `SchedulingPage` wires `setAppointmentStatus` and invalidates. `MyAppointmentsPage` gains a "Start" (→ BeingAttended) button. Frontend `tsc -b` clean, 129/129.
- **L5** (T4/close): 4 integration tests (BeingAttended round-trip, late-before-start 409, terminal 409, BeingAttended blocks rebooking) + 1 frontend test (status select POSTs). Full integration suite **172/172** green. Later: seed `8c41307` (Sunday hours + today/last-week/next-week appointments) and dot palette `92e06d0` (Confirmed yellow, PatientLate light orange, DoctorLate violet, BeingAttended green, Completed celeste, NoShow red).
