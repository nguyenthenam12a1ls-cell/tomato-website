using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface IUserService
{
    Task<string> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<string> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<string> HandleGoogleLoginAsync(GoogleUserProfilePayload payload, CancellationToken ct = default);
    Task<AdminDataDto> GetAdminDataAsync(int userId, CancellationToken ct = default);
    Task<UserProfileDto> GetProfileAsync(int userId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<string, object?>> UpdateProfileAsync(int userId, UpdateProfileRequest request, UploadedFilePayload? avatarFile, CancellationToken ct = default);
    Task ForgotPasswordAsync(ForgotPasswordRequest request, string frontendBaseUrl, CancellationToken ct = default);
    Task ResetPasswordAsync(string token, string newPassword, CancellationToken ct = default);
    Task ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken ct = default);
}
