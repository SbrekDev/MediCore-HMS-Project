using MediCore.Api.Authorization;
using MediCore.Application.Technicians;
using Microsoft.AspNetCore.Authorization;

namespace MediCore.Api.Endpoints;

public static class TechnicianEndpoints
{
    public static IEndpointRouteBuilder MapTechnicianEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/technicians");

        group.MapGet("/", [Authorize(Policy = AuthorizationPolicies.ReceptionStaff)] async (
            ListTechnicians.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var technicians = await handler.HandleAsync(cancellationToken);
            return Results.Ok(technicians);
        });

        group.MapPost("/", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            CreateTechnician.Command command,
            CreateTechnician.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(command, cancellationToken);
            return result.IsSuccess
                ? Results.Created($"/api/technicians/{result.Value}", new { technicianId = result.Value })
                : Results.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
        });

        group.MapPut("/{id:guid}", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            Guid id,
            UpdateTechnicianRequest request,
            UpdateTechnician.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new UpdateTechnician.Command(
                    id,
                    request.FirstName,
                    request.LastName,
                    request.RegistrationNumber,
                    request.IsActive),
                cancellationToken);

            if (result.IsSuccess)
            {
                return Results.NoContent();
            }

            return result.Error.Code == "Technician.NotFound"
                ? Results.NotFound(new { code = result.Error.Code, message = result.Error.Message })
                : Results.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
        });

        return app;
    }
}

public sealed record UpdateTechnicianRequest(
    string FirstName,
    string LastName,
    string? RegistrationNumber,
    bool IsActive);
