using FluentAssertions;
using MediCore.Api.IntegrationTests.Infrastructure;
using MediCore.Domain.Entities;
using MediCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCore.Api.IntegrationTests;

public class AgendaMembershipSchemaTests : IntegrationTestBase
{
    [Fact]
    public async Task Catalog_agenda_persists_doctor_and_technician_service_memberships()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for agenda membership schema tests");

        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var agenda = new Agenda(Guid.NewGuid()) { Name = "Diagnóstico por imágenes" };
        var service = new Service(Guid.NewGuid())
        {
            AgendaId = agenda.Id,
            Name = "Ecografía",
            DefaultDurationMinutes = 20
        };
        var professional = new Professional(Guid.NewGuid())
        {
            FirstName = "Ana",
            LastName = "Perez",
            NationalLicenseMN = "MN-MEMBERSHIP-001"
        };
        var technician = new Technician(Guid.NewGuid())
        {
            FirstName = "Marta",
            LastName = "Suarez",
            RegistrationNumber = "TEC-MEMBERSHIP-001"
        };

        context.Agendas.Add(agenda);
        context.Services.Add(service);
        context.Professionals.Add(professional);
        context.Technicians.Add(technician);
        context.AgendaProfessionals.Add(new AgendaProfessional(Guid.NewGuid())
        {
            AgendaId = agenda.Id,
            ProfessionalId = professional.Id,
            ServiceId = service.Id
        });
        context.AgendaTechnicians.Add(new AgendaTechnician(Guid.NewGuid())
        {
            AgendaId = agenda.Id,
            TechnicianId = technician.Id,
            ServiceId = service.Id
        });
        await context.SaveChangesAsync();

        (await context.AgendaProfessionals.CountAsync()).Should().Be(1);
        (await context.AgendaTechnicians.CountAsync()).Should().Be(1);
        var doctorMembership = await context.AgendaProfessionals.SingleAsync();
        var technicianMembership = await context.AgendaTechnicians.SingleAsync();
        doctorMembership.ServiceId.Should().Be(service.Id);
        technicianMembership.ServiceId.Should().Be(service.Id);
    }

    [Fact]
    public async Task Duplicate_general_doctor_membership_is_rejected_by_database()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for agenda membership schema tests");

        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var agenda = new Agenda(Guid.NewGuid()) { Name = "Consultas ambulatorias" };
        var professional = new Professional(Guid.NewGuid())
        {
            FirstName = "Ana",
            LastName = "Perez",
            NationalLicenseMN = "MN-MEMBERSHIP-002"
        };
        context.Agendas.Add(agenda);
        context.Professionals.Add(professional);
        context.AgendaProfessionals.Add(new AgendaProfessional(Guid.NewGuid())
        {
            AgendaId = agenda.Id,
            ProfessionalId = professional.Id,
            ServiceId = null
        });
        context.AgendaProfessionals.Add(new AgendaProfessional(Guid.NewGuid())
        {
            AgendaId = agenda.Id,
            ProfessionalId = professional.Id,
            ServiceId = null
        });

        var act = async () => await context.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();
    }
}
