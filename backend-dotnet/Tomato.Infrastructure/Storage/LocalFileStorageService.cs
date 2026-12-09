using Tomato.Application.Interfaces.ExternalServices;

namespace Tomato.Infrastructure.Storage;

public sealed class LocalFileStorageService : IFileStorageService
{
    public string ReadRootPath { get; }
    public string WriteRootPath { get; }

    public LocalFileStorageService(string readRootPath, string? writeRootPath = null)
    {
        ReadRootPath = Path.GetFullPath(readRootPath);
        WriteRootPath = Path.GetFullPath(string.IsNullOrWhiteSpace(writeRootPath) ? readRootPath : writeRootPath);
        Directory.CreateDirectory(WriteRootPath);
    }

    public async Task<string> SaveFileAsync(Stream content, string originalFileName, string? subFolder = null, CancellationToken ct = default)
    {
        var safeOriginal = Path.GetFileName(originalFileName);
        var filename = $"{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}-{safeOriginal}";
        var targetDir = string.IsNullOrWhiteSpace(subFolder) ? WriteRootPath : Path.Combine(WriteRootPath, subFolder);
        Directory.CreateDirectory(targetDir);

        var fullPath = Path.Combine(targetDir, filename);
        await using var fileStream = File.Create(fullPath);
        await content.CopyToAsync(fileStream, ct);
        return filename;
    }

    public bool DeleteFile(string filename)
    {
        var safeName = Path.GetFileName(filename);
        if (string.IsNullOrWhiteSpace(safeName))
        {
            return false;
        }

        // Only delete inside WriteRootPath during parallel migration to avoid mutating shared Node assets
        var candidate = Path.Combine(WriteRootPath, safeName);
        if (!File.Exists(candidate))
        {
            return false;
        }
        File.Delete(candidate);
        return true;
    }

    public bool FileExists(string filename)
    {
        var safeName = Path.GetFileName(filename);
        if (string.IsNullOrWhiteSpace(safeName))
        {
            return false;
        }
        return File.Exists(Path.Combine(WriteRootPath, safeName)) || File.Exists(Path.Combine(ReadRootPath, safeName));
    }

    public IReadOnlyList<StoredFileInfo> ListFiles()
    {
        var dirs = new[] { ReadRootPath, WriteRootPath }.Distinct(StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var results = new List<StoredFileInfo>();

        foreach (var dir in dirs)
        {
            if (!Directory.Exists(dir))
            {
                continue;
            }
            foreach (var path in Directory.EnumerateFiles(dir))
            {
                var info = new FileInfo(path);
                if (seen.Add(info.Name))
                {
                    var storedFileInfo = new StoredFileInfo(info.Name, info.Length, info.LastWriteTimeUtc);
                    results.Add(storedFileInfo);
                }
            }
        }

        return results.OrderBy(x => x.Filename).ToList();
    }
}
