using MediCore.Api.Authorization;
using MediCore.Application.Abstractions;
using MediCore.Application.Studies;
using MediCore.Domain.Enums;
using Microsoft.AspNetCore.Authorization;

namespace MediCore.Api.Endpoints;

public static class StudyEndpoints
{
    public static IEndpointRouteBuilder MapStudyEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/studies");

        group.MapPost("/", [Authorize(Policy = AuthorizationPolicies.ClinicalRecords)] async (
            HttpRequest request,
            CreateStudy.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var form = await request.ReadFormAsync(cancellationToken);

            Guid.TryParse(form["patientId"], out var patientId);
            DateTimeOffset.TryParse(form["studyDate"], out var studyDate);
            Enum.TryParse<StudyStatus>(form["status"], ignoreCase: true, out var status);

            var files = form.Files
                .Select(f => new CreateStudy.FileInput(f.FileName, f.ContentType, f.Length, f.OpenReadStream()))
                .ToList();

            var result = await handler.HandleAsync(
                new CreateStudy.Command(
                    patientId,
                    form["title"].ToString(),
                    string.IsNullOrWhiteSpace(form["description"]) ? null : form["description"].ToString(),
                    studyDate,
                    status,
                    files),
                cancellationToken);

            return result.IsSuccess
                ? Results.Created($"/api/studies/{result.Value}", new { studyId = result.Value })
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapPost("/{studyId:guid}/files", [Authorize(Policy = AuthorizationPolicies.ClinicalRecords)] async (
            Guid studyId,
            HttpRequest request,
            AddStudyFiles.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var form = await request.ReadFormAsync(cancellationToken);

            var files = form.Files
                .Select(f => new CreateStudy.FileInput(f.FileName, f.ContentType, f.Length, f.OpenReadStream()))
                .ToList();

            var result = await handler.HandleAsync(
                new AddStudyFiles.Command(studyId, files),
                cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapGet("/", [Authorize(Policy = AuthorizationPolicies.ClinicalRecords)] async (
            Guid patientId,
            ListStudies.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var studies = await handler.HandleAsync(patientId, cancellationToken);
            return Results.Ok(studies);
        });

        group.MapGet("/{studyId:guid}/files/{fileId:guid}", [Authorize(Policy = AuthorizationPolicies.ClinicalRecords)] async (
            Guid studyId,
            Guid fileId,
            GetStudyFile.Handler handler,
            IStudyFileStorage storage,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(studyId, fileId, cancellationToken);
            if (result.IsFailure)
            {
                return MapErrorResult(result.Error.Code, result.Error.Message);
            }

            var stream = await storage.OpenReadAsync(result.Value.StoragePath, cancellationToken);
            return Results.Stream(stream, result.Value.ContentType);
        });

        group.MapGet("/{studyId:guid}", [Authorize(Policy = AuthorizationPolicies.ClinicalRecords)] async (
            Guid studyId,
            GetStudy.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(studyId, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapPut("/{studyId:guid}", [Authorize(Policy = AuthorizationPolicies.ClinicalRecords)] async (
            Guid studyId,
            StudyUpdateRequest request,
            UpdateStudy.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new UpdateStudy.Command(
                    studyId,
                    request.Title,
                    request.Description,
                    request.StudyDate,
                    request.Status),
                cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : MapErrorResult(result.Error.Code, result.Error.Message);
        });

        group.MapDelete("/{studyId:guid}", [Authorize(Policy = AuthorizationPolicies.AdminOnly)] async (
            Guid studyId,
            DeleteStudy.Handler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new DeleteStudy.Command(studyId), cancellationToken);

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
            "Study.PatientNotFound" or "Study.NotFound" or "StudyFile.NotFound" =>
                Results.NotFound(new { code, message }),
            _ => Results.BadRequest(new { code, message })
        };
    }
}

public sealed record StudyUpdateRequest(
    string Title,
    string? Description,
    DateTimeOffset StudyDate,
    StudyStatus Status);
