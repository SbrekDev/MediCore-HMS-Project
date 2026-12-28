using FluentAssertions;
using MediCore.Api.IntegrationTests.Infrastructure;
using MediCore.Domain.Entities;
using MediCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCore.Api.IntegrationTests;

/// <summary>
/// Clinical studies are medical records: a study can never point at a patient that does not
/// exist, and deleting a study removes its files while a patient with studies cannot be
/// silently deleted out from under them. These tests pin the database-level guarantees.
/// </summary>
public class StudySchemaTests : IntegrationTestBase
{
    [Fact]
    public async Task A_study_cannot_reference_an_unknown_patient()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for the study schema tests");

        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        context.Studies.Add(NewStudy(patientId: Guid.NewGuid()));

        var insert = async () => await context.SaveChangesAsync();

        await insert.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task A_study_file_cannot_reference_an_unknown_study()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for the study schema tests");

        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        context.StudyFiles.Add(NewFile(studyId: Guid.NewGuid()));

        var insert = async () => await context.SaveChangesAsync();

        await insert.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Deleting_a_study_cascades_to_its_files()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for the study schema tests");

        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var patient = NewPatient();
        context.Patients.Add(patient);

        var study = NewStudy(patientId: patient.Id);
        context.Studies.Add(study);

        var file = NewFile(studyId: study.Id);
        context.StudyFiles.Add(file);

        await context.SaveChangesAsync();

        context.Remove(study);
        await context.SaveChangesAsync();

        (await context.StudyFiles.CountAsync()).Should().Be(0);
        (await context.Patients.AnyAsync(p => p.Id == patient.Id)).Should().BeTrue();
    }

    private static Patient NewPatient()
    {
        var now = DateTimeOffset.UtcNow;
        return new Patient(Guid.NewGuid())
        {
            DocumentType = "DNI",
            DocumentNumber = "STUDY-SCHEMA-001",
            FirstName = "Esquema",
            LastName = "Estudio",
            BirthDate = new DateTimeOffset(1990, 1, 1, 0, 0, 0, TimeSpan.Zero),
            Contact = new Contact { MobilePhone = "+54 9 11 0000-0000" },
            Address = new Address { Street = "Calle", Number = "1", City = "Ciudad", Province = "Provincia", PostalCode = "1000" },
            CreatedAt = now,
            CreatedBy = Guid.Empty,
            ModifiedAt = now,
            ModifiedBy = Guid.Empty
        };
    }

    private static Study NewStudy(Guid patientId)
    {
        var now = DateTimeOffset.UtcNow;
        return new Study(Guid.NewGuid())
        {
            PatientId = patientId,
            Title = "Radiografía de tórax",
            StudyDate = now,
            CreatedAt = now,
            CreatedBy = Guid.Empty,
            ModifiedAt = now,
            ModifiedBy = Guid.Empty
        };
    }

    private static StudyFile NewFile(Guid studyId)
    {
        var now = DateTimeOffset.UtcNow;
        return new StudyFile(Guid.NewGuid())
        {
            StudyId = studyId,
            FileName = "torax.pdf",
            ContentType = "application/pdf",
            SizeBytes = 1024,
            StoragePath = $"studies/{studyId}/torax.pdf",
            CreatedAt = now,
            CreatedBy = Guid.Empty,
            ModifiedAt = now,
            ModifiedBy = Guid.Empty
        };
    }
}
