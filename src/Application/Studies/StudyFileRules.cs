namespace MediCore.Application.Studies;

/// <summary>
/// Shared rules for study files: the accepted content types, the per-file size ceiling, and
/// the deterministic, provider-relative storage key derived from study, file and type.
/// </summary>
public static class StudyFileRules
{
    public const long MaxFileSizeBytes = 25 * 1024 * 1024;

    private static readonly IReadOnlyDictionary<string, string> Extensions =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["image/jpeg"] = ".jpg",
            ["image/png"] = ".png",
            ["application/pdf"] = ".pdf",
            ["text/plain"] = ".txt"
        };

    public static bool IsAllowed(string contentType) => Extensions.ContainsKey(contentType);

    public static string? ExtensionFor(string contentType) =>
        Extensions.TryGetValue(contentType, out var extension) ? extension : null;

    public static string StoragePathFor(Guid studyId, Guid fileId, string contentType) =>
        $"{studyId:N}/{fileId:N}{ExtensionFor(contentType)}";
}
