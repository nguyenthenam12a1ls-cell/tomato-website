using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.ExternalServices;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Exceptions;

namespace Tomato.Application.Services.Implementations;

public sealed class MediaService : IMediaService
{
    private readonly IFileStorageService _fileStorage;
    private readonly IAdminRepository _adminRepository;
    private readonly IAuditLogRepository _auditLogRepository;

    public MediaService(
        IFileStorageService fileStorage,
        IAdminRepository adminRepository,
        IAuditLogRepository auditLogRepository)
    {
        _fileStorage = fileStorage;
        _adminRepository = adminRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<IReadOnlyList<MediaFileItemDto>> ListFilesAsync(CancellationToken ct = default)
    {
        var files = _fileStorage.ListFiles();
        var refs = await _adminRepository.CollectMediaReferencesAsync(ct);

        return files
            .Where(f => !f.Filename.StartsWith('.'))
            .OrderByDescending(f => f.LastModifiedUtc)
            .Select(f =>
            {
                var usedBy = refs.TryGetValue(f.Filename, out var list) ? (IReadOnlyList<string>)list : [];
                return new MediaFileItemDto(f.Filename, f.SizeBytes, f.LastModifiedUtc, usedBy, usedBy.Count == 0);
            })
            .ToList();
    }

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif"
    };

    public async Task<MediaUploadResultDto> UploadMediaAsync(UploadedFilePayload? file, ActorContext actor, CancellationToken ct = default)
    {
        if (file is null)
        {
            throw new BusinessRuleException("Vui lòng chọn file ảnh để tải lên");
        }

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
        {
            throw new BusinessRuleException("Chỉ chấp nhận file ảnh định dạng JPG, JPEG, PNG, WEBP hoặc GIF");
        }

        var sizeBytes = file.Content.CanSeek ? file.Content.Length : 0;
        var saved = await _fileStorage.SaveFileAsync(file.Content, file.FileName, null, ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "MEDIA_UPLOAD",
            "MediaAsset",
            saved,
            new { size = sizeBytes },
            ct);

        return new MediaUploadResultDto(saved, sizeBytes);
    }

    public async Task<MediaDeleteResultDto> DeleteMediaFileAsync(string filename, bool force, ActorContext actor, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(filename) ||
            filename.Contains('/') ||
            filename.Contains('\\') ||
            filename.Contains(".."))
        {
            throw new BusinessRuleException("Tên file không hợp lệ");
        }

        var safeName = Path.GetFileName(filename.Trim());
        if (string.IsNullOrWhiteSpace(safeName) || !_fileStorage.FileExists(safeName))
        {
            throw new EntityNotFoundException("Không tìm thấy file trong thư viện Media");
        }

        if (!force)
        {
            var refs = await _adminRepository.CollectMediaReferencesAsync(ct);
            if (refs.TryGetValue(safeName, out var usedBy) && usedBy.Count > 0)
            {
                throw new ConflictException($"File đang được sử dụng bởi: {string.Join(", ", usedBy.Take(3))}");
            }
        }

        var deleted = _fileStorage.DeleteFile(safeName);
        if (!deleted)
        {
            throw new EntityNotFoundException("Không tìm thấy file trong thư mục lưu trữ ghi được");
        }

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "MEDIA_DELETE",
            "MediaAsset",
            safeName,
            new { force },
            ct);

        return new MediaDeleteResultDto(safeName);
    }
}
