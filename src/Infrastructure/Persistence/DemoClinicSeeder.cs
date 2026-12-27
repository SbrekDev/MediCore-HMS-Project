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
        string[] SpecialtyCodes);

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
        new("MN 26744", "Celeste Mariana", "Duarte", "MPD 26744", "Buenos Aires", ["NEUROLOGY"])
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
    /// Slots are placed relative to the day the host starts, so the board always has a today,
    /// a last week and a next week. Sunday blocks are seeded too, so today has availability
    /// when the host starts on a Sunday.
    /// </summary>
    private static readonly AppointmentSeed[] Appointments =
    [
        // Today — a mix of waiting-room states to exercise the status indicator.
        new("MN 21455", "34671208", 0, 9, 0, 30, AppointmentStatus.BeingAttended),
        new("MN 21455", "29384517", 0, 9, 30, 30, AppointmentStatus.DoctorLate),
        new("MN 21455", "37120544", 0, 10, 0, 30, AppointmentStatus.Confirmed),
        new("MN 28710", "32450871", 0, 10, 0, 30, AppointmentStatus.PatientLate),
        new("MN 28710", "25147903", 0, 10, 30, 30, AppointmentStatus.Confirmed),
        new("MN 24402", "41230987", 0, 11, 0, 30, AppointmentStatus.Confirmed),
        new("MN 19873", "33988512", 0, 11, 0, 30, AppointmentStatus.Confirmed, IsSobreturno: true),
        new("MN 30115", "50871234", 0, 11, 30, 30, AppointmentStatus.Confirmed),
        new("MN 26744", "34671208", 0, 14, 0, 30, AppointmentStatus.Completed),
        new("MN 26744", "29384517", 0, 14, 30, 30, AppointmentStatus.NoShow),
        new("MN 21455", "37120544", 0, 15, 0, 30, AppointmentStatus.Confirmed),
        // Last week — completed / no-show history.
        new("MN 21455", "34671208", -1, 15, 0, 30, AppointmentStatus.Completed),
        new("MN 28710", "29384517", -2, 9, 0, 30, AppointmentStatus.Completed),
        new("MN 24402", "32450871", -3, 10, 0, 30, AppointmentStatus.NoShow),
        new("MN 19873", "25147903", -4, 11, 0, 30, AppointmentStatus.Completed),
        new("MN 30115", "41230987", -5, 9, 0, 30, AppointmentStatus.Completed),
        new("MN 26744", "33988512", -6, 14, 0, 30, AppointmentStatus.Completed),
        new("MN 21455", "50871234", -7, 10, 0, 30, AppointmentStatus.Completed),
        // Next week — upcoming confirmed.
        new("MN 21455", "34671208", 1, 10, 0, 30, AppointmentStatus.Confirmed),
        new("MN 28710", "29384517", 2, 10, 0, 30, AppointmentStatus.Confirmed),
        new("MN 24402", "32450871", 3, 10, 0, 30, AppointmentStatus.Confirmed),
        new("MN 19873", "25147903", 4, 10, 0, 30, AppointmentStatus.Confirmed),
        new("MN 30115", "41230987", 5, 10, 0, 30, AppointmentStatus.Confirmed),
        new("MN 26744", "33988512", 6, 10, 0, 30, AppointmentStatus.Confirmed),
        new("MN 21455", "50871234", 7, 10, 0, 30, AppointmentStatus.Confirmed)
    ];

    private const int MaxSobreturnosPerDay = 2;

    private static readonly DayOfWeek[] Weekdays =
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Sunday];

    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await EnsureProfessionalsAsync(context);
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

    private static async Task EnsureCatalogAgendasAsync(AppDbContext context)
    {
        var now = DateTimeOffset.UtcNow;

        foreach (var seed in CatalogAgendas)
        {
            var agenda = await context.Agendas
                .FirstOrDefaultAsync(a => a.Name == seed.Name);

            if (agenda is null)
            {
                agenda = new Agenda(Guid.NewGuid())
                {
                    Name = seed.Name,
                    Description = seed.Description,
                    MaxSobreturnosPerDay = MaxSobreturnosPerDay,
                    CreatedAt = now,
                    CreatedBy = Guid.Empty,
                    ModifiedAt = now,
                    ModifiedBy = Guid.Empty
                };

                context.Agendas.Add(agenda);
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
            .FirstOrDefaultAsync(a => a.Name == "Consultas ambulatorias");
        var imagingAgenda = await context.Agendas
            .FirstOrDefaultAsync(a => a.Name == "Diagnóstico por imágenes");

        if (consultasAgenda is null || imagingAgenda is null)
        {
            return;
        }

        var serviceByName = await context.Services
            .Where(s => s.AgendaId == imagingAgenda.Id)
            .ToDictionaryAsync(s => s.Name, s => s.Id);

        // Every demo doctor can be booked in the ambulatory consultations agenda, with their own hours.
        foreach (var seed in Professionals)
        {
            var professional = await context.Professionals
                .FirstOrDefaultAsync(p => p.NationalLicenseMN == seed.NationalLicense);

            if (professional is null)
            {
                continue;
            }

            var membership = await context.AgendaProfessionals
                .FirstOrDefaultAsync(m => m.AgendaId == consultasAgenda.Id && m.ProfessionalId == professional.Id && m.ServiceId == null);

            if (membership is null)
            {
                membership = new AgendaProfessional(Guid.NewGuid())
                {
                    AgendaId = consultasAgenda.Id,
                    ProfessionalId = professional.Id,
                    ServiceId = null,
                    CreatedAt = now,
                    CreatedBy = Guid.Empty,
                    ModifiedAt = now,
                    ModifiedBy = Guid.Empty
                };
                context.AgendaProfessionals.Add(membership);
                await context.SaveChangesAsync();
            }

            if (!await context.AgendaProfessionalBlocks.AnyAsync(b => b.AgendaProfessionalId == membership.Id))
            {
                AddProfessionalWeekdayBlocks(context, membership.Id);
                await context.SaveChangesAsync();
            }
        }

        // The cardiologist also performs ultrasound studies in the imaging agenda.
        var cardiologist = await context.Professionals
            .FirstOrDefaultAsync(p => p.NationalLicenseMN == "MN 19873");

        if (cardiologist is not null && serviceByName.TryGetValue("Ecografía", out var ultrasoundServiceId))
        {
            var membership = await context.AgendaProfessionals
                .FirstOrDefaultAsync(m => m.AgendaId == imagingAgenda.Id && m.ProfessionalId == cardiologist.Id && m.ServiceId == ultrasoundServiceId);

            if (membership is null)
            {
                membership = new AgendaProfessional(Guid.NewGuid())
                {
                    AgendaId = imagingAgenda.Id,
                    ProfessionalId = cardiologist.Id,
                    ServiceId = ultrasoundServiceId,
                    CreatedAt = now,
                    CreatedBy = Guid.Empty,
                    ModifiedAt = now,
                    ModifiedBy = Guid.Empty
                };
                context.AgendaProfessionals.Add(membership);
                await context.SaveChangesAsync();
            }

            if (!await context.AgendaProfessionalBlocks.AnyAsync(b => b.AgendaProfessionalId == membership.Id))
            {
                AddProfessionalWeekdayBlocks(context, membership.Id);
                await context.SaveChangesAsync();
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

            var membership = await context.AgendaTechnicians
                .FirstOrDefaultAsync(m => m.AgendaId == imagingAgenda.Id && m.TechnicianId == technician.Id && m.ServiceId == serviceId);

            if (membership is null)
            {
                membership = new AgendaTechnician(Guid.NewGuid())
                {
                    AgendaId = imagingAgenda.Id,
                    TechnicianId = technician.Id,
                    ServiceId = serviceId,
                    CreatedAt = now,
                    CreatedBy = Guid.Empty,
                    ModifiedAt = now,
                    ModifiedBy = Guid.Empty
                };
                context.AgendaTechnicians.Add(membership);
                await context.SaveChangesAsync();
            }

            if (!await context.AgendaTechnicianBlocks.AnyAsync(b => b.AgendaTechnicianId == membership.Id))
            {
                AddTechnicianWeekdayBlocks(context, membership.Id);
                await context.SaveChangesAsync();
            }
        }

        await context.SaveChangesAsync();
    }

    private static void AddProfessionalWeekdayBlocks(AppDbContext context, Guid membershipId)
    {
        foreach (var day in Weekdays)
        {
            context.AgendaProfessionalBlocks.Add(ProfessionalBlock(membershipId, day, new TimeOnly(8, 0), new TimeOnly(12, 0)));
            context.AgendaProfessionalBlocks.Add(ProfessionalBlock(membershipId, day, new TimeOnly(14, 0), new TimeOnly(18, 0)));
        }
    }

    private static void AddTechnicianWeekdayBlocks(AppDbContext context, Guid membershipId)
    {
        foreach (var day in Weekdays)
        {
            context.AgendaTechnicianBlocks.Add(TechnicianBlock(membershipId, day, new TimeOnly(8, 0), new TimeOnly(12, 0)));
            context.AgendaTechnicianBlocks.Add(TechnicianBlock(membershipId, day, new TimeOnly(14, 0), new TimeOnly(18, 0)));
        }
    }

    private static AgendaProfessionalBlock ProfessionalBlock(Guid membershipId, DayOfWeek day, TimeOnly start, TimeOnly end)
    {
        return new AgendaProfessionalBlock
        {
            Id = Guid.NewGuid(),
            AgendaProfessionalId = membershipId,
            DayOfWeek = day,
            Start = start,
            End = end
        };
    }

    private static AgendaTechnicianBlock TechnicianBlock(Guid membershipId, DayOfWeek day, TimeOnly start, TimeOnly end)
    {
        return new AgendaTechnicianBlock
        {
            Id = Guid.NewGuid(),
            AgendaTechnicianId = membershipId,
            DayOfWeek = day,
            Start = start,
            End = end
        };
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

        var consultationsAgenda = await context.Agendas
            .FirstOrDefaultAsync(a => a.Name == "Consultas ambulatorias");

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

            if (consultationsAgenda is null)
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
                AgendaId = consultationsAgenda.Id,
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
