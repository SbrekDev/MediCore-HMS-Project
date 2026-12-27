using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using MediCore.Api.IntegrationTests.Infrastructure;
using MediCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCore.Api.IntegrationTests;

/// <summary>
/// Pins the agenda-scoped booking surface added for T10: the catalog agenda detail, its
/// availability windows and performers, and the agendaId filter on the appointment list.
/// </summary>
public class AgendaCatalogBookingSurfaceTests : IntegrationTestBase
{
    private async Task<HttpClient> CreateClientForRoleAsync(string email, string role)
    {
        await SeedUserAsync(email, "TestPass123!", role);
        var client = Factory.CreateClient();
        var token = await LoginAsync(client, email, "TestPass123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<Guid> CatalogAgendaIdAsync(string name)
    {
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (await context.Agendas
            .SingleAsync(a => a.Name == name)).Id;
    }

    private async Task<Guid> ProfessionalIdAsync(string nationalLicense)
    {
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (await context.Professionals
            .SingleAsync(p => p.NationalLicenseMN == nationalLicense)).Id;
    }

    [Fact]
    public async Task Receptionist_gets_detail_availability_and_performers_for_a_catalog_agenda()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for the booking surface tests");

        await DemoClinicSeeder.SeedAsync(Factory.Services);
        var reception = await CreateClientForRoleAsync("surface-reception@ceibos.demo", "Receptionist");
        var agendaId = await CatalogAgendaIdAsync("Consultas ambulatorias");

        var detail = await reception.GetFromJsonAsync<AgendaDetailResponse>($"/api/agendas/{agendaId}");
        detail!.Name.Should().Be("Consultas ambulatorias");
        detail.MaxSobreturnosPerDay.Should().Be(2);

        // Each performer owns their weekday blocks (08:00-12:00 and 14:00-18:00).
        var velascoId = await ProfessionalIdAsync("MN 21455");
        var availability = await reception.GetFromJsonAsync<AvailabilityResponse>(
            $"/api/agendas/{agendaId}/availability?date=2026-10-05&professionalId={velascoId}");
        availability!.Windows.Should().HaveCount(2);
        availability.Windows.Should().Contain(w => w.Start == new TimeOnly(8, 0) && w.End == new TimeOnly(12, 0));
        availability.Windows.Should().Contain(w => w.Start == new TimeOnly(14, 0) && w.End == new TimeOnly(18, 0));
        availability.MaxSobreturnosPerDay.Should().Be(2);

        var performers = await reception.GetFromJsonAsync<PerformersResponse>(
            $"/api/agendas/{agendaId}/performers");
        performers!.Professionals.Should().HaveCount(6);
        performers.Technicians.Should().BeEmpty();
        performers.Professionals.Should().Contain(p => p.LastName == "Velasco" && p.Specialties.Any());
    }

    [Fact]
    public async Task Imaging_agenda_performers_are_service_scoped_doctors_and_technicians()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for the booking surface tests");

        await DemoClinicSeeder.SeedAsync(Factory.Services);
        var reception = await CreateClientForRoleAsync("surface-imaging@ceibos.demo", "Receptionist");
        var imagingAgendaId = await CatalogAgendaIdAsync("Diagnóstico por imágenes");

        var performers = await reception.GetFromJsonAsync<PerformersResponse>(
            $"/api/agendas/{imagingAgendaId}/performers");

        // The cardiologist is the only doctor in the imaging agenda, scoped to a study service.
        performers!.Professionals.Should().HaveCount(1);
        performers.Professionals.Single().LastName.Should().Be("Ibarra");
        performers.Professionals.Single().ServiceIds.Should().NotBeEmpty();

        // Both demo technicians perform exactly one study service.
        performers.Technicians.Should().HaveCount(2);
        performers.Technicians.Should().OnlyContain(t => t.Services.Count == 1);
    }

