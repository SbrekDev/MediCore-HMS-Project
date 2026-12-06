using MediCore.Application.Insurers;

namespace MediCore.Api.Endpoints;

public static class InsurerEndpoints
{
    public static IEndpointRouteBuilder MapInsurerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/insurers");

        group.MapGet("/", async (
            ListInsurers.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var insurers = await handler.HandleAsync(cancellationToken);
            return Results.Ok(insurers);
        });

        return app;
    }
}
