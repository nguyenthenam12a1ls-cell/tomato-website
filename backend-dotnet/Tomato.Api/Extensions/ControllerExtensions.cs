using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Tomato.Application.DTOs.Requests;
using Tomato.Domain.Constants;
using Tomato.Domain.Exceptions;

namespace Tomato.Api.Extensions;

public static class ControllerExtensions
{
    public static int GetCurrentUserId(this ControllerBase controller)
    {
        var raw = controller.User.FindFirst("id")?.Value
            ?? controller.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(raw, out var id)
            ? id
            : throw new UnauthorizedDomainException("Not Authorized. Login Again.");
    }

    public static int GetMerchantRestaurantId(this ControllerBase controller)
    {
        var raw = controller.User.FindFirst("restaurantId")?.Value;
        return int.TryParse(raw, out var id)
            ? id
            : throw new ForbiddenAccessException("Tài khoản đối tác chưa được liên kết với nhà hàng nào");
    }

    public static ActorContext GetActorContext(this ControllerBase controller)
    {
        var idRaw = controller.User.FindFirst("id")?.Value
            ?? controller.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        int? userId = int.TryParse(idRaw, out var parsed) ? parsed : null;
        var role = controller.User.FindFirst(ClaimTypes.Role)?.Value
            ?? controller.User.FindFirst("role")?.Value
            ?? UserRoles.User;
        return new ActorContext(userId, role);
    }

    private const long MaxUploadSizeBytes = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif"
    };
    private static readonly HashSet<string> AllowedImageMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/jpg", "image/png", "image/webp", "image/gif"
    };

    public static UploadedFilePayload? ToUploadedPayload(this IFormFile? file)
    {
        if (file is null || file.Length <= 0)
        {
            return null;
        }

        if (file.Length > MaxUploadSizeBytes)
        {
            throw new BusinessRuleException("Kích thước file ảnh tối đa 5MB");
        }

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedImageExtensions.Contains(ext))
        {
            throw new BusinessRuleException("Chỉ chấp nhận file ảnh định dạng JPG, JPEG, PNG, WEBP hoặc GIF");
        }

        if (!string.IsNullOrWhiteSpace(file.ContentType) && !AllowedImageMimeTypes.Contains(file.ContentType))
        {
            throw new BusinessRuleException("MIME type của file ảnh không hợp lệ");
        }

        var ms = new MemoryStream();
        using (var src = file.OpenReadStream())
        {
            src.CopyTo(ms);
        }

        var buffer = ms.GetBuffer();
        if (!HasValidImageSignature(ext, buffer, (int)ms.Length))
        {
            ms.Dispose();
            throw new BusinessRuleException("Nội dung file không đúng định dạng ảnh hợp lệ");
        }

        ms.Position = 0;
        return new UploadedFilePayload(ms, file.FileName);
    }

    private static bool HasValidImageSignature(string ext, byte[] bytes, int length)
    {
        if (length < 4)
        {
            return false;
        }

        return ext.ToLowerInvariant() switch
        {
            ".png" => length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47,
            ".jpg" or ".jpeg" => bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
            ".gif" => bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x38,
            ".webp" => length >= 12
                && bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46
                && bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50,
            _ => false
        };
    }

    public static void SetAuthCookie(this HttpResponse response, string token, bool isProduction)
    {
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = isProduction,
            SameSite = isProduction ? SameSiteMode.None : SameSiteMode.Strict,
            MaxAge = TimeSpan.FromDays(7)
        };
        response.Cookies.Append("token", token, cookieOptions);
    }

    public static void ClearAuthCookie(this HttpResponse response, bool isProduction)
    {
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = isProduction,
            SameSite = isProduction ? SameSiteMode.None : SameSiteMode.Strict
        };
        response.Cookies.Delete("token", cookieOptions);
    }
}
