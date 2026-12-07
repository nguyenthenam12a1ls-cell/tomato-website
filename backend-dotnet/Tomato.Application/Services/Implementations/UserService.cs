using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.ExternalServices;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Mappings;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;

namespace Tomato.Application.Services.Implementations;

public sealed class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IEmailClient _emailClient;
    private readonly IFileStorageService _fileStorage;

    public UserService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        IEmailClient emailClient,
        IFileStorageService fileStorage)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _emailClient = emailClient;
        _fileStorage = fileStorage;
    }

    public async Task<string> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await _userRepository.FindByEmailAsync(request.Email.Trim(), ct)
            ?? throw new EntityNotFoundException("Người dùng không tồn tại");

        if (string.Equals(user.Status, UserStatuses.Blocked, StringComparison.OrdinalIgnoreCase))
        {
            throw new ForbiddenAccessException("Tài khoản của bạn đã bị khóa");
        }

        if (string.IsNullOrEmpty(user.Password))
        {
            throw new BusinessRuleException("Tài khoản này đăng nhập bằng Google.");
        }

        if (!_passwordHasher.Verify(request.Password, user.Password))
        {
            throw new UnauthorizedDomainException("Thông tin đăng nhập không hợp lệ");
        }

        return _jwtTokenGenerator.GenerateToken(user.Id, user.Role);
    }

    public async Task<string> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var normalizedEmail = request.Email.Trim();
        var existing = await _userRepository.FindByEmailAsync(normalizedEmail, ct);
        if (existing is not null)
        {
            if (!string.IsNullOrEmpty(existing.GoogleId))
            {
                throw new BusinessRuleException("Email này đã được đăng ký bằng Google.");
            }
            throw new BusinessRuleException("Người dùng đã tồn tại");
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
        {
            throw new BusinessRuleException("Vui lòng nhập mật khẩu mạnh hơn");
        }

        var now = DateTime.UtcNow;
        var user = new User
        {
            Name = request.Name.Trim(),
            Email = normalizedEmail,
            Password = _passwordHasher.Hash(request.Password),
            Role = UserRoles.User,
            Status = UserStatuses.Active,
            CreatedAt = now,
            UpdatedAt = now
        };

        var created = await _userRepository.CreateAsync(user, ct);
        return _jwtTokenGenerator.GenerateToken(created.Id, created.Role);
    }

    public async Task<string> HandleGoogleLoginAsync(GoogleUserProfilePayload payload, CancellationToken ct = default)
    {
        var user = await _userRepository.FindByGoogleIdAsync(payload.GoogleId, ct);
        if (user is not null)
        {
            if (string.Equals(user.Status, UserStatuses.Blocked, StringComparison.OrdinalIgnoreCase))
            {
                throw new ForbiddenAccessException("Tài khoản của bạn đã bị khóa");
            }
            return _jwtTokenGenerator.GenerateToken(user.Id, user.Role);
        }

        var byEmail = await _userRepository.FindByEmailAsync(payload.Email.Trim(), ct);
        if (byEmail is not null)
        {
            if (string.Equals(byEmail.Status, UserStatuses.Blocked, StringComparison.OrdinalIgnoreCase))
            {
                throw new ForbiddenAccessException("Tài khoản của bạn đã bị khóa");
            }
            byEmail.GoogleId = payload.GoogleId;
            if (string.IsNullOrWhiteSpace(byEmail.Avatar) && !string.IsNullOrWhiteSpace(payload.PhotoUrl))
            {
                byEmail.Avatar = payload.PhotoUrl;
            }
            byEmail.UpdatedAt = DateTime.UtcNow;
            var updated = await _userRepository.UpdateAsync(byEmail, ct);
            return _jwtTokenGenerator.GenerateToken(updated.Id, updated.Role);
        }

        var now = DateTime.UtcNow;
        var created = await _userRepository.CreateAsync(new User
        {
            GoogleId = payload.GoogleId,
            Name = string.IsNullOrWhiteSpace(payload.DisplayName) ? payload.Email : payload.DisplayName.Trim(),
            Email = payload.Email.Trim(),
            Avatar = payload.PhotoUrl ?? string.Empty,
            Role = UserRoles.User,
            Status = UserStatuses.Active,
            CreatedAt = now,
            UpdatedAt = now
        }, ct);

        return _jwtTokenGenerator.GenerateToken(created.Id, created.Role);
    }

    public async Task<AdminDataDto> GetAdminDataAsync(int userId, CancellationToken ct = default)
    {
        var user = await _userRepository.FindByIdAsync(userId, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy Admin");

        return new AdminDataDto(user.Id, user.Name, user.Email, user.Role);
    }

    public async Task<UserProfileDto> GetProfileAsync(int userId, CancellationToken ct = default)
    {
        var user = await _userRepository.FindByIdAsync(userId, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy user");

        return user.ToProfileDto();
    }

    public async Task<IReadOnlyDictionary<string, object?>> UpdateProfileAsync(
        int userId,
        UpdateProfileRequest request,
        UploadedFilePayload? avatarFile,
        CancellationToken ct = default)
    {
        var user = await _userRepository.FindByIdAsync(userId, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy user");

        var changed = new Dictionary<string, object?>();

        void ApplyField(string key, string? incoming, Action<string> setter)
        {
            if (incoming is null) return;
            setter(incoming);
            changed[key] = incoming;
        }

        ApplyField("name", request.Name, v => user.Name = v);
        ApplyField("phone", request.Phone, v => user.Phone = v);
        ApplyField("street", request.Street, v => user.Street = v);
        ApplyField("ward", request.Ward, v => user.Ward = v);
        ApplyField("province", request.Province, v => user.Province = v);
        ApplyField("country", request.Country, v => user.Country = v);
        ApplyField("dob", request.Dob, v => user.Dob = v);
        ApplyField("gender", request.Gender, v => user.Gender = v);
        ApplyField("bio", request.Bio, v => user.Bio = v);

        if (avatarFile is not null)
        {
            if (!string.IsNullOrWhiteSpace(user.Avatar) &&
                !user.Avatar.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !user.Avatar.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                _fileStorage.DeleteFile(user.Avatar);
            }

            var savedName = await _fileStorage.SaveFileAsync(avatarFile.Content, avatarFile.FileName, null, ct);
            user.Avatar = savedName;
            changed["avatar"] = savedName;
        }

        user.UpdatedAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(user, ct);
        return changed;
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequest request, string frontendBaseUrl, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            throw new BusinessRuleException("Email không hợp lệ");
        }

        var user = await _userRepository.FindByEmailAsync(request.Email.Trim(), ct)
            ?? throw new EntityNotFoundException("Nếu email tồn tại, link reset sẽ được gửi.");

        if (string.IsNullOrEmpty(user.Password))
        {
            throw new BusinessRuleException("Tài khoản này đăng nhập bằng Google.");
        }

        var resetToken = _jwtTokenGenerator.GeneratePasswordResetToken(user.Id);
        var baseUrl = string.IsNullOrWhiteSpace(frontendBaseUrl)
            ? "http://localhost:5173"
            : frontendBaseUrl.TrimEnd('/');
        var resetLink = $"{baseUrl}/reset-password/{resetToken}";

        await _emailClient.SendPasswordResetEmailAsync(user.Email, resetLink, ct);
    }

    public async Task ResetPasswordAsync(string token, string newPassword, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8)
        {
            throw new BusinessRuleException("Mật khẩu mới phải có ít nhất 8 ký tự");
        }

        var userId = _jwtTokenGenerator.ValidatePasswordResetToken(token);
        if (!userId.HasValue)
        {
            throw new BusinessRuleException("Link đặt lại mật khẩu không hợp lệ hoặc đã hết hạn");
        }

        var existingUser = await _userRepository.FindByIdAsync(userId.Value, ct)
            ?? throw new EntityNotFoundException("Người dùng không tồn tại.");

        existingUser.Password = _passwordHasher.Hash(newPassword);
        existingUser.UpdatedAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(existingUser, ct);
    }

    public async Task ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken ct = default)
    {
        var user = await _userRepository.FindByIdAsync(userId, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy người dùng");

        if (string.IsNullOrEmpty(user.Password))
        {
            throw new BusinessRuleException("Tài khoản này đã đăng nhập bằng Google , không thể đổi mật khẩu");
        }

        if (!_passwordHasher.Verify(request.CurrentPassword, user.Password))
        {
            throw new BusinessRuleException("Mật khẩu không chính xác. Xin vui lòng nhập lại!");
        }

        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 8)
        {
            throw new BusinessRuleException("Mật khẩu mới phải có ít nhất 8 ký tự");
        }

        user.Password = _passwordHasher.Hash(request.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(user, ct);
    }
}
