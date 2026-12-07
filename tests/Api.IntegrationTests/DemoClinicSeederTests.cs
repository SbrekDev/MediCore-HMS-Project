using FluentAssertions;
using MediCore.Api.IntegrationTests.Infrastructure;
using MediCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCore.Api.IntegrationTests;

/// <summary>
/// Pins the demo catalog: the named agendas, their study services, the demo technicians and the
/// doctor/technician memberships that make the catalog bookable, plus idempotency on re-run.
/// </summary>
public class DemoClinicSeederTests : IntegrationTestBase
{
    [Fact]
    public async Task Demo_clinic_seed_creates_catalog_agendas_services_technicians_and_memberships()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for the demo clinic seed tests");

        await DemoClinicSeeder.SeedAsync(Factory.Services);

        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var catalogAgendaNames = await context.Agendas
            .Where(a => a.ProfessionalId == null)
            .Select(a => a.Name)
            .ToListAsync();

        catalogAgendaNames.Should().Contain(["Consultas ambulatorias", "Prequirúrgicos", "Diagnóstico por imágenes"]);

        var imagingAgenda = await context.Agendas
            .SingleAsync(a => a.ProfessionalId == null && a.Name == "Diagnóstico por imágenes");

        var imagingServiceNames = await context.Services
            .Where(s => s.AgendaId == imagingAgenda.Id)
            .Select(s => s.Name)
            .ToListAsync();

        imagingServiceNames.Should().Contain(["Ecografía", "Radiología"]);

        (await context.Technicians.CountAsync()).Should().Be(2);

        var consultasAgendaId = (await context.Agendas
            .SingleAsync(a => a.ProfessionalId == null && a.Name == "Consultas ambulatorias")).Id;

        (await context.AgendaProfessionals
            .CountAsync(m => m.AgendaId == consultasAgendaId && m.ServiceId == null))
            .Should().Be(6);

        (await context.AgendaProfessionals
            .CountAsync(m => m.AgendaId == imagingAgenda.Id && m.ServiceId != null))
            .Should().Be(1);

        (await context.AgendaTechnicians
            .CountAsync(m => m.AgendaId == imagingAgenda.Id && m.ServiceId != null))
            .Should().Be(2);
    }

    [Fact]
    public async Task Demo_clinic_seed_is_idempotent()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for the demo clinic seed tests");

        await DemoClinicSeeder.SeedAsync(Factory.Services);
        await DemoClinicSeeder.SeedAsync(Factory.Services);

        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        (await context.Agendas.CountAsync(a => a.ProfessionalId == null)).Should().Be(3);
        (await context.Technicians.CountAsync()).Should().Be(2);
        (await context.AgendaProfessionals.CountAsync()).Should().Be(7);
        (await context.AgendaTechnicians.CountAsync()).Should().Be(2);
    }
}
