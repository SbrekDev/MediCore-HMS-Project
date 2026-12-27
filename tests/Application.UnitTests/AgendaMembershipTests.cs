using FluentAssertions;
using MediCore.Application.Abstractions;
using MediCore.Application.Agendas;
using MediCore.Domain.Entities;
using MediCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCore.Application.UnitTests;

public class AgendaMembershipTests
{
    [Fact]
    public async Task Professional_can_join_multiple_agendas()
    {
        await using var context = CreateContext("AgendaProfessionalMultipleAgendas");
        var professional = await AddProfessionalAsync(context);
        var consultations = await AddAgendaAsync(context, "Consultas ambulatorias");
        var preoperative = await AddAgendaAsync(context, "Prequirúrgicos");
        var handler = new AssignAgendaProfessional.Handler(context, new TestCurrentUserService());

        var first = await handler.HandleAsync(new AssignAgendaProfessional.Command(
            consultations.Id,
            professional.Id,
            null));
        var second = await handler.HandleAsync(new AssignAgendaProfessional.Command(
            preoperative.Id,
            professional.Id,
            null));

        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeTrue();
        var memberships = await context.AgendaProfessionals.ToListAsync();
        memberships.Should().HaveCount(2);
        memberships.Select(m => m.AgendaId).Should().BeEquivalentTo([consultations.Id, preoperative.Id]);
        memberships.Should().OnlyContain(m => m.ProfessionalId == professional.Id && m.ServiceId == null);
    }

