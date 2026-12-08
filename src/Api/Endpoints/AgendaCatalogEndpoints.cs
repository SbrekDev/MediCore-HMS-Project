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
            GetAgendaAvailability.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetAgendaAvailability.Query(id, date), cancellationToken);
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

        return app;
    }

    private static IResult MapErrorResult(string code, string message)
    {
        return code switch
        {
            "Agenda.NotFound" or "Service.NotFound" => Results.NotFound(new { code, message }),
            "Agenda.HasAppointments" or "Service.HasAppointments" => Results.Conflict(new { code, message }),
            _ => Results.BadRequest(new { code, message })
        };
    }
}

public sealed record UpdateCatalogAgendaRequest(string Name, string? Description, bool IsActive);

public sealed record CreateServiceRequest(string Name, string? ResourceName, int DefaultDurationMinutes);

public sealed record UpdateServiceRequest(string Name, string? ResourceName, int DefaultDurationMinutes, bool IsActive);