    [Fact]
    public async Task Appointment_list_is_filterable_by_agenda_and_carries_performer_names()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for the booking surface tests");

        await DemoClinicSeeder.SeedAsync(Factory.Services);
        var reception = await CreateClientForRoleAsync("surface-appointments@ceibos.demo", "Receptionist");
        var agendaId = await CatalogAgendaIdAsync("Consultas ambulatorias");

        Guid demoAppointmentId;
        DateTimeOffset demoStart;
        using (var scope = Factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var demoAppointment = await context.Appointments
                .Where(a => a.AgendaId == agendaId)
                .OrderBy(a => a.StartDateTime)
                .FirstAsync();
            demoAppointmentId = demoAppointment.Id;
            demoStart = demoAppointment.StartDateTime;
        }

        var startUtc = demoStart.UtcDateTime.Date;
        var url = $"/api/appointments?from={startUtc.AddDays(-1):yyyy-MM-dd}T00:00:00Z" +
                  $"&to={startUtc.AddDays(2):yyyy-MM-dd}T00:00:00Z&agendaId={agendaId}";

        var appointments = await reception.GetFromJsonAsync<List<AppointmentListItem>>(url);

        appointments.Should().NotBeEmpty();
        appointments.Should().OnlyContain(a => a.AgendaId == agendaId);
        appointments.Should().Contain(a =>
            a.Id == demoAppointmentId &&
            a.ProfessionalName == "Hernán Ignacio Velasco" &&
            a.TechnicianName == null);
    }

    [Fact]
    public async Task Unknown_agenda_returns_not_found_for_detail_availability_and_performers()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for the booking surface tests");

        var reception = await CreateClientForRoleAsync("surface-404@ceibos.demo", "Receptionist");
        var unknown = Guid.NewGuid();

        (await reception.GetAsync($"/api/agendas/{unknown}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await reception.GetAsync($"/api/agendas/{unknown}/availability?date=2026-10-05"))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await reception.GetAsync($"/api/agendas/{unknown}/performers"))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private sealed record AgendaDetailResponse(
        Guid Id,
        string Name,
        string? Description,
        bool IsActive,
        int MaxSobreturnosPerDay,
        string? BookingNotes,
        IReadOnlyList<AgendaExceptionDto> Exceptions);

    private sealed record AgendaExceptionDto(Guid Id, string Date, string? Start, string? End, string Reason);

    private sealed record AvailabilityResponse(
        Guid AgendaId,
        DateOnly Date,
        IReadOnlyList<AvailabilityWindow> Windows,
        int MaxSobreturnosPerDay,
        string? BookingNotes);

    private sealed record AvailabilityWindow(TimeOnly Start, TimeOnly End);

    private sealed record PerformersResponse(
        IReadOnlyList<PerformerProfessional> Professionals,
        IReadOnlyList<PerformerTechnician> Technicians);

    private sealed record PerformerProfessional(
        Guid Id,
        string FirstName,
        string LastName,
        string NationalLicenseMN,
        IReadOnlyList<PerformerSpecialty> Specialties,
        IReadOnlyList<Guid> ServiceIds);

    private sealed record PerformerSpecialty(Guid Id, string Name, string Code, bool IsPrimary);

    private sealed record PerformerTechnician(
        Guid Id,
        string FirstName,
        string LastName,
        string? RegistrationNumber,
        IReadOnlyList<PerformerService> Services);

    private sealed record PerformerService(Guid Id, string Name);

    private sealed record AppointmentListItem(
        Guid Id,
        Guid PatientId,
        string PatientName,
        Guid ProfessionalId,
        Guid SpecialtyId,
        Guid AgendaId,
        Guid? TechnicianId,
        Guid? ServiceId,
        string? ProfessionalName,
        string? TechnicianName,
        DateTimeOffset Start,
        int DurationMinutes,
        string Status,
        bool IsSobreturno,
        bool IsLateCancellation);
}
