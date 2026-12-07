using MediCore.Domain.Entities;
using MediCore.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCore.Infrastructure.Persistence;

/// <summary>
/// Development-only sample clinic: professionals with their licences and specialties, one agenda
/// per professional with weekly blocks and a few exceptions, patients with coverage, and a day of
/// appointments around today so the scheduling board has something to show the moment it opens.
///
/// Everything is keyed on a natural identifier (licence, document number, agenda owner, slot
/// start) so running the host twice does not duplicate rows. Like <see cref="DemoDataSeeder"/>,
/// this must only ever run from the development branch of the host: the data is invented but the
/// passwords and identifiers are public.
/// </summary>
public static class DemoClinicSeeder
{
    private sealed record ProfessionalSeed(
        string NationalLicense,
        string FirstName,
        string LastName,
        string ProvinceLicense,
        string Province,
        string[] SpecialtyCodes,
        bool WorksSaturday = false);

    private sealed record TechnicianSeed(
        string RegistrationNumber,
        string FirstName,
        string LastName,
        string ServiceName);

    private sealed record CatalogAgendaSeed(
        string Name,
        string Description,
        string[] ServiceNames);

    private sealed record PatientSeed(
        string DocumentNumber,
        string FirstName,
        string LastName,
        DateOnly BirthDate,
        string MobilePhone,
        string Street,
        string StreetNumber,
        string InsurerName,
        string PlanName,
        bool ConsentGiven = true,
        string? ResponsibleDocument = null);

    private sealed record AppointmentSeed(
        string ProfessionalLicense,
        string PatientDocument,
        int DayOffset,
        int Hour,
        int Minute,
        int DurationMinutes,
        AppointmentStatus Status,
        bool IsSobreturno = false);

    private static readonly ProfessionalSeed[] Professionals =
    [
        new("MN 21455", "Hernán Ignacio", "Velasco", "MPD 21455", "Buenos Aires", ["PSYCHOLOGY"]),
        new("MN 28710", "Lucía Belén", "Miranda", "MPD 28710", "Buenos Aires", ["DERMATOLOGY"]),
        new("MN 24402", "Tomás Agustín", "Ferreyra", "MPD 24402", "Buenos Aires", ["GENERAL_MEDICINE", "PEDIATRICS"]),
        new("MN 19873", "Paula Andrea", "Ibarra", "MPD 19873", "Buenos Aires", ["CARDIOLOGY", "ULTRASOUND"]),
        new("MN 30115", "Ignacio Ramón", "Sosa", "MPD 30115", "Buenos Aires", ["OPHTHALMOLOGY"]),
        new("MN 26744", "Celeste Mariana", "Duarte", "MPD 26744", "Buenos Aires", ["NEUROLOGY"], WorksSaturday: true)
    ];

    private static readonly TechnicianSeed[] Technicians =
    [
        new("TEC-1001", "Mariano", "Roldán", "Ecografía"),
        new("TEC-1002", "Florencia", "Aguirre", "Radiología")
    ];

    private static readonly CatalogAgendaSeed[] CatalogAgendas =
    [
        new("Consultas ambulatorias", "Consultas con especialistas de manera ambulatoria", []),
        new("Prequirúrgicos", "Evaluaciones prequirúrgicas", []),
        new("Diagnóstico por imágenes", "Estudios por imágenes (ecografía, radiología, tomografía)", ["Ecografía", "Radiología"])
    ];

    private static readonly PatientSeed[] Patients =
    [
        new("34671208", "Malena", "Arias", new DateOnly(1990, 3, 7), "221 555-0184", "Calle 47", "812", "MediCare Prepaga", "210"),
        new("29384517", "Rodrigo", "Benítez", new DateOnly(1982, 11, 22), "221 555-0190", "Calle 8", "1450", "Sanatorio Los Ceibos Salud", "A1"),
        new("37120544", "Julieta", "Cabrera", new DateOnly(1998, 6, 30), "221 555-0211", "Diagonal 74", "2330", "Sanatorio Los Ceibos Salud", "A2"),
        new("32450871", "Rocío", "Esquivel", new DateOnly(1986, 2, 14), "221 555-0244", "Calle 12", "980", "Federación Médica Mutual", "F3", ConsentGiven: false),
        new("25147903", "Alejandro", "Figueroa", new DateOnly(1976, 9, 3), "221 555-0255", "Calle 50", "410", "MediCare Prepaga", "310"),
        new("41230987", "Abril", "Godoy", new DateOnly(1999, 5, 18), "221 555-0266", "Calle 131", "77", "", "Particular"),
        new("33988512", "Nadia", "Herrera", new DateOnly(1985, 12, 1), "221 555-0277", "Calle 60", "1180", "MediCare Prepaga", "210"),
        new("50871234", "Thiago", "Luna", new DateOnly(2014, 8, 21), "221 555-0288", "Calle 60", "1180", "MediCare Prepaga", "210", ResponsibleDocument: "33988512")
    ];

