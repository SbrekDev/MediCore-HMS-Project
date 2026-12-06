using FluentAssertions;
using MediCore.Application.Insurers;
using MediCore.Application.Patients;
using MediCore.Domain.Entities;
using MediCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCore.Application.UnitTests;

public class ListPatientsActiveCoverageTests
{
    private static async Task<AppDbContext> CreateContextAsync(string databaseName)
    {
        var services = new ServiceCollection();
        services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(databaseName));
        var provider = services.BuildServiceProvider();
        var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await context.Database.EnsureCreatedAsync();
        return context;
    }

    private static Patient NewPatient(string documentNumber)
    {
        return new Patient(Guid.NewGuid())
        {
            DocumentType = "DNI",
            DocumentNumber = documentNumber,
            FirstName = "Juan",
            LastName = "Perez",
            BirthDate = new DateTimeOffset(1985, 5, 15, 0, 0, 0, TimeSpan.Zero)
        };
    }

    [Fact]
    public async Task ListPatients_returns_the_active_coverage()
    {
        await using var context = await CreateContextAsync("ListPatientsCoverage");
        var insurer = new Insurer(Guid.NewGuid())
        {
            Name = "Swiss Medical",
            Type = InsurerType.ObraSocial
        };
        var patient = NewPatient("30111222");
        patient.CoverageEntries.Add(new CoverageEntry(Guid.NewGuid())
        {
            PatientId = patient.Id,
            Type = CoverageType.ObraSocial,
            InsurerId = insurer.Id,
            PlanName = "Plan Oro",
            IsActive = true
        });

        context.Insurers.Add(insurer);
        context.Patients.Add(patient);
        await context.SaveChangesAsync();

        var handler = new ListPatients.Handler(context);
        var patients = await handler.HandleAsync(search: "30111222");

        patients.Should().ContainSingle();
        patients.Single().ActiveCoverage.Should().NotBeNull();
        patients.Single().ActiveCoverage!.InsurerId.Should().Be(insurer.Id);
        patients.Single().ActiveCoverage!.InsurerName.Should().Be("Swiss Medical");
        patients.Single().ActiveCoverage!.CoverageType.Should().Be("ObraSocial");
    }

    [Fact]
    public async Task ListPatients_returns_null_active_coverage_when_patient_has_none()
    {
        await using var context = await CreateContextAsync("ListPatientsNoCoverage");
        context.Patients.Add(NewPatient("30111222"));
        await context.SaveChangesAsync();

        var handler = new ListPatients.Handler(context);
        var patients = await handler.HandleAsync(search: "30111222");

        patients.Should().ContainSingle();
        patients.Single().ActiveCoverage.Should().BeNull();
    }
}

public class ListInsurersTests
{
    [Fact]
    public async Task ListInsurers_returns_all_insurers_ordered_by_name()
    {
        var services = new ServiceCollection();
        services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase("ListInsurers"));
        var provider = services.BuildServiceProvider();
        var scope = provider.CreateScope();
        await using var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await context.Database.EnsureCreatedAsync();

        context.Insurers.AddRange(
            new Insurer(Guid.NewGuid()) { Name = "Federación Médica Mutual", Type = InsurerType.ObraSocial },
            new Insurer(Guid.NewGuid()) { Name = "Swiss Medical", Type = InsurerType.ObraSocial });
        await context.SaveChangesAsync();

        var handler = new ListInsurers.Handler(context);
        var insurers = await handler.HandleAsync();

        insurers.Should().HaveCount(2);
        insurers.Should().BeInAscendingOrder(i => i.Name);
        insurers.Should().OnlyContain(i => i.Type == "ObraSocial");
    }
}
