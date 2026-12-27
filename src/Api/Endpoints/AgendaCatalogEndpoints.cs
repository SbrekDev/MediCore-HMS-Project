using MediCore.Api.Authorization;
using MediCore.Application.Agendas;
using Microsoft.AspNetCore.Authorization;

namespace MediCore.Api.Endpoints;

public static class AgendaCatalogEndpoints
{
    public static IEndpointRouteBuilder MapAgendaCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/agendas");

        group.MapGet("/", [Authorize(Policy = AuthorizationPolicies.ReceptionStaff)] async (
            ListAgendas.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapGet("/{id:guid}", [Authorize(Policy = AuthorizationPolicies.ReceptionStaff)] async (
            Guid id,
            GetCatalogAgenda.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetCatalogAgenda.Query(id), cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapGet("/{id:guid}/availability", [Authorize(Policy = AuthorizationPolicies.ReceptionStaff)] async (
            Guid id,
            DateOnly date,
            Guid? professionalId,
            Guid? technicianId,
            GetAgendaAvailability.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new GetAgendaAvailability.Query(id, professionalId, technicianId, date),
                cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapGet("/{id:guid}/performers", [Authorize(Policy = AuthorizationPolicies.ReceptionStaff)] async (
            Guid id,
            ListAgendaPerformers.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new ListAgendaPerformers.Query(id), cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapPost("/", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            CreateAgenda.Command command,
            CreateAgenda.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(command, cancellationToken);
            return result.IsSuccess
                ? Results.Created($"/api/agendas/{result.Value}", new { agendaId = result.Value })
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapPut("/{id:guid}", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            Guid id,
            UpdateCatalogAgendaRequest request,
            UpdateCatalogAgenda.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new UpdateCatalogAgenda.Command(id, request.Name, request.Description, request.IsActive),
                cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapDelete("/{id:guid}", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            Guid id,
            DeleteAgenda.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new DeleteAgenda.Command(id), cancellationToken);
            return result.IsSuccess
                ? Results.NoContent()
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapGet("/{id:guid}/services", [Authorize(Policy = AuthorizationPolicies.ReceptionStaff)] async (
            Guid id,
            ListServices.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new ListServices.Query(id), cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapPost("/{id:guid}/services", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            Guid id,
            CreateServiceRequest request,
            CreateService.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new CreateService.Command(id, request.Name, request.ResourceName, request.DefaultDurationMinutes),
                cancellationToken);

            return result.IsSuccess
                ? Results.Created($"/api/agendas/{id}/services/{result.Value}", new { serviceId = result.Value })
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapPut("/{id:guid}/services/{serviceId:guid}", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            Guid id,
            Guid serviceId,
            UpdateServiceRequest request,
            UpdateService.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new UpdateService.Command(id, serviceId, request.Name, request.ResourceName, request.DefaultDurationMinutes, request.IsActive),
                cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapDelete("/{id:guid}/services/{serviceId:guid}", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            Guid id,
            Guid serviceId,
            DeleteService.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new DeleteService.Command(id, serviceId), cancellationToken);
            return result.IsSuccess
                ? Results.NoContent()
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapPost("/{id:guid}/professionals", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            Guid id,
            AssignProfessionalRequest request,
            AssignAgendaProfessional.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new AssignAgendaProfessional.Command(id, request.ProfessionalId, request.ServiceId),
                cancellationToken);

            return result.IsSuccess
                ? Results.Created($"/api/agendas/{id}/professionals/{request.ProfessionalId}", new { membershipId = result.Value })
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapDelete("/{id:guid}/professionals/{professionalId:guid}", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            Guid id,
            Guid professionalId,
            RemoveAgendaProfessional.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new RemoveAgendaProfessional.Command(id, professionalId),
                cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapPost("/{id:guid}/technicians", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            Guid id,
            AssignTechnicianRequest request,
            AssignAgendaTechnician.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new AssignAgendaTechnician.Command(id, request.TechnicianId, request.ServiceId),
                cancellationToken);

            return result.IsSuccess
                ? Results.Created($"/api/agendas/{id}/technicians/{request.TechnicianId}", new { membershipId = result.Value })
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapDelete("/{id:guid}/technicians/{technicianId:guid}", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            Guid id,
            Guid technicianId,
            RemoveAgendaTechnician.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new RemoveAgendaTechnician.Command(id, technicianId),
                cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapPut("/{id:guid}/availability", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            Guid id,
            UpdateCatalogAgendaAvailabilityRequest request,
            UpdateCatalogAgendaAvailability.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new UpdateCatalogAgendaAvailability.Command(
                    id,
                    request.MaxSobreturnosPerDay,
                    request.BookingNotes,
                    MapCatalogRules(request.Rules)),
                cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapPut("/{id:guid}/professionals/{professionalId:guid}/blocks", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            Guid id,
            Guid professionalId,
            UpdatePerformerBlocksRequest request,
            UpdateAgendaProfessionalBlocks.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new UpdateAgendaProfessionalBlocks.Command(
                    id,
                    professionalId,
                    request.Blocks.Select(b => new UpdateAgendaProfessionalBlocks.BlockRequest(
                        Enum.Parse<DayOfWeek>(b.DayOfWeek, true),
                        TimeOnly.Parse(b.Start),
                        TimeOnly.Parse(b.End))).ToList()),
                cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapPut("/{id:guid}/technicians/{technicianId:guid}/blocks", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            Guid id,
            Guid technicianId,
            UpdatePerformerBlocksRequest request,
            UpdateAgendaTechnicianBlocks.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new UpdateAgendaTechnicianBlocks.Command(
                    id,
                    technicianId,
                    request.Blocks.Select(b => new UpdateAgendaTechnicianBlocks.BlockRequest(
                        Enum.Parse<DayOfWeek>(b.DayOfWeek, true),
                        TimeOnly.Parse(b.Start),
                        TimeOnly.Parse(b.End))).ToList()),
                cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapPost("/{id:guid}/exceptions", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            Guid id,
            CreateCatalogAgendaExceptionRequest request,
            CreateCatalogAgendaException.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new CreateCatalogAgendaException.Command(
                    id,
                    DateOnly.Parse(request.Date),
                    ParseOptionalTime(request.Start),
                    ParseOptionalTime(request.End),
                    request.Reason),
                cancellationToken);

            return result.IsSuccess
                ? Results.Created($"/api/agendas/{id}/exceptions/{result.Value}", new { exceptionId = result.Value })
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapDelete("/{id:guid}/exceptions/{exceptionId:guid}", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            Guid id,
            Guid exceptionId,
            DeleteCatalogAgendaException.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new DeleteCatalogAgendaException.Command(id, exceptionId),
                cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        return app;
    }

    private static List<UpdateCatalogAgendaAvailability.AgendaBookingRuleRequest>? MapCatalogRules(
        IReadOnlyList<AgendaBookingRuleInput>? rules)
    {
        if (rules is null || rules.Count == 0)
        {
            return null;
        }

        return rules.Select(r => new UpdateCatalogAgendaAvailability.AgendaBookingRuleRequest(
            r.RuleType,
            r.InsurerId,
            r.MaxPerDay,
            ParseOptionalTime(r.StartTime),
            ParseOptionalTime(r.EndTime))).ToList();
    }

    private static TimeOnly? ParseOptionalTime(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : TimeOnly.Parse(value);
    }

    private static IResult MapErrorResult(string code, string message)
    {
        return code switch
        {
            "Agenda.NotFound" or "Service.NotFound" or "Professional.NotFound" or "Technician.NotFound" or
            "Agenda.ServiceNotFound" or "Agenda.ProfessionalNotAssigned" or "Agenda.TechnicianNotAssigned" or
            "AgendaException.NotFound" =>
                Results.NotFound(new { code, message }),
            "Agenda.HasAppointments" or "Service.HasAppointments" or
            "Agenda.ProfessionalAlreadyAssigned" or "Agenda.TechnicianAlreadyAssigned" or
            "AgendaException.DuplicateDate" =>
                Results.Conflict(new { code, message }),
            _ => Results.BadRequest(new { code, message })
        };
    }
}

public sealed record UpdateCatalogAgendaRequest(string Name, string? Description, bool IsActive);

public sealed record CreateServiceRequest(string Name, string? ResourceName, int DefaultDurationMinutes);

public sealed record UpdateServiceRequest(string Name, string? ResourceName, int DefaultDurationMinutes, bool IsActive);

public sealed record AssignProfessionalRequest(Guid ProfessionalId, Guid? ServiceId);

public sealed record AssignTechnicianRequest(Guid TechnicianId, Guid? ServiceId);

public sealed record UpdateCatalogAgendaAvailabilityRequest(
    int MaxSobreturnosPerDay,
    string? BookingNotes = null,
    IReadOnlyList<AgendaBookingRuleInput>? Rules = null);

public sealed record UpdatePerformerBlocksRequest(IReadOnlyList<AvailabilityBlockRequest> Blocks);

public sealed record CreateCatalogAgendaExceptionRequest(string Date, string? Start, string? End, string Reason);

public sealed record AvailabilityBlockRequest(string DayOfWeek, string Start, string End);

public sealed record AgendaBookingRuleInput(
    string RuleType,
    Guid? InsurerId,
    int? MaxPerDay,
    string? StartTime,
    string? EndTime);
