namespace MediCore.Application.Abstractions;

/// <summary>
/// Stores and retrieves study file bytes. Implementations own the physical location;
/// callers reference files by an opaque provider-relative path that must never escape
/// the configured storage root.
/// </summary>
public interface IStudyFileStorage
{
    Task SaveAsync(string relativePath, Stream content, CancellationToken cancellationToken = default);

    Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default);

    Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default);
}