    /// <summary>
    /// Slots are placed relative to the day the host starts, so the board always has a today.
    /// They stay inside the seeded availability blocks: 10:00–12:00 and 14:00–16:00 on weekdays.
    /// </summary>
    private static readonly AppointmentSeed[] Appointments =
    [
        new("MN 21455", "37120544", 0, 10, 0, 30, AppointmentStatus.Confirmed),
        new("MN 21455", "34671208", 0, 10, 30, 30, AppointmentStatus.Confirmed),
        new("MN 21455", "32450871", 0, 11, 0, 30, AppointmentStatus.Confirmed, IsSobreturno: true),
        new("MN 21455", "50871234", 0, 14, 0, 30, AppointmentStatus.Confirmed),
        new("MN 28710", "29384517", 1, 9, 0, 30, AppointmentStatus.Confirmed),
        new("MN 21455", "41230987", -1, 15, 0, 30, AppointmentStatus.Completed),
        new("MN 21455", "33988512", -1, 16, 0, 30, AppointmentStatus.NoShow)
    ];

    private const int MaxSobreturnosPerDay = 2;

    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await EnsureProfessionalsAsync(context);
        await EnsureAgendasAsync(context);
        await EnsureCatalogAgendasAsync(context);
        await EnsureTechniciansAsync(context);
        await EnsureMembershipsAsync(context);
        await EnsurePatientsAsync(context);
        await EnsureAppointmentsAsync(context);
    }

    private static async Task EnsureProfessionalsAsync(AppDbContext context)
    {
        var specialtiesByCode = await context.Specialties
            .ToDictionaryAsync(s => s.Code, s => s.Id);

        var now = DateTimeOffset.UtcNow;

        foreach (var seed in Professionals)
        {
            var professional = await context.Professionals
                .Include(p => p.Specialties)
                .Include(p => p.ProvincialLicenses)
                .FirstOrDefaultAsync(p => p.NationalLicenseMN == seed.NationalLicense);

            if (professional is null)
            {
                professional = new Professional(Guid.NewGuid())
                {
                    FirstName = seed.FirstName,
                    LastName = seed.LastName,
                    NationalLicenseMN = seed.NationalLicense,
                    CreatedAt = now,
                    CreatedBy = Guid.Empty,
                    ModifiedAt = now,
                    ModifiedBy = Guid.Empty
                };

                context.Professionals.Add(professional);
            }

            // A licence or specialty link missing from an earlier run leaves the professional
            // silently unbookable, so both are repaired rather than assumed.
            if (!professional.ProvincialLicenses.Any(l => l.Number == seed.ProvinceLicense))
            {
                professional.ProvincialLicenses.Add(new ProvincialLicenseMP
                {
                    Id = Guid.NewGuid(),
                    ProfessionalId = professional.Id,
                    Number = seed.ProvinceLicense,
                    Province = seed.Province
                });
            }

            for (var index = 0; index < seed.SpecialtyCodes.Length; index++)
            {
                if (!specialtiesByCode.TryGetValue(seed.SpecialtyCodes[index], out var specialtyId))
                {
                    continue;
                }

                if (professional.Specialties.Any(s => s.SpecialtyId == specialtyId))
                {
                    continue;
                }

                professional.Specialties.Add(new ProfessionalSpecialty
                {
                    ProfessionalId = professional.Id,
                    SpecialtyId = specialtyId,
                    IsPrimary = index == 0
                });
            }

            await context.SaveChangesAsync();
        }
    }

    private static async Task EnsureAgendasAsync(AppDbContext context)
    {
        var now = DateTimeOffset.UtcNow;
        var today = DateOnly.FromDateTime(DateTime.Now);
        var weekdayBlocks = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };

        foreach (var seed in Professionals)
        {
            var professional = await context.Professionals
                .FirstOrDefaultAsync(p => p.NationalLicenseMN == seed.NationalLicense);

            if (professional is null)
            {
                continue;
            }

            var agenda = await context.Agendas
                .Include(a => a.Blocks)
                .FirstOrDefaultAsync(a => a.ProfessionalId == professional.Id);

            if (agenda is null)
            {
                agenda = new Agenda(Guid.NewGuid())
                {
                    ProfessionalId = professional.Id,
                    MaxSobreturnosPerDay = MaxSobreturnosPerDay,
                    CreatedAt = now,
                    CreatedBy = Guid.Empty,
                    ModifiedAt = now,
                    ModifiedBy = Guid.Empty
                };

                context.Agendas.Add(agenda);
                await context.SaveChangesAsync();
            }

            if (agenda.MaxSobreturnosPerDay != MaxSobreturnosPerDay)
            {
                agenda.MaxSobreturnosPerDay = MaxSobreturnosPerDay;
                await context.SaveChangesAsync();
            }

            if (agenda.Blocks.Count == 0)
            {
                // Blocks are added through the DbSet on purpose: appended to the navigation of
                // an already-persisted agenda, EF reads their pre-set Id as an existing row and
                // emits UPDATE instead of INSERT.
                foreach (var day in weekdayBlocks)
                {
                    context.AvailabilityBlocks.Add(Block(agenda.Id, day, new TimeOnly(8, 0), new TimeOnly(12, 0)));
                    context.AvailabilityBlocks.Add(Block(agenda.Id, day, new TimeOnly(14, 0), new TimeOnly(18, 0)));
                }

                if (seed.WorksSaturday)
                {
                    context.AvailabilityBlocks.Add(Block(agenda.Id, DayOfWeek.Saturday, new TimeOnly(9, 0), new TimeOnly(13, 0)));
                }

                await context.SaveChangesAsync();
            }

            // Exceptions are dated in the current year so the calendar in the board shows them
            // regardless of when the demo is started.
            await EnsureExceptionAsync(context, agenda.Id, new DateOnly(today.Year, 12, 24), null, null, "Feriado");
            await EnsureExceptionAsync(context, agenda.Id, new DateOnly(today.Year, 12, 25), null, null, "Feriado");
            await EnsureExceptionAsync(context, agenda.Id, new DateOnly(today.Year, 12, 7), new TimeOnly(8, 0), new TimeOnly(12, 0), "Capacitación");
        }
    }

    private static async Task EnsureCatalogAgendasAsync(AppDbContext context)
    {
        var now = DateTimeOffset.UtcNow;
        var weekdayBlocks = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };

        foreach (var seed in CatalogAgendas)
        {
            var agenda = await context.Agendas
                .Include(a => a.Blocks)
                .FirstOrDefaultAsync(a => a.ProfessionalId == null && a.Name == seed.Name);

            if (agenda is null)
            {
                agenda = new Agenda(Guid.NewGuid())
                {
                    Name = seed.Name,
                    Description = seed.Description,
                    ProfessionalId = null,
                    MaxSobreturnosPerDay = MaxSobreturnosPerDay,
                    CreatedAt = now,
                    CreatedBy = Guid.Empty,
                    ModifiedAt = now,
                    ModifiedBy = Guid.Empty
                };

                context.Agendas.Add(agenda);
                await context.SaveChangesAsync();
            }

            if (agenda.Blocks.Count == 0)
            {
                foreach (var day in weekdayBlocks)
                {
                    context.AvailabilityBlocks.Add(Block(agenda.Id, day, new TimeOnly(8, 0), new TimeOnly(12, 0)));
                    context.AvailabilityBlocks.Add(Block(agenda.Id, day, new TimeOnly(14, 0), new TimeOnly(18, 0)));
                }

                await context.SaveChangesAsync();
            }

            foreach (var serviceName in seed.ServiceNames)
            {
                var exists = await context.Services
                    .AnyAsync(s => s.AgendaId == agenda.Id && s.Name == serviceName);

                if (exists)
                {
                    continue;
                }

                context.Services.Add(new Service(Guid.NewGuid())
                {
                    AgendaId = agenda.Id,
                    Name = serviceName,
                    ResourceName = null,
                    DefaultDurationMinutes = 30,
                    IsActive = true,
                    CreatedAt = now,
                    CreatedBy = Guid.Empty,
                    ModifiedAt = now,
                    ModifiedBy = Guid.Empty
                });
            }

            await context.SaveChangesAsync();
        }
    }

    private static async Task EnsureTechniciansAsync(AppDbContext context)
    {
        var now = DateTimeOffset.UtcNow;

        foreach (var seed in Technicians)
        {
            var technician = await context.Technicians
                .FirstOrDefaultAsync(t => t.RegistrationNumber == seed.RegistrationNumber);

            if (technician is not null)
            {
                continue;
            }

            context.Technicians.Add(new Technician(Guid.NewGuid())
            {
                RegistrationNumber = seed.RegistrationNumber,
                FirstName = seed.FirstName,
                LastName = seed.LastName,
                IsActive = true,
                CreatedAt = now,
                CreatedBy = Guid.Empty,
                ModifiedAt = now,
                ModifiedBy = Guid.Empty
            });
        }

        await context.SaveChangesAsync();
    }

    private static async Task EnsureMembershipsAsync(AppDbContext context)
    {
        var now = DateTimeOffset.UtcNow;

        var consultasAgenda = await context.Agendas
            .FirstOrDefaultAsync(a => a.ProfessionalId == null && a.Name == "Consultas ambulatorias");
        var imagingAgenda = await context.Agendas
            .FirstOrDefaultAsync(a => a.ProfessionalId == null && a.Name == "Diagnóstico por imágenes");

        if (consultasAgenda is null || imagingAgenda is null)
        {
            return;
        }

        var serviceByName = await context.Services
            .Where(s => s.AgendaId == imagingAgenda.Id)
            .ToDictionaryAsync(s => s.Name, s => s.Id);

        // Every demo doctor can be booked in the ambulatory consultations agenda.
        foreach (var seed in Professionals)
        {
            var professional = await context.Professionals
                .FirstOrDefaultAsync(p => p.NationalLicenseMN == seed.NationalLicense);

            if (professional is null)
            {
                continue;
            }

            var exists = await context.AgendaProfessionals
                .AnyAsync(m => m.AgendaId == consultasAgenda.Id && m.ProfessionalId == professional.Id && m.ServiceId == null);

            if (!exists)
            {
                context.AgendaProfessionals.Add(new AgendaProfessional(Guid.NewGuid())
                {
                    AgendaId = consultasAgenda.Id,
                    ProfessionalId = professional.Id,
                    ServiceId = null,
                    CreatedAt = now,
                    CreatedBy = Guid.Empty,
                    ModifiedAt = now,
                    ModifiedBy = Guid.Empty
                });
            }
        }

        // The cardiologist also performs ultrasound studies in the imaging agenda.
        var cardiologist = await context.Professionals
            .FirstOrDefaultAsync(p => p.NationalLicenseMN == "MN 19873");

        if (cardiologist is not null && serviceByName.TryGetValue("Ecografía", out var ultrasoundServiceId))
        {
            var exists = await context.AgendaProfessionals
                .AnyAsync(m => m.AgendaId == imagingAgenda.Id && m.ProfessionalId == cardiologist.Id && m.ServiceId == ultrasoundServiceId);

            if (!exists)
            {
                context.AgendaProfessionals.Add(new AgendaProfessional(Guid.NewGuid())
                {
                    AgendaId = imagingAgenda.Id,
                    ProfessionalId = cardiologist.Id,
                    ServiceId = ultrasoundServiceId,
                    CreatedAt = now,
                    CreatedBy = Guid.Empty,
                    ModifiedAt = now,
                    ModifiedBy = Guid.Empty
                });
            }
        }

        // Technicians are booked in the imaging agenda scoped to their study service.
        foreach (var seed in Technicians)
        {
            var technician = await context.Technicians
                .FirstOrDefaultAsync(t => t.RegistrationNumber == seed.RegistrationNumber);

            if (technician is null || !serviceByName.TryGetValue(seed.ServiceName, out var serviceId))
            {
                continue;
            }

            var exists = await context.AgendaTechnicians
                .AnyAsync(m => m.AgendaId == imagingAgenda.Id && m.TechnicianId == technician.Id && m.ServiceId == serviceId);

            if (!exists)
            {
                context.AgendaTechnicians.Add(new AgendaTechnician(Guid.NewGuid())
                {
                    AgendaId = imagingAgenda.Id,
                    TechnicianId = technician.Id,
                    ServiceId = serviceId,
                    CreatedAt = now,
                    CreatedBy = Guid.Empty,
                    ModifiedAt = now,
                    ModifiedBy = Guid.Empty
                });
            }
        }

        await context.SaveChangesAsync();
    }

    private static AvailabilityBlock Block(Guid agendaId, DayOfWeek day, TimeOnly start, TimeOnly end)
    {
        return new AvailabilityBlock
        {
            Id = Guid.NewGuid(),
            AgendaId = agendaId,
            DayOfWeek = day,
            Start = start,
            End = end
        };
    }

    private static async Task EnsureExceptionAsync(
        AppDbContext context,
        Guid agendaId,
        DateOnly date,
        TimeOnly? start,
        TimeOnly? end,
        string reason)
    {
        var exists = await context.AgendaExceptions
            .AnyAsync(e => e.AgendaId == agendaId && e.Date == date && e.Start == start && e.End == end);

        if (exists)
        {
            return;
        }

        context.AgendaExceptions.Add(new AgendaException
        {
            Id = Guid.NewGuid(),
            AgendaId = agendaId,
            Date = date,
            Start = start,
            End = end,
            Reason = reason
        });

        await context.SaveChangesAsync();
    }

    private static async Task EnsurePatientsAsync(AppDbContext context)
    {
        var insurersByName = await context.Insurers.ToDictionaryAsync(i => i.Name, i => i.Id);
        var now = DateTimeOffset.UtcNow;

        foreach (var seed in Patients)
        {
            var patient = await context.Patients
                .Include(p => p.CoverageEntries)
                .FirstOrDefaultAsync(p => p.DocumentNumber == seed.DocumentNumber);

            if (patient is null)
            {
                patient = new Patient(Guid.NewGuid())
                {
                    DocumentType = "DNI",
                    DocumentNumber = seed.DocumentNumber,
                    FirstName = seed.FirstName,
                    LastName = seed.LastName,
                    BirthDate = new DateTimeOffset(
                        seed.BirthDate.ToDateTime(new TimeOnly(0, 0)),
                        TimeSpan.FromHours(-3)),
                    Contact = new Contact
                    {
                        MobilePhone = seed.MobilePhone,
                        Email = $"{seed.FirstName.Split(' ')[0].ToLowerInvariant()}.{seed.LastName.Split(' ')[0].ToLowerInvariant()}@mail.com"
                    },
                    Address = new Address
                    {
                        Street = seed.Street,
                        Number = seed.StreetNumber,
                        City = "La Plata",
                        Province = "Buenos Aires",
                        PostalCode = "1900"
                    },
                    ConsentStatus = seed.ConsentGiven ? ConsentStatus.Given : ConsentStatus.Pending,
                    ConsentGivenAt = seed.ConsentGiven ? now : null,
                    CreatedAt = now,
                    CreatedBy = Guid.Empty,
                    ModifiedAt = now,
                    ModifiedBy = Guid.Empty
                };

                context.Patients.Add(patient);
            }

            if (patient.CoverageEntries.Count == 0)
            {
                context.CoverageEntries.Add(new CoverageEntry(Guid.NewGuid())
                {
                    PatientId = patient.Id,
                    Type = seed.InsurerName.Length == 0 ? CoverageType.Particular : CoverageType.Prepaga,
                    InsurerId = insurersByName.TryGetValue(seed.InsurerName, out var insurerId) ? insurerId : null,
                    PlanName = seed.PlanName,
                    AffiliateNumber = seed.InsurerName.Length == 0 ? null : $"AF-{seed.DocumentNumber}",
                    IsActive = true,
                    CreatedAt = now,
                    CreatedBy = Guid.Empty,
                    ModifiedAt = now,
                    ModifiedBy = Guid.Empty
                });
            }

            await context.SaveChangesAsync();
        }

        // The responsible link needs the other patient to exist first, so it is a second pass.
        foreach (var seed in Patients.Where(s => s.ResponsibleDocument is not null))
        {
            var minor = await context.Patients.FirstOrDefaultAsync(p => p.DocumentNumber == seed.DocumentNumber);
            var responsible = await context.Patients.FirstOrDefaultAsync(p => p.DocumentNumber == seed.ResponsibleDocument);

            if (minor is null || responsible is null || minor.ResponsiblePatientId == responsible.Id)
            {
                continue;
            }

            minor.ResponsiblePatientId = responsible.Id;
            await context.SaveChangesAsync();
        }
    }

    private static async Task EnsureAppointmentsAsync(AppDbContext context)
    {
        var demoDocuments = Patients.Select(p => p.DocumentNumber).ToArray();

        var demoPatientIds = await context.Patients
            .Where(p => demoDocuments.Contains(p.DocumentNumber))
            .Select(p => p.Id)
            .ToListAsync();

        // A demo appointment set is seeded once. Re-running the host must not stack another copy
        // of the same day on top of whatever the demo user already did.
        if (await context.Appointments.AnyAsync(a => demoPatientIds.Contains(a.PatientId)))
        {
            return;
        }

        var patientsByDocument = await context.Patients
            .Where(p => demoDocuments.Contains(p.DocumentNumber))
            .ToDictionaryAsync(p => p.DocumentNumber, p => p.Id);

        var professionalsByLicense = await context.Professionals
            .Where(p => Professionals.Select(s => s.NationalLicense).Contains(p.NationalLicenseMN))
            .Include(p => p.Specialties)
            .ToDictionaryAsync(p => p.NationalLicenseMN, p => p);

        var specialtyDurations = await context.Specialties
            .ToDictionaryAsync(s => s.Id, s => s.DefaultDurationMinutes);

        var agendaByProfessional = await context.Agendas
            .Where(a => a.ProfessionalId != null)
            .ToDictionaryAsync(a => a.ProfessionalId!.Value, a => a.Id);

        var today = DateTime.Today;
        var offset = DateTimeOffset.Now.Offset;

        foreach (var seed in Appointments)
        {
            if (!patientsByDocument.TryGetValue(seed.PatientDocument, out var patientId))
            {
                continue;
            }

            if (!professionalsByLicense.TryGetValue(seed.ProfessionalLicense, out var professional))
            {
                continue;
            }

            var link = professional.Specialties.FirstOrDefault(s => s.IsPrimary)
                ?? professional.Specialties.FirstOrDefault();

            if (link is null)
            {
                continue;
            }

            if (!agendaByProfessional.TryGetValue(professional.Id, out var agendaId))
            {
                continue;
            }

            var start = new DateTimeOffset(
                today.AddDays(seed.DayOffset).AddHours(seed.Hour).AddMinutes(seed.Minute),
                offset);

            var exists = await context.Appointments
                .AnyAsync(a => a.ProfessionalId == professional.Id && a.StartDateTime == start);

            if (exists)
            {
                continue;
            }

            context.Appointments.Add(new Appointment(Guid.NewGuid())
            {
                PatientId = patientId,
                AgendaId = agendaId,
                ServiceId = null,
                ProfessionalId = professional.Id,
                TechnicianId = null,
                SpecialtyId = link.SpecialtyId,
                StartDateTime = start,
                DurationMinutes = seed.DurationMinutes > 0
                    ? seed.DurationMinutes
                    : link.GetDurationMinutes(specialtyDurations.GetValueOrDefault(link.SpecialtyId, 30)),
                Status = seed.Status,
                IsSobreturno = seed.IsSobreturno,
                IsLateCancellation = false
            });
        }

        await context.SaveChangesAsync();

        // Keep the no-show counter consistent with the seeded history, so the patient file does
        // not claim a clean record for someone who already missed an appointment.
        var noShowPatients = Appointments
            .Where(a => a.Status == AppointmentStatus.NoShow)
            .Select(a => a.PatientDocument)
            .ToArray();

        foreach (var document in noShowPatients)
        {
            var patient = await context.Patients.FirstOrDefaultAsync(p => p.DocumentNumber == document);

            if (patient is null || patient.NoShowCount > 0)
            {
                continue;
            }

            patient.NoShowCount = 1;
            await context.SaveChangesAsync();
        }
    }
}
