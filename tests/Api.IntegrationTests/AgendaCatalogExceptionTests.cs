using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using MediCore.Api.IntegrationTests.Infrastructure;

namespace MediCore.Api.IntegrationTests;

public class AgendaCatalogExceptionTests : IntegrationTestBase
{
    private async Task<HttpClient> CreateClientForRoleAsync(string email, string role)
    {
        await SeedUserAsync(email, "TestPass123!", role);
        var client = Factory.CreateClient();
        var token = await LoginAsync(client, email, "TestPass123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<Guid> CreateAgendaAsync(HttpClient admin, string name)
    {
        var created = await admin.PostAsJsonAsync("/api/agendas", new { name, description = (string?)null });
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await created.Content.ReadFromJsonAsync<AgendaIdResponse>())!.AgendaId;
    }

    [Fact]
    public async Task Admin_adds_and_deletes_a_catalog_agenda_exception()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for catalog exception tests");

        var admin = await CreateClientForRoleAsync("exc-admin@ceibos.demo", "Admin");
        var agendaId = await CreateAgendaAsync(admin, "Guardia");

        var created = await admin.PostAsJsonAsync($"/api/agendas/{agendaId}/exceptions", new
        {
            date = "2026-12-24",
            start = (string?)null,
            end = (string?)null,
            reason = "Feriado"
        });
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var exceptionId = (await created.Content.ReadFromJsonAsync<ExceptionIdResponse>())!.ExceptionId;

        var detail = await admin.GetFromJsonAsync<AgendaDetailResponse>($"/api/agendas/{agendaId}");
        detail!.Exceptions.Should().ContainSingle(e =>
            e.Id == exceptionId && e.Reason == "Feriado" && e.Start == null && e.End == null);

        var deleted = await admin.DeleteAsync($"/api/agendas/{agendaId}/exceptions/{exceptionId}");
        deleted.StatusCode.Should().Be(HttpStatusCode.NoContent);

        detail = await admin.GetFromJsonAsync<AgendaDetailResponse>($"/api/agendas/{agendaId}");
        detail!.Exceptions.Should().BeEmpty();
    }

    [Fact]
    public async Task Partial_day_exception_keeps_its_window()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for catalog exception tests");

        var admin = await CreateClientForRoleAsync("exc-partial@ceibos.demo", "Admin");
        var agendaId = await CreateAgendaAsync(admin, "Guardia");

        var created = await admin.PostAsJsonAsync($"/api/agendas/{agendaId}/exceptions", new
        {
            date = "2026-12-07",
            start = "08:00",
            end = "12:00",
            reason = "Capacitación"
        });
        created.StatusCode.Should().Be(HttpStatusCode.Created);

        var detail = await admin.GetFromJsonAsync<AgendaDetailResponse>($"/api/agendas/{agendaId}");
        detail!.Exceptions.Should().ContainSingle(e => e.Start == "08:00" && e.End == "12:00");
    }

    [Fact]
    public async Task Duplicate_exception_date_returns_conflict()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for catalog exception tests");

        var admin = await CreateClientForRoleAsync("exc-dup@ceibos.demo", "Admin");
        var agendaId = await CreateAgendaAsync(admin, "Guardia");

        var first = await admin.PostAsJsonAsync($"/api/agendas/{agendaId}/exceptions", new
        {
            date = "2026-12-24",
            start = (string?)null,
            end = (string?)null,
            reason = "Feriado"
        });
        first.StatusCode.Should().Be(HttpStatusCode.Created);

        var duplicate = await admin.PostAsJsonAsync($"/api/agendas/{agendaId}/exceptions", new
        {
            date = "2026-12-24",
            start = (string?)null,
            end = (string?)null,
            reason = "Otro"
        });
        duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Non_admin_cannot_add_an_exception()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for catalog exception tests");

        var admin = await CreateClientForRoleAsync("exc-guard-admin@ceibos.demo", "Admin");
        var agendaId = await CreateAgendaAsync(admin, "Guardia");

        var reception = await CreateClientForRoleAsync("exc-guard-reception@ceibos.demo", "Receptionist");
        var response = await reception.PostAsJsonAsync($"/api/agendas/{agendaId}/exceptions", new
        {
            date = "2026-12-24",
            start = (string?)null,
            end = (string?)null,
            reason = "Feriado"
        });
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private sealed record AgendaIdResponse(Guid AgendaId);

    private sealed record ExceptionIdResponse(Guid ExceptionId);

    private sealed record AgendaDetailResponse(
        Guid Id,
        string Name,
        string? Description,
        bool IsActive,
        int MaxSobreturnosPerDay,
        string? BookingNotes,
        IReadOnlyList<object> Blocks,
        IReadOnlyList<AgendaExceptionDto> Exceptions);

    private sealed record AgendaExceptionDto(Guid Id, string Date, string? Start, string? End, string Reason);
}
