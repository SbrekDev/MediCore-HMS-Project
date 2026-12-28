using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Entities;
using MediCore.Domain.Enums;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Studies;

public static class CreateStudy
{
    public sealed record FileInput(
        string FileName,
        string ContentType,
        long Length,
        Stream Content);

    public sealed record Command(
        Guid PatientId,
        string Title,
        string? Description,
        DateTimeOffset StudyDate,
        StudyStatus Status,
        IReadOnlyList<FileInput> Files);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;
        private readonly IStudyFileStorage _storage;
        private readonly ICurrentUserService _currentUserService;

        public Handler(
            IApplicationDbContext context,
            IStudyFileStorage storage,
            ICurrentUserService currentUserService)
        {
            _context = context;
            _storage = storage;
            _currentUserService = currentUserService;
        }

        public async Task<Result<Guid>> HandleAsync(Command command, CancellationToken cancellationToken = default)
        {
            var validationError = Validate(command);
            if (validationError is not null)
            {
                return Result<Guid>.Failure(validationError);
            }

            var patientExists = await _context.Patients
                .AnyAsync(p => p.Id == command.PatientId, cancellationToken);
            if (!patientExists)
            {
                return Result<Guid>.Failure(DomainError.NotFound(
                    "Study.PatientNotFound",
                    $"Patient '{command.PatientId}' was not found."));
            }

            var now = DateTimeOffset.UtcNow;
            var userId = _currentUserService.UserId ?? Guid.Empty;

            var study = new Study(Guid.NewGuid())
            {
                PatientId = command.PatientId,
                Title = command.Title.Trim(),
                Description = string.IsNullOrWhiteSpace(command.Description) ? null : command.Description.Trim(),
                StudyDate = command.StudyDate,
                Status = command.Status,
                CreatedAt = now,
                CreatedBy = userId,
                ModifiedAt = now,
                ModifiedBy = userId
            };

            foreach (var file in command.Files)
            {
                var fileId = Guid.NewGuid();
                var storagePath = StudyFileRules.StoragePathFor(study.Id, fileId, file.ContentType);

                await _storage.SaveAsync(storagePath, file.Content, cancellationToken);

                study.Files.Add(new StudyFile(fileId)
                {
                    FileName = file.FileName.Trim(),
                    ContentType = file.ContentType,
                    SizeBytes = file.Length,
                    StoragePath = storagePath,
                    CreatedAt = now,
                    CreatedBy = userId,
                    ModifiedAt = now,
                    ModifiedBy = userId
                });
            }

            _context.Studies.Add(study);
            await _context.SaveChangesAsync(cancellationToken);

            return Result<Guid>.Success(study.Id);
        }

        internal static DomainError? Validate(Command command)
        {
            if (command.PatientId == Guid.Empty)
            {
                return DomainError.Validation("Study.PatientRequired", "A patient is required.");
            }

            if (string.IsNullOrWhiteSpace(command.Title))
            {
                return DomainError.Validation("Study.TitleRequired", "A study title is required.");
            }

            if (command.StudyDate == default)
            {
                return DomainError.Validation("Study.StudyDateRequired", "A study date is required.");
            }

            if (command.Files is null || command.Files.Count == 0)
            {
                return DomainError.Validation("Study.FilesRequired", "At least one file is required.");
            }

            foreach (var file in command.Files)
            {
                var fileError = ValidateFile(file);
                if (fileError is not null)
                {
                    return fileError;
                }
            }

            return null;
        }

        internal static DomainError? ValidateFile(FileInput file)
        {
            if (string.IsNullOrWhiteSpace(file.FileName))
            {
                return DomainError.Validation("Study.FileNameRequired", "A file name is required.");
            }

            if (!StudyFileRules.IsAllowed(file.ContentType))
            {
                return DomainError.Validation(
                    "Study.FileTypeNotAllowed",
                    $"Content type '{file.ContentType}' is not allowed.");
            }

            if (file.Length <= 0)
            {
                return DomainError.Validation("Study.FileEmpty", "File content must not be empty.");
            }

            if (file.Length > StudyFileRules.MaxFileSizeBytes)
            {
                return DomainError.Validation(
                    "Study.FileTooLarge",
                    $"File exceeds the maximum size of {StudyFileRules.MaxFileSizeBytes} bytes.");
            }

            return null;
        }
    }
}
