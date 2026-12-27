using FluentAssertions;
using MediCore.Application.Abstractions;
using MediCore.Application.Technicians;
using MediCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCore.Application.UnitTests;

public class TechnicianRegistrationTests
{
    [Fact]
    public async Task Register_technician_without_medical_license_or_specialties_persists_staff()
    {
        await using var context = CreateContext("TechnicianRegistration");
        var handler = new CreateTechnician.Handler(context, new TestCurrentUserService());

        var result = await handler.HandleAsync(new CreateTechnician.Command(
            "Marta",
            "Suarez",
            "TEC-001"));

        result.IsSuccess.Should().BeTrue();
        var technician = await context.Technicians.SingleAsync(t => t.Id == result.Value);
        technician.FirstName.Should().Be("Marta");
        technician.LastName.Should().Be("Suarez");
        technician.RegistrationNumber.Should().Be("TEC-001");
        technician.IsActive.Should().BeTrue();
    }

    [Theory]
    [InlineData("", "Suarez", "Technician.FirstNameRequired")]
    [InlineData("Marta", "", "Technician.LastNameRequired")]
    public async Task Register_technician_without_a_required_name_is_rejected_without_storing_data(
        string firstName,
        string lastName,
        string expectedError)
    {
        await using var context = CreateContext($"TechnicianRegistrationNoName{expectedError}");
        var handler = new CreateTechnician.Handler(context, new TestCurrentUserService());

        var result = await handler.HandleAsync(new CreateTechnician.Command(
            firstName,
            lastName,
            null));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(expectedError);
        (await context.Technicians.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Update_technician_changes_identity_registration_and_active_flag()
    {
        await using var context = CreateContext("TechnicianUpdate");
        var createHandler = new CreateTechnician.Handler(context, new TestCurrentUserService());
        var created = await createHandler.HandleAsync(new CreateTechnician.Command(
            "Marta",
            "Suarez",
            "TEC-001"));

        var updateHandler = new UpdateTechnician.Handler(context, new TestCurrentUserService());
        var result = await updateHandler.HandleAsync(new UpdateTechnician.Command(
            created.Value,
            "Marcela",
            "Perez",
            null,
            false));

        result.IsSuccess.Should().BeTrue();
        var technician = await context.Technicians.SingleAsync(t => t.Id == created.Value);
        technician.FirstName.Should().Be("Marcela");
        technician.LastName.Should().Be("Perez");
        technician.RegistrationNumber.Should().BeNull();
        technician.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task Update_unknown_technician_returns_not_found_without_storing_data()
    {
        await using var context = CreateContext("TechnicianUpdateNotFound");
        var handler = new UpdateTechnician.Handler(context, new TestCurrentUserService());
        var unknownId = Guid.NewGuid();

        var result = await handler.HandleAsync(new UpdateTechnician.Command(
            unknownId,
            "Marta",
            "Suarez",
            null,
            true));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Technician.NotFound");
        (await context.Technicians.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task List_technicians_returns_active_and_inactive_staff_ordered_by_name()
    {
        await using var context = CreateContext("TechnicianList");
        var createHandler = new CreateTechnician.Handler(context, new TestCurrentUserService());
        await createHandler.HandleAsync(new CreateTechnician.Command("Zoe", "Suarez", null));
        var inactive = await createHandler.HandleAsync(new CreateTechnician.Command("Ana", "Perez", "TEC-002"));
        var updateHandler = new UpdateTechnician.Handler(context, new TestCurrentUserService());
        await updateHandler.HandleAsync(new UpdateTechnician.Command(
            inactive.Value,
            "Ana",
            "Perez",
            "TEC-002",
            false));

        var handler = new ListTechnicians.Handler(context);
        var result = await handler.HandleAsync();

        result.Should().HaveCount(2);
        result.Select(t => t.LastName).Should().ContainInOrder("Perez", "Suarez");
        result.Single(t => t.Id == inactive.Value).IsActive.Should().BeFalse();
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

    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid? UserId => Guid.Parse("00000000-0000-0000-0000-000000000001");
        public string? UserName => "tester";
        public Guid? ProfessionalId => null;
        public IReadOnlyList<string> Roles => ["Admin"];
    }
}
