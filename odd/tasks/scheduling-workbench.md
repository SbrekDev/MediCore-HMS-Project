# scheduling-workbench — front-desk scheduling board

Front-desk / call-centre scheduling screen for MedCore HMS, modelled on the one-screen layout of the legacy VBS-HMS still used by sanatorio staff. Design source: `design/call-center-scheduling/` (boards 01, 04, 05).

## Specs

Quoted verbatim from the user:

- **S1** (sidebar width): "podriamos achicar el sidebar que tenemos (menos ancho) y que uno de los items del sidebar redireccione a una agenda con esta estructura, no es necesario sacar el dashborard ni las demas funciones." — questionnaire answer for the width: "72 px de rail permanente".
- **S2** (structure): the screen keeps board `01-espejo-legado.html`: left column is specialty → professionals → month calendar → agenda exceptions; right column is patient search then the professional's day agenda, with the action bar underneath.
- **S3** (no invented data): "trata de poner lo que tengamos disponible en el backend, no info extra hardcoded, de ultima vamos avanzando y haciendo features completas en conjunto con el backend mas adelante".
- **S4** (patient actions): "faltaría completar un poco mas la parte del paciente, un boton por ejemplo para crear paciente nuevo, para entrar a la info del paciente (ver sus turnos agendados, su info, ultimas atenciones, etc) en un modal."
- **S5** (new patient is a dialog): "que abra un modal".
- **S6** (one select, not two): "¿por que hay 2 seleccionables (turnera y practica)?" — there is no Turnera or Practica entity in the domain; only `Specialty` (with `DefaultDurationMinutes`) and `Professional`. The screen therefore has exactly one specialty selector.
- **S7** (authorisation): "esta perfecto como base inicial, hacelo".

Decision D1 (parent, 2026-11-10): UI copy stays in English, matching the existing shell and tests ("Today", "Booking", "Sign out"), and statuses reuse `frontend/src/components/appointmentStatus.ts` unchanged so the three existing screens keep one vocabulary. A full Spanish pass is a separate follow-up, not part of this feature.

## Tasks

| ID | Specs | Route | Unit |
| --- | --- | --- | --- |
| T1 | S1 | worker | Permanent 72px rail with tooltips and active marker; nav "Booking" → "Scheduling"; nothing else removed |
| T2 | S2, S3, S6 | worker | Scheduling board at `/booking`: specialty, professionals, calendar, exceptions, patient search, day agenda, action bar |
| T3 | S4, S5 | worker | Patient file dialog and new-patient dialog, wired to the board |
| T4 | S2-S6 | parent | Remove the retired vertical booking form and its exclusive tests; add screen tests |

## Log

L1 (verbatim): "observa esta imagen [Image#2]. ese es el hms que tengo de ejemplo que se usa actualmente en un sanatorio, es el que utilizan por ejemplo los agentes que reservan los turnos (tipo call center por ejemplo) o lo que utilizan en las secretarías, como verás es una sola pantalla dividida en diversas secciones, del lado izquierdo tenemos arriba un espacio para seleccionar los diversos tipos de turnera (turnos de consulta, estudios, etc), debajo hay una seccion donde aparecen los profesionales de dicha turnera que se pueden seleccionar y buscar, debajo aparece un calendario con las fechas disponibles y debajo aparecen las observaciones especificas que solicita el profesional a tener en cuenta antes de agendar. Del otro lado, a la derecha arriba está el sector de búsqueda de paciente y debajo está la agenda del profesional en el día seleccionado. como veras es un sistema re viejo. pero podríamos armar una interfaz similar en cuanto a la estructura pero manteniendo el diseño de nuestro proyecto? podriamos achicar el sidebar que tenemos (menos ancho) y que uno de los items del sidebar redireccione a una agenda con esta estructura, no es necesario sacar el dashborard ni las demas funciones. pero recalco que se necesitaría algo así para el personal que agenda los turnos"

L2: questionnaire answers — sync design system first; the screen replaces `/booking`; sidebar becomes a permanent 72px icon rail.

L3: feedback that board 01 needs the patient area completed (new patient + file modal) and the Turnera/Practica question.

L4 (verbatim): "que abra un modal, con respecto a lo demas, trata de poner lo que tengamos disponible en el backend, no info extra hardcoded, de ultima vamos avanzando y haciendo features completas en conjunto con el backend mas adelante"

L5: API audit performed (see `design/call-center-scheduling/design.json` brief). Removed from the design because the API cannot supply them: plan/coverage, account number, medical-record number, "internal patient", convenio per appointment, agenda prose observations, per-professional specialty name. Availability returns windows, not slots; slots are derived in the client from windows plus the day's appointments.

L6 (verbatim): "esta perfecto como base inicial, hacelo" — implementation authorised on branch `feat/scheduling-workbench`.
