using MediCore.Api.Authorization;
using MediCore.Application.Agendas;
using Microsoft.AspNetCore.Authorization;

namespace MediCore.Api.Endpoints;

public static class AgendaEndpoints
{
    public static IEndpointRouteBuilder MapAgendaEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/professionals");

        group.MapPut("/{id:guid}/agenda", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            Guid id,
            UpdateAgendaRequest request,
            UpdateAgenda.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new UpdateAgenda.Command(
                    id,
                    request.MaxSobreturnosPerDay,
                    request.Blocks.Select(b => new UpdateAgenda.AvailabilityBlockRequest(
                        Enum.Parse<DayOfWeek>(b.DayOfWeek, true),
                        TimeOnly.Parse(b.Start),
                        TimeOnly.Parse(b.End))).ToList(),
                    request.BookingNotes,
                    MapRules(request.Rules)),
                cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapPost("/{id:guid}/agenda/exceptions", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            Guid id,
            CreateAgendaExceptionRequest request,
            CreateAgendaException.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new CreateAgendaException.Command(
                    id,
                    DateOnly.Parse(request.Date),
                    ParseOptionalTime(request.Start),
                    ParseOptionalTime(request.End),
                    request.Reason),
                cancellationToken);

            return result.IsSuccess
                ? Results.Created($"/api/professionals/{id}/agenda/exceptions/{result.Value}", result.Value)
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapDelete("/{id:guid}/agenda/exceptions/{exceptionId:guid}", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            Guid id,
            Guid exceptionId,
            DeleteAgendaException.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new DeleteAgendaException.Command(id, exceptionId),
                cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapGet("/{id:guid}/agenda", [Authorize(Policy = AuthorizationPolicies.ReceptionStaff)] async (
            Guid id,
            GetAgenda.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetAgenda.Query(id), cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapGet("/{id:guid}/availability", [Authorize(Policy = AuthorizationPolicies.ClinicalStaff)] async (
            Guid id,
            DateOnly date,
            GetAvailability.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new GetAvailability.Query(id, date),
                cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        return app;
    }

    private static TimeOnly? ParseOptionalTime(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : TimeOnly.Parse(value);
    }

    private static List<UpdateAgenda.AgendaBookingRuleRequest>? MapRules(
        IReadOnlyList<AgendaBookingRuleInput>? rules)
    {
        if (rules is null || rules.Count == 0)
        {
            return null;
        }

        return rules.Select(r => new UpdateAgenda.AgendaBookingRuleRequest(
            r.RuleType,
            r.InsurerId,
            r.MaxPerDay,
            ParseOptionalTime(r.StartTime),
            ParseOptionalTime(r.EndTime))).ToList();
    }

    private static IResult MapErrorResult(string code, string message)
    {
        return code switch
        {
            "Professional.NotFound" => Results.NotFound(new { code, message }),
            "AgendaException.NotFound" => Results.NotFound(new { code, message }),
            "AgendaException.DuplicateDate" => Results.Conflict(new { code, message }),
            _ => Results.BadRequest(new { code, message })
        };
    }
}

public sealed record AvailabilityBlockRequest(string DayOfWeek, string Start, string End);

public sealed record UpdateAgendaRequest(
    int MaxSobreturnosPerDay,
    IReadOnlyList<AvailabilityBlockRequest> Blocks,
    string? BookingNotes = null,
    IReadOnlyList<AgendaBookingRuleInput>? Rules = null);

public sealed record AgendaBookingRuleInput(
    string RuleType,
    Guid? InsurerId,
    int? MaxPerDay,
    string? StartTime,
    string? EndTime);

public sealed record CreateAgendaExceptionRequest(string Date, string? Start, string? End, string Reason);
