namespace Tomato.Application.DTOs.Requests;

public sealed record ActorContext(int? UserId, string Role);

public sealed record UploadedFilePayload(Stream Content, string FileName);
