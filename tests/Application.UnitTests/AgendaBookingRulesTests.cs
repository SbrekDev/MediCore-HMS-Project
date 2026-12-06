using FluentAssertions;
using MediCore.Application.Abstractions;
using MediCore.Application.Agendas;
using MediCore.Domain.Entities;
using MediCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCore.Application.UnitTests;

public class AgendaBookingRulesTests
{
    private static async Task<(AppDbContext Context, Professional Professional, Insurer Insurer)> CreateContextAsync(string databaseName)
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

        var insurer = new Insurer(Guid.NewGuid())
        {
            Name = "Swiss Medical",
            Type = InsurerType.ObraSocial,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = Guid.Empty,
            ModifiedAt = DateTimeOffset.UtcNow,
            ModifiedBy = Guid.Empty
        };

        context.Professionals.Add(professional);
        context.Insurers.Add(insurer);
        await context.SaveChangesAsync();
        return (context, professional, insurer);
    }

    [Fact]
    public async Task UpdateAgenda_persists_insurer_daily_cap_rule()
    {
        var (context, professional, insurer) = await CreateContextAsync("RulesPersist");
        await using var _ = context;
        var handler = new UpdateAgenda.Handler(context, new TestCurrentUserService());

        var result = await handler.HandleAsync(new UpdateAgenda.Command(
            professional.Id,
            2,
            [],
            null,
            [new UpdateAgenda.AgendaBookingRuleRequest(
                "InsurerDailyCap",
                insurer.Id,
                3,
                null,
                null)]));

        result.IsSuccess.Should().BeTrue();
        var agenda = await context.Agendas
            .Include(a => a.Rules)
            .SingleAsync(a => a.ProfessionalId == professional.Id);
        agenda.Rules.Should().ContainSingle();
        var rule = agenda.Rules.Single();
        rule.RuleType.Should().Be(AgendaBookingRuleType.InsurerDailyCap);
        rule.InsurerId.Should().Be(insurer.Id);
        rule.MaxPerDay.Should().Be(3);
    }

    [Fact]
    public async Task GetAgenda_returns_rules()
    {
        var (context, professional, insurer) = await CreateContextAsync("RulesRead");
        await using var _ = context;
        var updateHandler = new UpdateAgenda.Handler(context, new TestCurrentUserService());
        await updateHandler.HandleAsync(new UpdateAgenda.Command(
            professional.Id,
            0,
            [],
            null,
            [new UpdateAgenda.AgendaBookingRuleRequest(
                "InsurerDailyCap",
                insurer.Id,
                5,
                null,
                null)]));

        var getHandler = new GetAgenda.Handler(context);
        var result = await getHandler.HandleAsync(new GetAgenda.Query(professional.Id));

        result.IsSuccess.Should().BeTrue();
        result.Value.Rules.Should().ContainSingle();
        result.Value.Rules.Single().InsurerId.Should().Be(insurer.Id);
        result.Value.Rules.Single().MaxPerDay.Should().Be(5);
    }

    [Fact]
    public async Task UpdateAgenda_rejects_insurer_daily_cap_without_insurer()
    {
        var (context, professional, _) = await CreateContextAsync("RulesNoInsurer");
        await using var _ = context;
        var handler = new UpdateAgenda.Handler(context, new TestCurrentUserService());

        var result = await handler.HandleAsync(new UpdateAgenda.Command(
            professional.Id,
            0,
            [],
            null,
            [new UpdateAgenda.AgendaBookingRuleRequest(
                "InsurerDailyCap",
                null,
                3,
                null,
                null)]));

        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Agenda.RuleInsurerRequired");
        (await context.AgendaBookingRules.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task UpdateAgenda_rejects_rule_without_max_per_day()
    {
        var (context, professional, insurer) = await CreateContextAsync("RulesNoMax");
        await using var _ = context;
        var handler = new UpdateAgenda.Handler(context, new TestCurrentUserService());

        var result = await handler.HandleAsync(new UpdateAgenda.Command(
            professional.Id,
            0,
            [],
            null,
            [new UpdateAgenda.AgendaBookingRuleRequest(
                "InsurerDailyCap",
                insurer.Id,
                null,
                null,
                null)]));

        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Agenda.RuleMaxPerDayRequired");
    }

    [Fact]
    public async Task UpdateAgenda_rejects_time_block_with_invalid_window()
    {
        var (context, professional, _) = await CreateContextAsync("RulesBadWindow");
        await using var _ = context;
        var handler = new UpdateAgenda.Handler(context, new TestCurrentUserService());

        var result = await handler.HandleAsync(new UpdateAgenda.Command(
            professional.Id,
            0,
            [],
            null,
            [new UpdateAgenda.AgendaBookingRuleRequest(
                "FirstTimeTimeBlock",
                null,
                null,
                new TimeOnly(18, 0),
                new TimeOnly(14, 0))]));

        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Agenda.RuleWindowInvalid");
    }

    [Fact]
    public async Task UpdateAgenda_persists_insurer_time_block_rule()
    {
        var (context, professional, insurer) = await CreateContextAsync("RulesInsurerTimeBlock");
        await using var _ = context;
        var handler = new UpdateAgenda.Handler(context, new TestCurrentUserService());

        var result = await handler.HandleAsync(new UpdateAgenda.Command(
            professional.Id,
            0,
            [],
            null,
            [new UpdateAgenda.AgendaBookingRuleRequest(
                "InsurerTimeBlock",
                insurer.Id,
                null,
                new TimeOnly(8, 0),
                new TimeOnly(12, 0))]));

        result.IsSuccess.Should().BeTrue();
        var rule = await context.AgendaBookingRules.SingleAsync();
        rule.RuleType.Should().Be(AgendaBookingRuleType.InsurerTimeBlock);
        rule.InsurerId.Should().Be(insurer.Id);
        rule.StartTime.Should().Be(new TimeOnly(8, 0));
        rule.EndTime.Should().Be(new TimeOnly(12, 0));
    }

    [Fact]
    public async Task UpdateAgenda_rejects_insurer_time_block_without_insurer()
    {
        var (context, professional, _) = await CreateContextAsync("RulesInsurerTimeBlockNoInsurer");
        await using var _ = context;
        var handler = new UpdateAgenda.Handler(context, new TestCurrentUserService());

        var result = await handler.HandleAsync(new UpdateAgenda.Command(
            professional.Id,
            0,
            [],
            null,
            [new UpdateAgenda.AgendaBookingRuleRequest(
                "InsurerTimeBlock",
                null,
                null,
                new TimeOnly(8, 0),
                new TimeOnly(12, 0))]));

        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Agenda.RuleInsurerRequired");
    }

    [Fact]
    public async Task UpdateAgenda_rejects_insurer_time_block_with_invalid_window()
    {
        var (context, professional, insurer) = await CreateContextAsync("RulesInsurerTimeBlockBadWindow");
        await using var _ = context;
        var handler = new UpdateAgenda.Handler(context, new TestCurrentUserService());

        var result = await handler.HandleAsync(new UpdateAgenda.Command(
            professional.Id,
            0,
            [],
            null,
            [new UpdateAgenda.AgendaBookingRuleRequest(
                "InsurerTimeBlock",
                insurer.Id,
                null,
                new TimeOnly(18, 0),
                new TimeOnly(14, 0))]));

        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Agenda.RuleWindowInvalid");
    }

    [Fact]
    public async Task UpdateAgenda_replaces_existing_rules()
    {
        var (context, professional, insurer) = await CreateContextAsync("RulesReplace");
        await using var _ = context;
        var handler = new UpdateAgenda.Handler(context, new TestCurrentUserService());

        await handler.HandleAsync(new UpdateAgenda.Command(
            professional.Id,
            0,
            [],
            null,
            [new UpdateAgenda.AgendaBookingRuleRequest(
                "InsurerDailyCap",
                insurer.Id,
                3,
                null,
                null)]));

        var result = await handler.HandleAsync(new UpdateAgenda.Command(
            professional.Id,
            0,
            [],
            null,
            [new UpdateAgenda.AgendaBookingRuleRequest(
                "FirstTimeDailyCap",
                null,
                2,
                null,
                null)]));

        result.IsSuccess.Should().BeTrue();
        var agenda = await context.Agendas
            .Include(a => a.Rules)
            .SingleAsync(a => a.ProfessionalId == professional.Id);
        agenda.Rules.Should().ContainSingle();
        agenda.Rules.Single().RuleType.Should().Be(AgendaBookingRuleType.FirstTimeDailyCap);
        agenda.Rules.Single().MaxPerDay.Should().Be(2);
    }

    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid? UserId => Guid.Parse("00000000-0000-0000-0000-000000000001");
        public string? UserName => "tester";
        public Guid? ProfessionalId => null;
        public IReadOnlyList<string> Roles => ["Admin"];
    }
}
