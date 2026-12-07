namespace Tomato.Application.Interfaces.ExternalServices;

public sealed record StoredFileInfo(string Filename, long SizeBytes, DateTime LastModifiedUtc);

public interface IFileStorageService
{
    Task<string> SaveFileAsync(Stream content, string originalFileName, string? subFolder = null, CancellationToken ct = default);
    bool DeleteFile(string filename);
    bool FileExists(string filename);
    IReadOnlyList<StoredFileInfo> ListFiles();
}
