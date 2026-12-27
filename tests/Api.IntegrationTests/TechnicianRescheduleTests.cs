using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using MediCore.Api.IntegrationTests.Infrastructure;
using MediCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCore.Api.IntegrationTests;

public class TechnicianRescheduleTests : IntegrationTestBase
{
    private async Task<HttpClient> CreateClientForRoleAsync(string email, string role)
    {
        await SeedUserAsync(email, "TestPass123!", role);
        var client = Factory.CreateClient();
        var token = await LoginAsync(client, email, "TestPass123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Fact]
    public async Task A_technician_appointment_can_be_rescheduled()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for technician reschedule tests");

        await DemoClinicSeeder.SeedAsync(Factory.Services);
        await CreateClientForRoleAsync("tech-resched-admin@ceibos.demo", "Admin");
        var reception = await CreateClientForRoleAsync("tech-resched-reception@ceibos.demo", "Receptionist");

        Guid agendaId, serviceId, technicianId, patientId;
        using (var scope = Factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            agendaId = (await context.Agendas.SingleAsync(a => a.Name == "Diagnóstico por imágenes")).Id;
            serviceId = (await context.Services.SingleAsync(s => s.AgendaId == agendaId && s.Name == "Ecografía")).Id;
            technicianId = (await context.Technicians.SingleAsync(t => t.RegistrationNumber == "TEC-1001")).Id;
            patientId = await context.Patients.OrderBy(p => p.Id).Select(p => p.Id).FirstAsync();
        }

        var start = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(3).AddHours(10), TimeSpan.Zero);
        var book = await reception.PostAsJsonAsync("/api/appointments", new
        {
            patientId,
            agendaId,
            serviceId,
            professionalId = (Guid?)null,
            technicianId,
            specialtyId = (Guid?)null,
            start,
            isSobreturno = false,
            insurerId = (Guid?)null,
            overrideBookingRules = false
        });
        book.StatusCode.Should().Be(HttpStatusCode.Created);
        var appointmentId = (await book.Content.ReadFromJsonAsync<CreateAppointmentResponse>())!.Id;

        var reschedule = await reception.PostAsJsonAsync(
            $"/api/appointments/{appointmentId}/reschedule",
            new { start = start.AddHours(1) });
        reschedule.StatusCode.Should().Be(HttpStatusCode.OK);

        using (var scope = Factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var moved = await context.Appointments.SingleAsync(a => a.Id == appointmentId);
            moved.StartDateTime.Should().Be(start.AddHours(1).ToUniversalTime());
        }
    }

    private sealed record CreateAppointmentResponse(Guid Id);
}
