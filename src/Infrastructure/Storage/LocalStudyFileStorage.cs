using MediCore.Application.Abstractions;

namespace MediCore.Infrastructure.Storage;

/// <summary>
/// Local filesystem implementation of study file storage. All paths are resolved against a
/// fixed root and rejected if they escape it, so a tampered relative path can never write
/// or read outside the configured directory.
/// </summary>
public sealed class LocalStudyFileStorage : IStudyFileStorage
{
    private const int BufferSize = 81920;

    private readonly string _rootFullPath;

    public LocalStudyFileStorage(string rootPath)
    {
        _rootFullPath = Path.GetFullPath(rootPath);
        Directory.CreateDirectory(_rootFullPath);
    }

    public async Task SaveAsync(
        string relativePath,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveSafePath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        await using var file = new FileStream(
            fullPath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            BufferSize,
            useAsync: true);

        await content.CopyToAsync(file, cancellationToken);
    }

    public Task<Stream> OpenReadAsync(
        string relativePath,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveSafePath(relativePath);
        var stream = new FileStream(
            fullPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            BufferSize,
            useAsync: true);

        return Task.FromResult<Stream>(stream);
    }

    public Task DeleteAsync(
        string relativePath,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveSafePath(relativePath);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    private string ResolveSafePath(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            throw new ArgumentException("Storage path is required.", nameof(relativePath));
        }

        var fullPath = Path.GetFullPath(Path.Combine(_rootFullPath, relativePath));
        var rootPrefix = _rootFullPath.EndsWith(Path.DirectorySeparatorChar)
            ? _rootFullPath
            : _rootFullPath + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Storage path escapes the configured root.",
                nameof(relativePath));
        }

        return fullPath;
    }
}
