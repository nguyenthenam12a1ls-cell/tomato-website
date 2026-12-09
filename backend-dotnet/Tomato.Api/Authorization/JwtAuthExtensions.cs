using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Constants;

namespace Tomato.Api.Authorization;

public static class AuthPolicies
{
    public const string AdminOnly = "AdminOnly";
    public const string MerchantOnly = "MerchantOnly";
    public const string AuthenticatedUser = "AuthenticatedUser";
}

public static class JwtAuthExtensions
{
    public static IServiceCollection AddTomatoAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IConfiguration>((options, runtimeConfig) =>
            {
                var secret = runtimeConfig["Jwt:Secret"]
                    ?? runtimeConfig["JWT_SECRET"]
                    ?? configuration["Jwt:Secret"]
                    ?? configuration["JWT_SECRET"]
                    ?? throw new InvalidOperationException("JWT Secret is not configured.");

                var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = key,
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ClockSkew = TimeSpan.FromMinutes(1),
                };

                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        // Priority: Authorization Bearer (handled automatically if null) -> custom header "token" -> cookie "token"
                        if (context.Request.Headers.TryGetValue("Authorization", out var authHeader) &&
                            !string.IsNullOrWhiteSpace(authHeader))
                        {
                            return Task.CompletedTask;
                        }

                        if (context.Request.Headers.TryGetValue("token", out var tokenHeader) &&
                            !string.IsNullOrWhiteSpace(tokenHeader))
                        {
                            context.Token = tokenHeader.ToString();
                            return Task.CompletedTask;
                        }

                        if (context.Request.Cookies.TryGetValue("token", out var cookieToken) &&
                            !string.IsNullOrWhiteSpace(cookieToken))
                        {
                            context.Token = cookieToken;
                            context.HttpContext.Items["AuthViaCookie"] = true;
                        }

                        return Task.CompletedTask;
                    },
                    OnTokenValidated = async context =>
                    {
                        var idClaim = context.Principal?.FindFirst("id")?.Value
                            ?? context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                        if (!int.TryParse(idClaim, out var userId))
                        {
                            context.Fail("Invalid user id in token");
                            return;
                        }

                        var userAccess = context.HttpContext.RequestServices.GetRequiredService<IUserAccessRepository>();
                        var snapshot = await userAccess.GetUserAuthSnapshotAsync(userId, context.HttpContext.RequestAborted);
                        if (snapshot is null)
                        {
                            context.HttpContext.Items["AuthErrorCode"] = "USER_NOT_FOUND";
                            context.Fail("Tài khoản không tồn tại");
                            return;
                        }

                        if (string.Equals(snapshot.Status, UserStatuses.Blocked, StringComparison.OrdinalIgnoreCase))
                        {
                            context.HttpContext.Items["AuthErrorCode"] = "USER_BLOCKED";
                            context.Fail("Tài khoản của bạn đã bị khóa");
                            return;
                        }

                        if (context.Principal?.Identity is ClaimsIdentity identity)
                        {
                            // Sync live DB role and merchant restaurant id onto ClaimsPrincipal
                            foreach (var existingRole in identity.FindAll(ClaimTypes.Role).ToList())
                            {
                                identity.RemoveClaim(existingRole);
                            }
                            var claim2 = new Claim(ClaimTypes.Role, snapshot.Role);
                            identity.AddClaim(claim2);

                            if (string.Equals(snapshot.Role, UserRoles.Merchant, StringComparison.OrdinalIgnoreCase))
                            {
                                var restaurantId = await userAccess.GetMerchantRestaurantIdAsync(
                                    snapshot.Id,
                                    context.HttpContext.RequestAborted);
                                if (restaurantId.HasValue)
                                {
                                    var claim = new Claim("restaurantId", restaurantId.Value.ToString());
                                    identity.AddClaim(claim);
                                }
                            }
                        }
                    },
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();
                        var authError = context.HttpContext.Items["AuthErrorCode"]?.ToString();
                        if (authError == "USER_BLOCKED")
                        {
                            context.Response.StatusCode = StatusCodes.Status403Forbidden;
                            await context.Response.WriteAsJsonAsync(new
                            {
                                success = false,
                                message = "Tài khoản của bạn đã bị khóa"
                            });
                            return;
                        }

                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        var hasAttemptedToken = context.Request.Headers.ContainsKey("token")
                            || context.Request.Headers.ContainsKey("Authorization")
                            || context.Request.Cookies.ContainsKey("token");

                        var message = authError == "USER_NOT_FOUND"
                            ? "Tài khoản không tồn tại"
                            : hasAttemptedToken
                                ? "Error in Auth Middleware (Token invalid or expired)"
                                : "Not Authorized. Login Again.";

                        await context.Response.WriteAsJsonAsync(new
                        {
                            success = false,
                            message
                        });
                    },
                    OnForbidden = async context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        await context.Response.WriteAsJsonAsync(new
                        {
                            success = false,
                            message = "Quyền truy cập bị từ chối"
                        });
                    }
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthPolicies.AuthenticatedUser, policy =>
                policy.RequireAuthenticatedUser());
            options.AddPolicy(AuthPolicies.AdminOnly, policy =>
                policy.RequireRole(UserRoles.Admin));
            options.AddPolicy(AuthPolicies.MerchantOnly, policy =>
                policy.RequireRole(UserRoles.Merchant).RequireClaim("restaurantId"));
        });

        return services;
    }
}
