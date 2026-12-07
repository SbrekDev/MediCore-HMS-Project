using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using MediCore.Api.IntegrationTests.Infrastructure;

namespace MediCore.Api.IntegrationTests;

public class TechnicianEndpointTests : IntegrationTestBase
{
    [Fact]
    public async Task Admin_registers_and_edits_a_technician_and_receptionist_lists_it()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for technician endpoint tests");

        var admin = await CreateClientForRoleAsync("admin-tech@ceibos.demo", "Admin");
        var createResponse = await admin.PostAsJsonAsync("/api/technicians", new
        {
            firstName = "Marta",
            lastName = "Suarez",
            registrationNumber = "TEC-001"
        });

        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateTechnicianResponse>();

        var receptionist = await CreateClientForRoleAsync("reception-tech@ceibos.demo", "Receptionist");
        var listResponse = await receptionist.GetAsync("/api/technicians");
        listResponse.EnsureSuccessStatusCode();
        var technicians = await listResponse.Content.ReadFromJsonAsync<List<TechnicianDto>>();
        technicians.Should().ContainSingle(t => t.Id == created!.TechnicianId && t.RegistrationNumber == "TEC-001" && t.IsActive);

        var updateResponse = await admin.PutAsJsonAsync($"/api/technicians/{created!.TechnicianId}", new
        {
            firstName = "Marcela",
            lastName = "Perez",
            registrationNumber = (string?)null,
            isActive = false
        });
        updateResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        technicians = await receptionist.GetFromJsonAsync<List<TechnicianDto>>("/api/technicians");
        technicians.Should().ContainSingle(t =>
            t.Id == created.TechnicianId &&
            t.FirstName == "Marcela" &&
            t.LastName == "Perez" &&
            t.RegistrationNumber == null &&
            !t.IsActive);
    }

    [Theory]
    [InlineData("Receptionist")]
    [InlineData("Professional")]
    public async Task Non_admin_roles_cannot_register_or_edit_technicians(string role)
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for technician role tests");

        var client = await CreateClientForRoleAsync($"forbidden-tech-{role}@ceibos.demo", role);
        var createResponse = await client.PostAsJsonAsync("/api/technicians", new
        {
            firstName = "Marta",
            lastName = "Suarez",
            registrationNumber = (string?)null
        });
        var updateResponse = await client.PutAsJsonAsync($"/api/technicians/{Guid.NewGuid()}", new
        {
            firstName = "Marta",
            lastName = "Suarez",
            registrationNumber = (string?)null,
            isActive = true
        });

        createResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        updateResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Professional_cannot_list_technicians()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for technician role tests");

        var client = await CreateClientForRoleAsync("professional-tech@ceibos.demo", "Professional");
        var response = await client.GetAsync("/api/technicians");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Updating_unknown_technician_returns_not_found()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for technician endpoint tests");

        var admin = await CreateClientForRoleAsync("admin-tech-missing@ceibos.demo", "Admin");
        var response = await admin.PutAsJsonAsync($"/api/technicians/{Guid.NewGuid()}", new
        {
            firstName = "Marta",
            lastName = "Suarez",
            registrationNumber = (string?)null,
            isActive = true
        });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private async Task<HttpClient> CreateClientForRoleAsync(string email, string role)
    {
        var client = Factory.CreateClient();
        await SeedUserAsync(email, "TestPass123!", role);
        var accessToken = await LoginAsync(client, email, "TestPass123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    private sealed record CreateTechnicianResponse(Guid TechnicianId);

    private sealed record TechnicianDto(
        Guid Id,
        string FirstName,
        string LastName,
        string? RegistrationNumber,
        bool IsActive);
}