    [Fact]
    public async Task Professional_can_join_multiple_services_but_duplicate_membership_is_rejected()
    {
        await using var context = CreateContext("AgendaProfessionalDuplicate");
        var professional = await AddProfessionalAsync(context);
        var agenda = await AddAgendaAsync(context, "Diagnóstico por imágenes");
        var ultrasound = await AddServiceAsync(context, agenda, "Ecografía");
        var tomography = await AddServiceAsync(context, agenda, "Tomografía");
        var handler = new AssignAgendaProfessional.Handler(context, new TestCurrentUserService());

        await handler.HandleAsync(new AssignAgendaProfessional.Command(agenda.Id, professional.Id, ultrasound.Id));
        await handler.HandleAsync(new AssignAgendaProfessional.Command(agenda.Id, professional.Id, tomography.Id));
        var duplicate = await handler.HandleAsync(new AssignAgendaProfessional.Command(
            agenda.Id,
            professional.Id,
            ultrasound.Id));

        duplicate.IsFailure.Should().BeTrue();
        duplicate.Error.Code.Should().Be("Agenda.ProfessionalAlreadyAssigned");
        (await context.AgendaProfessionals.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task Technician_can_be_assigned_to_study_service_without_specialty()
    {
        await using var context = CreateContext("AgendaTechnicianService");
        var agenda = await AddAgendaAsync(context, "Diagnóstico por imágenes");
        var service = await AddServiceAsync(context, agenda, "Ecografía");
        var technician = new Technician(Guid.NewGuid())
        {
            FirstName = "Marta",
            LastName = "Suarez",
            RegistrationNumber = "TEC-001"
        };
        context.Technicians.Add(technician);
        await context.SaveChangesAsync();
        var handler = new AssignAgendaTechnician.Handler(context, new TestCurrentUserService());

        var result = await handler.HandleAsync(new AssignAgendaTechnician.Command(
            agenda.Id,
            technician.Id,
            service.Id));

        result.IsSuccess.Should().BeTrue();
        var membership = await context.AgendaTechnicians.SingleAsync();
        membership.AgendaId.Should().Be(agenda.Id);
        membership.TechnicianId.Should().Be(technician.Id);
        membership.ServiceId.Should().Be(service.Id);
    }

    [Fact]
    public async Task Service_from_another_agenda_is_rejected_without_storing_membership()
    {
        await using var context = CreateContext("AgendaMembershipForeignService");
        var professional = await AddProfessionalAsync(context);
        var firstAgenda = await AddAgendaAsync(context, "Consultas ambulatorias");
        var secondAgenda = await AddAgendaAsync(context, "Diagnóstico por imágenes");
        var foreignService = await AddServiceAsync(context, secondAgenda, "Ecografía");
        var handler = new AssignAgendaProfessional.Handler(context, new TestCurrentUserService());

        var result = await handler.HandleAsync(new AssignAgendaProfessional.Command(
            firstAgenda.Id,
            professional.Id,
            foreignService.Id));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Agenda.ServiceNotFound");
        (await context.AgendaProfessionals.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Unknown_agenda_or_staff_returns_not_found_without_storing_membership()
    {
        await using var context = CreateContext("AgendaMembershipNotFound");
        var professional = await AddProfessionalAsync(context);
        var agenda = await AddAgendaAsync(context, "Consultas ambulatorias");
        var handler = new AssignAgendaProfessional.Handler(context, new TestCurrentUserService());

        var unknownAgenda = await handler.HandleAsync(new AssignAgendaProfessional.Command(
            Guid.NewGuid(),
            professional.Id,
            null));
        var unknownProfessional = await handler.HandleAsync(new AssignAgendaProfessional.Command(
            agenda.Id,
            Guid.NewGuid(),
            null));

        unknownAgenda.Error.Code.Should().Be("Agenda.NotFound");
        unknownProfessional.Error.Code.Should().Be("Professional.NotFound");
        (await context.AgendaProfessionals.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Professional_duplicate_general_membership_is_rejected_by_handler()
    {
        await using var context = CreateContext("AgendaProfessionalGeneralDup");
        var professional = await AddProfessionalAsync(context);
        var agenda = await AddAgendaAsync(context, "Consultas ambulatorias");
        var handler = new AssignAgendaProfessional.Handler(context, new TestCurrentUserService());

        await handler.HandleAsync(new AssignAgendaProfessional.Command(agenda.Id, professional.Id, null));
        var duplicate = await handler.HandleAsync(new AssignAgendaProfessional.Command(agenda.Id, professional.Id, null));

        duplicate.IsFailure.Should().BeTrue();
        duplicate.Error.Code.Should().Be("Agenda.ProfessionalAlreadyAssigned");
        (await context.AgendaProfessionals.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Technician_duplicate_membership_is_rejected_without_storing()
    {
        await using var context = CreateContext("AgendaTechnicianDuplicate");
        var agenda = await AddAgendaAsync(context, "Diagnóstico por imágenes");
        var service = await AddServiceAsync(context, agenda, "Ecografía");
        var technician = new Technician(Guid.NewGuid())
        {
            FirstName = "Marta",
            LastName = "Suarez",
            RegistrationNumber = "TEC-DUP"
        };
        context.Technicians.Add(technician);
        await context.SaveChangesAsync();
        var handler = new AssignAgendaTechnician.Handler(context, new TestCurrentUserService());

        await handler.HandleAsync(new AssignAgendaTechnician.Command(agenda.Id, technician.Id, service.Id));
        var duplicate = await handler.HandleAsync(new AssignAgendaTechnician.Command(agenda.Id, technician.Id, service.Id));

        duplicate.IsFailure.Should().BeTrue();
        duplicate.Error.Code.Should().Be("Agenda.TechnicianAlreadyAssigned");
        (await context.AgendaTechnicians.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Technician_unknown_staff_or_foreign_service_is_rejected()
    {
        await using var context = CreateContext("AgendaTechnicianNotFound");
        var agenda = await AddAgendaAsync(context, "Diagnóstico por imágenes");
        var otherAgenda = await AddAgendaAsync(context, "Consultas ambulatorias");
        var foreignService = await AddServiceAsync(context, otherAgenda, "Ecografía");
        var technician = new Technician(Guid.NewGuid())
        {
            FirstName = "Marta",
            LastName = "Suarez",
            RegistrationNumber = "TEC-NF"
        };
        context.Technicians.Add(technician);
        await context.SaveChangesAsync();
        var handler = new AssignAgendaTechnician.Handler(context, new TestCurrentUserService());

        var unknownAgenda = await handler.HandleAsync(new AssignAgendaTechnician.Command(Guid.NewGuid(), technician.Id, null));
        var unknownTechnician = await handler.HandleAsync(new AssignAgendaTechnician.Command(agenda.Id, Guid.NewGuid(), null));
        var foreign = await handler.HandleAsync(new AssignAgendaTechnician.Command(agenda.Id, technician.Id, foreignService.Id));

        unknownAgenda.Error.Code.Should().Be("Agenda.NotFound");
        unknownTechnician.Error.Code.Should().Be("Technician.NotFound");
        foreign.Error.Code.Should().Be("Agenda.ServiceNotFound");
        (await context.AgendaTechnicians.CountAsync()).Should().Be(0);
    }

    private static AppDbContext CreateContext(string databaseName)
    {
        var services = new ServiceCollection();
        services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(databaseName));
        var provider = services.BuildServiceProvider();
        var context = provider.GetRequiredService<AppDbContext>();
        context.Database.EnsureCreated();
        return context;
    }

    private static async Task<Professional> AddProfessionalAsync(AppDbContext context)
    {
        var professional = new Professional(Guid.NewGuid())
        {
            FirstName = "Ana",
            LastName = "Perez",
            NationalLicenseMN = $"MN-{Guid.NewGuid():N}"
        };
        context.Professionals.Add(professional);
        await context.SaveChangesAsync();
        return professional;
    }

    private static async Task<Agenda> AddAgendaAsync(AppDbContext context, string name)
    {
        var agenda = new Agenda(Guid.NewGuid()) { Name = name };
        context.Agendas.Add(agenda);
        await context.SaveChangesAsync();
        return agenda;
    }

    private static async Task<Service> AddServiceAsync(AppDbContext context, Agenda agenda, string name)
    {
        var service = new Service(Guid.NewGuid())
        {
            AgendaId = agenda.Id,
            Name = name,
            DefaultDurationMinutes = 20
        };
        context.Services.Add(service);
        await context.SaveChangesAsync();
        return service;
    }

    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid? UserId => Guid.Parse("00000000-0000-0000-0000-000000000001");
        public string? UserName => "tester";
        public Guid? ProfessionalId => null;
        public IReadOnlyList<string> Roles => ["Admin"];
    }
}
