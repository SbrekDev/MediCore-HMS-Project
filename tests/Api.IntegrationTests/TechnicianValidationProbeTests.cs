using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using MediCore.Api.IntegrationTests.Infrastructure;
using MediCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCore.Api.IntegrationTests;

public class TechnicianValidationProbeTests : IntegrationTestBase
{
    [Fact]
    public async Task Admin_create_with_blank_first_name_returns_400_required_code_and_stores_nothing()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for probe");
        var admin = await CreateClientForRoleAsync("admin-tech-probe@ceibos.demo", "Admin");

        var response = await admin.PostAsJsonAsync("/api/technicians", new
        {
            firstName = "",
            lastName = "Suarez",
            registrationNumber = (string?)null
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body!.Code.Should().Be("Technician.FirstNameRequired");
        await AssertNoTechniciansStoredAsync();
    }

    [Fact]
    public async Task Admin_create_with_overlong_name_returns_400_name_too_long_and_stores_nothing()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for probe");
        var admin = await CreateClientForRoleAsync("admin-tech-probe2@ceibos.demo", "Admin");

        var response = await admin.PostAsJsonAsync("/api/technicians", new
        {
            firstName = new string('A', 201),
            lastName = "Suarez",
            registrationNumber = (string?)null
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body!.Code.Should().Be("Technician.NameTooLong");
        await AssertNoTechniciansStoredAsync();
    }

    [Fact]
    public async Task Admin_create_with_overlong_registration_returns_400_code_and_stores_nothing()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for probe");
        var admin = await CreateClientForRoleAsync("admin-tech-probe3@ceibos.demo", "Admin");

        var response = await admin.PostAsJsonAsync("/api/technicians", new
        {
            firstName = "Marta",
            lastName = "Suarez",
            registrationNumber = new string('R', 51)
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body!.Code.Should().Be("Technician.RegistrationNumberTooLong");
        await AssertNoTechniciansStoredAsync();
    }

    [Fact]
    public async Task Admin_update_unknown_returns_404_with_not_found_code()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for probe");
        var admin = await CreateClientForRoleAsync("admin-tech-probe4@ceibos.demo", "Admin");

        var response = await admin.PutAsJsonAsync($"/api/technicians/{Guid.NewGuid()}", new
        {
            firstName = "Marta",
            lastName = "Suarez",
            registrationNumber = (string?)null,
            isActive = true
        });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body!.Code.Should().Be("Technician.NotFound");
        await AssertNoTechniciansStoredAsync();
    }

    private async Task<HttpClient> CreateClientForRoleAsync(string email, string role)
    {
        var client = Factory.CreateClient();
        await SeedUserAsync(email, "TestPass123!", role);
        var accessToken = await LoginAsync(client, email, "TestPass123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    private async Task AssertNoTechniciansStoredAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await context.Technicians.CountAsync()).Should().Be(0);
    }

    private sealed record ErrorResponse(string Code, string Message);
}
