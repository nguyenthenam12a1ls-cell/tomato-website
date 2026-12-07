using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface IMediaService
{
    Task<IReadOnlyList<MediaFileItemDto>> ListFilesAsync(CancellationToken ct = default);
    Task<MediaUploadResultDto> UploadMediaAsync(UploadedFilePayload? file, ActorContext actor, CancellationToken ct = default);
    Task<MediaDeleteResultDto> DeleteMediaFileAsync(string filename, bool force, ActorContext actor, CancellationToken ct = default);
}
