using FluentAssertions;
using MediCore.Application.Abstractions;
using MediCore.Infrastructure.Storage;

namespace MediCore.Api.IntegrationTests;

public class LocalStudyFileStorageTests
{
    [Fact]
    public async Task Saves_opens_and_deletes_a_file()
    {
        var root = CreateTempRoot();
        try
        {
            var storage = new LocalStudyFileStorage(root);
            var bytes = new byte[] { 1, 2, 3, 4, 5 };

            await storage.SaveAsync("abc/def.bin", new MemoryStream(bytes));

            byte[] roundtrip;
            await using (var read = await storage.OpenReadAsync("abc/def.bin"))
            {
                using var ms = new MemoryStream();
                await read.CopyToAsync(ms);
                roundtrip = ms.ToArray();
            }

            roundtrip.Should().Equal(bytes);

            await storage.DeleteAsync("abc/def.bin");

            var openAfterDelete = async () => await storage.OpenReadAsync("abc/def.bin");
            await openAfterDelete.Should().ThrowAsync<FileNotFoundException>();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData("../escape.bin")]
    [InlineData("..\\escape.bin")]
    [InlineData("C:\\absolute.bin")]
    [InlineData("/absolute.bin")]
    public async Task Rejects_paths_that_escape_the_root(string relativePath)
    {
        var root = CreateTempRoot();
        try
        {
            var storage = new LocalStudyFileStorage(root);

            var act = async () => await storage.SaveAsync(relativePath, new MemoryStream(new byte[] { 1 }));

            await act.Should().ThrowAsync<ArgumentException>();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static string CreateTempRoot() =>
        Path.Combine(Path.GetTempPath(), "medicore-studies", Guid.NewGuid().ToString("N"));
}
