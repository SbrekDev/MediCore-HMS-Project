using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using MediCore.Api.IntegrationTests.Infrastructure;

namespace MediCore.Api.IntegrationTests;

public class AgendaCatalogEndpointTests : IntegrationTestBase
{
    private async Task<(HttpClient Admin, HttpClient Reception)> SeedAsync()
    {
        var admin = Factory.CreateClient();
        await SeedUserAsync("catalog-admin@ceibos.demo", "TestPass123!", "Admin");
        var adminToken = await LoginAsync(admin, "catalog-admin@ceibos.demo", "TestPass123!");
        admin.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var reception = Factory.CreateClient();
        await SeedUserAsync("catalog-reception@ceibos.demo", "TestPass123!", "Receptionist");
        var receptionToken = await LoginAsync(reception, "catalog-reception@ceibos.demo", "TestPass123!");
        reception.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", receptionToken);

        return (admin, reception);
    }

    [Fact]
    public async Task Admin_can_create_list_update_and_delete_a_catalog_agenda()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for catalog endpoint tests");

        var (admin, _) = await SeedAsync();

        var created = await admin.PostAsJsonAsync("/api/agendas", new { name = "Endoscopía", description = "Estudios endoscópicos" });
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var agendaId = (await created.Content.ReadFromJsonAsync<AgendaIdResponse>())!.AgendaId;

        var list = await admin.GetFromJsonAsync<AgendaListResponse>("/api/agendas");
        list!.Agendas.Should().Contain(a => a.Id == agendaId && a.Name == "Endoscopía");

        var update = await admin.PutAsJsonAsync($"/api/agendas/{agendaId}", new { name = "Endoscopía Digestiva", description = "Estudios digestivos", isActive = true });
        update.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var delete = await admin.DeleteAsync($"/api/agendas/{agendaId}");
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Admin_can_manage_services_inside_a_catalog_agenda()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for catalog endpoint tests");

        var (admin, _) = await SeedAsync();

        var agendaId = (await (await admin.PostAsJsonAsync("/api/agendas", new { name = "Imágenes", description = (string?)null })).Content.ReadFromJsonAsync<AgendaIdResponse>())!.AgendaId;

        var created = await admin.PostAsJsonAsync($"/api/agendas/{agendaId}/services", new { name = "Tomografía", resourceName = "Tomógrafo 1", defaultDurationMinutes = 45 });
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var serviceId = (await created.Content.ReadFromJsonAsync<ServiceIdResponse>())!.ServiceId;

        var services = await admin.GetFromJsonAsync<ServiceListResponse>($"/api/agendas/{agendaId}/services");
        services!.Services.Should().Contain(s => s.Id == serviceId && s.Name == "Tomografía" && s.DefaultDurationMinutes == 45);

        var update = await admin.PutAsJsonAsync($"/api/agendas/{agendaId}/services/{serviceId}", new { name = "Tomografía Computada", resourceName = "Tomógrafo 1", defaultDurationMinutes = 60, isActive = true });
        update.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var delete = await admin.DeleteAsync($"/api/agendas/{agendaId}/services/{serviceId}");
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Receptionist_can_list_agendas_but_cannot_create_one()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for catalog endpoint tests");

        var (admin, reception) = await SeedAsync();
        await admin.PostAsJsonAsync("/api/agendas", new { name = "Consultas", description = (string?)null });

        var list = await reception.GetFromJsonAsync<AgendaListResponse>("/api/agendas");
        list!.Agendas.Should().Contain(a => a.Name == "Consultas");

        var create = await reception.PostAsJsonAsync("/api/agendas", new { name = "No autorizado", description = (string?)null });
        create.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Create_agenda_rejects_a_blank_name()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for catalog endpoint tests");

        var (admin, _) = await SeedAsync();

        var created = await admin.PostAsJsonAsync("/api/agendas", new { name = "", description = (string?)null });
        created.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_service_rejects_an_out_of_range_duration()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for catalog endpoint tests");

        var (admin, _) = await SeedAsync();
        var agendaId = (await (await admin.PostAsJsonAsync("/api/agendas", new { name = "Imágenes", description = (string?)null })).Content.ReadFromJsonAsync<AgendaIdResponse>())!.AgendaId;

        var created = await admin.PostAsJsonAsync($"/api/agendas/{agendaId}/services", new { name = "Ecografía", resourceName = (string?)null, defaultDurationMinutes = 0 });
        created.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private sealed record AgendaIdResponse(Guid AgendaId);

    private sealed record ServiceIdResponse(Guid ServiceId);

    private sealed record AgendaListResponse(IReadOnlyList<AgendaListItem> Agendas);

    private sealed record AgendaListItem(Guid Id, string Name, string? Description, bool IsActive, int ServiceCount);

    private sealed record ServiceListResponse(IReadOnlyList<ServiceListItem> Services);

    private sealed record ServiceListItem(Guid Id, string Name, string? ResourceName, int DefaultDurationMinutes, bool IsActive);
}
