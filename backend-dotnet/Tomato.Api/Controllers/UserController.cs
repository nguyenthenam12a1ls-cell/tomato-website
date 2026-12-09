using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Tomato.Api.Authorization;
using Tomato.Api.Extensions;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Services.Interfaces;

namespace Tomato.Api.Controllers;

[ApiController]
[Route("api/user")]
public sealed class UserController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _env;

    public UserController(IUserService userService, IConfiguration configuration, IHostEnvironment env)
    {
        _userService = userService;
        _configuration = configuration;
        _env = env;
    }

    [HttpPost("register")]
    [EnableRateLimiting("authLimiter")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var token = await _userService.RegisterAsync(request, ct);
        Response.SetAuthCookie(token, _env.IsProduction());
        var registerResponse = new AuthTokenResponse
        {
            Success = true,
            Message = "Đăng kí thành công",
            Data = token,
            Token = token
        };
        return Ok(registerResponse);
    }

    [HttpPost("login")]
    [EnableRateLimiting("authLimiter")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var token = await _userService.LoginAsync(request, ct);
        Response.SetAuthCookie(token, _env.IsProduction());
        var loginResponse = new AuthTokenResponse
        {
            Success = true,
            Message = "Đăng nhập thành công ",
            Data = token,
            Token = token
        };
        return Ok(loginResponse);
    }

    [HttpPost("logout")]
    [EnableRateLimiting("generalLimiter")]
    public IActionResult Logout()
    {
        Response.ClearAuthCookie(_env.IsProduction());
        return Ok(ApiResponse<object>.Ok("Đã đăng xuất thành công"));
    }

    [HttpPost("getadmin")]
    [EnableRateLimiting("generalLimiter")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> GetAdminData(CancellationToken ct)
    {
        var data = await _userService.GetAdminDataAsync(this.GetCurrentUserId(), ct);
        return Ok(ApiResponse<AdminDataDto>.Ok("Lấy thông tin admin thành công", data));
    }

    [HttpGet("profile")]
    [EnableRateLimiting("generalLimiter")]
    [Authorize(Policy = AuthPolicies.AuthenticatedUser)]
    public async Task<IActionResult> GetProfile(CancellationToken ct)
    {
        var data = await _userService.GetProfileAsync(this.GetCurrentUserId(), ct);
        return Ok(ApiResponse<UserProfileDto>.Ok("Lấy thông tin profile thành công", data));
    }

    [HttpPut("update")]
    [EnableRateLimiting("generalLimiter")]
    [Authorize(Policy = AuthPolicies.AuthenticatedUser)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UpdateProfile([FromForm] UpdateProfileRequest request, IFormFile? avatar, CancellationToken ct)
    {
        var payload = avatar.ToUploadedPayload();
        if (payload is not null)
        {
            await using var _ = payload.Content;
            var updated = await _userService.UpdateProfileAsync(this.GetCurrentUserId(), request, payload, ct);
            return Ok(ApiResponse<IReadOnlyDictionary<string, object?>>.Ok("Đã cập nhật hồ sơ", updated));
        }

        var result = await _userService.UpdateProfileAsync(this.GetCurrentUserId(), request, null, ct);
        return Ok(ApiResponse<IReadOnlyDictionary<string, object?>>.Ok("Đã cập nhật hồ sơ", result));
    }

    [HttpGet("auth/google")]
    [EnableRateLimiting("generalLimiter")]
    public IActionResult GoogleAuthStart()
    {
        var clientId = _configuration["Google:ClientId"] ?? _configuration["GOOGLE_CLIENT_ID"];
        if (string.IsNullOrWhiteSpace(clientId))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { success = false, message = "Google OAuth chưa được cấu hình" });
        }

        var state = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = _env.IsProduction(),
            SameSite = SameSiteMode.Lax,
            MaxAge = TimeSpan.FromMinutes(10)
        };
        Response.Cookies.Append("google_oauth_state", state, cookieOptions);

        var callbackUrl = $"{Request.Scheme}://{Request.Host}/api/user/auth/google/callback";
        var authUrl = "https://accounts.google.com/o/oauth2/v2/auth"
            + $"?client_id={Uri.EscapeDataString(clientId)}"
            + $"&redirect_uri={Uri.EscapeDataString(callbackUrl)}"
            + "&response_type=code"
            + "&scope=openid%20email%20profile"
            + $"&state={Uri.EscapeDataString(state)}";

        return Redirect(authUrl);
    }

    [HttpGet("auth/google/callback")]
    [EnableRateLimiting("generalLimiter")]
    public async Task<IActionResult> GoogleAuthCallback([FromQuery] string? code, [FromQuery] string? state, CancellationToken ct)
    {
        var clientId = _configuration["Google:ClientId"] ?? _configuration["GOOGLE_CLIENT_ID"];
        var clientSecret = _configuration["Google:ClientSecret"] ?? _configuration["GOOGLE_CLIENT_SECRET"];
        var frontendUrl = (_configuration["FRONTEND_URL"] ?? "http://localhost:5173").TrimEnd('/');
        var savedState = Request.Cookies["google_oauth_state"];
        Response.Cookies.Delete("google_oauth_state");

        if (string.IsNullOrWhiteSpace(code) ||
            string.IsNullOrWhiteSpace(state) ||
            !string.Equals(state, savedState, StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(clientId) ||
            string.IsNullOrWhiteSpace(clientSecret))
        {
            return Redirect($"{frontendUrl}/login-error");
        }

        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            var callbackUrl = $"{Request.Scheme}://{Request.Host}/api/user/auth/google/callback";

            using var tokenReq = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["code"] = code,
                ["client_id"] = clientId,
                ["client_secret"] = clientSecret,
                ["redirect_uri"] = callbackUrl,
                ["grant_type"] = "authorization_code"
            });

            using var tokenRes = await http.PostAsync("https://oauth2.googleapis.com/token", tokenReq, ct);
            if (!tokenRes.IsSuccessStatusCode)
            {
                return Redirect($"{frontendUrl}/login-error");
            }

            using var tokenJson = await JsonDocument.ParseAsync(await tokenRes.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            var accessToken = tokenJson.RootElement.GetProperty("access_token").GetString();
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return Redirect($"{frontendUrl}/login-error");
            }

            using var userReq = new HttpRequestMessage(HttpMethod.Get, "https://www.googleapis.com/oauth2/v2/userinfo");
            userReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using var userRes = await http.SendAsync(userReq, ct);
            if (!userRes.IsSuccessStatusCode)
            {
                return Redirect($"{frontendUrl}/login-error");
            }

            using var userJson = await JsonDocument.ParseAsync(await userRes.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            var root = userJson.RootElement;
            var payload = new GoogleUserProfilePayload
            {
                GoogleId = root.GetProperty("id").GetString() ?? string.Empty,
                Email = root.GetProperty("email").GetString() ?? string.Empty,
                DisplayName = root.TryGetProperty("name", out var nameEl) ? nameEl.GetString() ?? string.Empty : string.Empty,
                PhotoUrl = root.TryGetProperty("picture", out var picEl) ? picEl.GetString() : null
            };

            var token = await _userService.HandleGoogleLoginAsync(payload, ct);
            Response.SetAuthCookie(token, _env.IsProduction());
            return Redirect($"{frontendUrl}?token={Uri.EscapeDataString(token)}");
        }
        catch
        {
            return Redirect($"{frontendUrl}/login-error");
        }
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting("authLimiter")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
    {
        var frontendUrl = _configuration["FRONTEND_URL"] ?? "http://localhost:5173";
        await _userService.ForgotPasswordAsync(request, frontendUrl, ct);
        return Ok(ApiResponse<object>.Ok("Nếu email tồn tại, link reset sẽ được gửi."));
    }

    [HttpPost("reset-password/{token}")]
    [EnableRateLimiting("authLimiter")]
    public async Task<IActionResult> ResetPassword(string token, [FromBody] ResetPasswordRequest request, CancellationToken ct)
    {
        var newPassword = !string.IsNullOrEmpty(request.NewPassword) ? request.NewPassword : request.Password ?? string.Empty;
        await _userService.ResetPasswordAsync(token, newPassword, ct);
        return Ok(ApiResponse<object>.Ok("Mật khẩu đã được cập nhật thành công."));
    }

    [HttpPost("change-password")]
    [EnableRateLimiting("generalLimiter")]
    [Authorize(Policy = AuthPolicies.AuthenticatedUser)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        await _userService.ChangePasswordAsync(this.GetCurrentUserId(), request, ct);
        return Ok(ApiResponse<object>.Ok("Đổi mật khẩu thành công"));
    }
}
