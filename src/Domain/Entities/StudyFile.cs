using MediCore.Domain.Common;

namespace MediCore.Domain.Entities;

/// <summary>
/// One binary result attached to a study. The actual bytes live in the configured study
/// file storage (<see cref="StoragePath"/> is an opaque, storage-provider-relative key);
/// only its metadata is persisted in the database.
/// </summary>
public class StudyFile : AuditableEntity<Guid>
{
    public StudyFile(Guid id) : base(id)
    {
    }

    public StudyFile() : base(default)
    {
    }

    public Guid StudyId { get; set; }

    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string StoragePath { get; set; } = string.Empty;
}
