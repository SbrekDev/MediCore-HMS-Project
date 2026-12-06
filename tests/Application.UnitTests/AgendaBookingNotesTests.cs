using FluentAssertions;
using MediCore.Application.Abstractions;
using MediCore.Application.Agendas;
using MediCore.Domain.Entities;
using MediCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCore.Application.UnitTests;

public class AgendaBookingNotesTests
{
    private static async Task<(AppDbContext Context, Professional Professional)> CreateContextAsync(string databaseName)
    {
        var services = new ServiceCollection();
        services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(databaseName));
        var provider = services.BuildServiceProvider();
        var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await context.Database.EnsureCreatedAsync();

        var professional = new Professional(Guid.NewGuid())
        {
            FirstName = "Ana",
            LastName = "Demo",
            NationalLicenseMN = "MN-DEMO-0001",
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = Guid.Empty,
            ModifiedAt = DateTimeOffset.UtcNow,
            ModifiedBy = Guid.Empty
        };

        context.Professionals.Add(professional);
        await context.SaveChangesAsync();
        return (context, professional);
    }

    [Fact]
    public async Task UpdateAgenda_persists_booking_notes()
    {
        var (context, professional) = await CreateContextAsync("AgendaNotesPersist");
        await using var _ = context;
        var handler = new UpdateAgenda.Handler(context, new TestCurrentUserService());

        var result = await handler.HandleAsync(new UpdateAgenda.Command(
            professional.Id,
            2,
            [],
            "Solo 3 pacientes de Swiss Medical por día"));

        result.IsSuccess.Should().BeTrue();
        var agenda = await context.Agendas.SingleAsync(a => a.ProfessionalId == professional.Id);
        agenda.BookingNotes.Should().Be("Solo 3 pacientes de Swiss Medical por día");
    }

    [Fact]
    public async Task GetAgenda_returns_booking_notes_for_reception_staff()
    {
        var (context, professional) = await CreateContextAsync("AgendaNotesRead");
        await using var _ = context;
        var updateHandler = new UpdateAgenda.Handler(context, new TestCurrentUserService());
        await updateHandler.HandleAsync(new UpdateAgenda.Command(
            professional.Id,
            0,
            [],
            "Solo 3 pacientes de Swiss Medical por día"));

        var getHandler = new GetAgenda.Handler(context);
        var result = await getHandler.HandleAsync(new GetAgenda.Query(professional.Id));

        result.IsSuccess.Should().BeTrue();
        result.Value.BookingNotes.Should().Be("Solo 3 pacientes de Swiss Medical por día");
    }

    [Fact]
    public async Task UpdateAgenda_rejects_booking_notes_longer_than_1000_characters()
    {
        var (context, professional) = await CreateContextAsync("AgendaNotesTooLong");
        await using var _ = context;
        var handler = new UpdateAgenda.Handler(context, new TestCurrentUserService());

        var result = await handler.HandleAsync(new UpdateAgenda.Command(
            professional.Id,
            0,
            [],
            new string('x', 1001)));

        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Agenda.BookingNotesTooLong");
        (await context.Agendas.CountAsync()).Should().Be(0);
    }

    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid? UserId => Guid.Parse("00000000-0000-0000-0000-000000000001");
        public string? UserName => "tester";
        public Guid? ProfessionalId => null;
        public IReadOnlyList<string> Roles => ["Admin"];
    }
}
