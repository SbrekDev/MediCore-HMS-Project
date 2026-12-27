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
/// Pins the T11 catalog-administration surface: assigning and unassigning doctors and technicians
/// to an agenda, and editing a catalog agenda's own availability (blocks, cap, notes, rules).
/// </summary>
public class AgendaCatalogAssignmentTests : IntegrationTestBase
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

    private async Task<Guid> TechnicianIdAsync(string registrationNumber)
    {
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (await context.Technicians
            .SingleAsync(t => t.RegistrationNumber == registrationNumber)).Id;
    }

    private async Task<Guid> CreateAgendaAsync(HttpClient admin, string name)
    {
        var created = await admin.PostAsJsonAsync("/api/agendas", new { name, description = (string?)null });
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await created.Content.ReadFromJsonAsync<AgendaIdResponse>())!.AgendaId;
    }

    [Fact]
    public async Task Admin_assigns_and_unassigns_a_professional_in_a_catalog_agenda()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for the assignment tests");

        await DemoClinicSeeder.SeedAsync(Factory.Services);
        var admin = await CreateClientForRoleAsync("assign-admin@ceibos.demo", "Admin");
        var agendaId = await CatalogAgendaIdAsync("Prequirúrgicos");
        var professionalId = await ProfessionalIdAsync("MN 21455");

        var assign = await admin.PostAsJsonAsync($"/api/agendas/{agendaId}/professionals",
            new { professionalId, serviceId = (Guid?)null });
        assign.StatusCode.Should().Be(HttpStatusCode.Created);

        var performers = await admin.GetFromJsonAsync<PerformersResponse>($"/api/agendas/{agendaId}/performers");
        performers!.Professionals.Should().ContainSingle(p => p.Id == professionalId);

        var unassign = await admin.DeleteAsync($"/api/agendas/{agendaId}/professionals/{professionalId}");
        unassign.StatusCode.Should().Be(HttpStatusCode.NoContent);

        performers = await admin.GetFromJsonAsync<PerformersResponse>($"/api/agendas/{agendaId}/performers");
        performers!.Professionals.Should().BeEmpty();
    }

    [Fact]
    public async Task Admin_assigns_a_technician_scoped_to_a_study_service()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for the assignment tests");

        await DemoClinicSeeder.SeedAsync(Factory.Services);
        var admin = await CreateClientForRoleAsync("assign-tech-admin@ceibos.demo", "Admin");
        var agendaId = await CreateAgendaAsync(admin, "Endoscopía");

        var service = await admin.PostAsJsonAsync($"/api/agendas/{agendaId}/services",
            new { name = "Tomografía", resourceName = (string?)null, defaultDurationMinutes = 30 });
        var serviceId = (await service.Content.ReadFromJsonAsync<ServiceIdResponse>())!.ServiceId;

        var technicianId = await TechnicianIdAsync("TEC-1001");

        var assign = await admin.PostAsJsonAsync($"/api/agendas/{agendaId}/technicians",
            new { technicianId, serviceId });
        assign.StatusCode.Should().Be(HttpStatusCode.Created);

        var performers = await admin.GetFromJsonAsync<PerformersResponse>($"/api/agendas/{agendaId}/performers");
        performers!.Technicians.Should().ContainSingle(t =>
            t.Id == technicianId && t.Services.Any(s => s.Id == serviceId));
    }

    [Fact]
    public async Task Admin_sets_a_doctors_blocks_and_agenda_policy()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for the assignment tests");

        await DemoClinicSeeder.SeedAsync(Factory.Services);
        var admin = await CreateClientForRoleAsync("avail-admin@ceibos.demo", "Admin");
        var agendaId = await CreateAgendaAsync(admin, "Consultas de guardia");
        var professionalId = await ProfessionalIdAsync("MN 21455");

        var assign = await admin.PostAsJsonAsync($"/api/agendas/{agendaId}/professionals", new
        {
            professionalId,
            serviceId = (Guid?)null
        });
        assign.StatusCode.Should().Be(HttpStatusCode.Created);

        var putBlocks = await admin.PutAsJsonAsync($"/api/agendas/{agendaId}/professionals/{professionalId}/blocks", new
        {
            blocks = new[] { new { dayOfWeek = "Monday", start = "09:00", end = "13:00" } }
        });
        putBlocks.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var putPolicy = await admin.PutAsJsonAsync($"/api/agendas/{agendaId}/availability", new
        {
            maxSobreturnosPerDay = 3,
            bookingNotes = "Solo urgencias"
        });
        putPolicy.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var availability = await admin.GetFromJsonAsync<AvailabilityResponse>(
            $"/api/agendas/{agendaId}/availability?date=2026-10-05&professionalId={professionalId}");
        availability!.Windows.Should().ContainSingle();
        availability.Windows.Single().Start.Should().Be(new TimeOnly(9, 0));
        availability.Windows.Single().End.Should().Be(new TimeOnly(13, 0));
        availability.MaxSobreturnosPerDay.Should().Be(3);

        var detail = await admin.GetFromJsonAsync<AgendaDetailResponse>($"/api/agendas/{agendaId}");
        detail!.BookingNotes.Should().Be("Solo urgencias");
    }

    [Fact]
    public async Task Non_admin_cannot_assign_staff_or_set_availability()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for the assignment tests");

        var admin = await CreateClientForRoleAsync("assign-guard-admin@ceibos.demo", "Admin");
        var agendaId = await CreateAgendaAsync(admin, "Guardia");

        var reception = await CreateClientForRoleAsync("assign-guard-reception@ceibos.demo", "Receptionist");

        (await reception.PostAsJsonAsync($"/api/agendas/{agendaId}/professionals",
            new { professionalId = Guid.NewGuid(), serviceId = (Guid?)null }))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await reception.PutAsJsonAsync($"/api/agendas/{agendaId}/availability", new
        {
            maxSobreturnosPerDay = 1
        })).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private sealed record AgendaIdResponse(Guid AgendaId);

    private sealed record ServiceIdResponse(Guid ServiceId);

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

    private sealed record AvailabilityResponse(
        Guid AgendaId,
        DateOnly Date,
        IReadOnlyList<AvailabilityWindow> Windows,
        int MaxSobreturnosPerDay,
        string? BookingNotes);

    private sealed record AvailabilityWindow(TimeOnly Start, TimeOnly End);

    private sealed record AgendaDetailResponse(
        Guid Id,
        string Name,
        string? Description,
        bool IsActive,
        int MaxSobreturnosPerDay,
        string? BookingNotes,
        IReadOnlyList<AgendaExceptionDto> Exceptions);

    private sealed record AgendaExceptionDto(Guid Id, string Date, string? Start, string? End, string Reason);
}
