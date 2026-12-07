using Tomato.Api.Extensions;

namespace Tomato.Api.Middleware;

/// <summary>
/// Enforces Origin/Referer verification ONLY on state-changing requests authenticated via Cookie
/// (never blocks header-based Bearer / custom "token" requests from React clients).
/// </summary>
public sealed class CsrfOriginCheckMiddleware
{
    private static readonly HashSet<string> UnsafeMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        HttpMethods.Post,
        HttpMethods.Put,
        HttpMethods.Patch,
        HttpMethods.Delete
    };

    private readonly RequestDelegate _next;
    private readonly HashSet<string> _allowedOrigins;

    public CsrfOriginCheckMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        _allowedOrigins = new HashSet<string>(
            ApiServiceExtensions.ResolveAllowedOrigins(configuration).Select(o => o.TrimEnd('/')),
            StringComparer.OrdinalIgnoreCase);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (UnsafeMethods.Contains(context.Request.Method) && !IsCsrfExemptPath(context.Request.Path))
        {
            var hasExplicitHeaderToken =
                context.Request.Headers.ContainsKey("token") ||
                context.Request.Headers.ContainsKey("Authorization");

            var hasCookieToken = context.Request.Cookies.ContainsKey("token");

            if (!hasExplicitHeaderToken && hasCookieToken)
            {
                var origin = context.Request.Headers.Origin.ToString().TrimEnd('/');
                if (string.IsNullOrEmpty(origin))
                {
                    var referer = context.Request.Headers.Referer.ToString();
                    if (Uri.TryCreate(referer, UriKind.Absolute, out var refUri))
                    {
                        origin = $"{refUri.Scheme}://{refUri.Authority}";
                    }
                }

                if (string.IsNullOrEmpty(origin) || !_allowedOrigins.Contains(origin))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    await context.Response.WriteAsJsonAsync(new
                    {
                        success = false,
                        message = "CSRF origin validation failed"
                    });
                    return;
                }
            }
        }

        await _next(context);
    }

    private static bool IsCsrfExemptPath(PathString path)
    {
        var p = path.Value ?? string.Empty;
        return p.Equals("/api/user/login", StringComparison.OrdinalIgnoreCase)
            || p.Equals("/api/user/register", StringComparison.OrdinalIgnoreCase)
            || p.Equals("/api/user/forgot-password", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("/api/user/reset-password", StringComparison.OrdinalIgnoreCase)
            || p.Equals("/api/order/webhook/stripe", StringComparison.OrdinalIgnoreCase);
    }
}
