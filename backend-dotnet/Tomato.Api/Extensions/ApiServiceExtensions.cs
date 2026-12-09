using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.OpenApi;
using Tomato.Api.Filters;
using Tomato.Api.Middleware;
using Tomato.Application;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Api.Extensions;

public static class ApiServiceExtensions
{
    public const string CorsPolicyName = "TomatoReactClients";

    public static string[] ResolveAllowedOrigins(IConfiguration configuration)
    {
        var configured = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        var defaults = new[]
        {
            configuration["FRONTEND_URL"],
            configuration["ADMIN_URL"],
            configuration["MERCHANT_URL"],
            "http://localhost:5173",
            "http://localhost:5174",
            "http://localhost:5175"
        };

        return configured
            .Concat(defaults)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!.TrimEnd('/'))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers(options =>
        {
            options.Filters.Add<ValidationFilter>();
        })
        .ConfigureApiBehaviorOptions(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => !string.IsNullOrWhiteSpace(e.ErrorMessage) ? e.ErrorMessage : "Dữ liệu đầu vào không hợp lệ")
                    .Distinct()
                    .ToList();

                var message = errors.Count > 0 ? string.Join("; ", errors) : "Dữ liệu đầu vào không hợp lệ";
                var apiErrorResponse = new ApiErrorResponse
                {
                    Success = false,
                    Status = "fail",
                    Message = message
                };
                return new BadRequestObjectResult(apiErrorResponse);
            };
        })
        .AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.AllowReadingFromString;
            var nullableDateTimeEmptyStringConverter = new NullableDateTimeEmptyStringConverter();
            options.JsonSerializerOptions.Converters.Add(nullableDateTimeEmptyStringConverter);
        });

        services.AddValidatorsFromAssembly(typeof(Tomato.Application.DependencyInjection).Assembly);

        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();

        var allowedOrigins = ResolveAllowedOrigins(configuration);
        services.AddCors(options =>
        {
            options.AddPolicy(CorsPolicyName, policy =>
            {
                policy.WithOrigins(allowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials();
            });
        });

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("generalLimiter", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    ResolveClientIp(context),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 300,
                        Window = TimeSpan.FromMinutes(1),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    }));
            options.AddPolicy("authLimiter", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    ResolveClientIp(context),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 20,
                        Window = TimeSpan.FromMinutes(1),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    }));
        });

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            var openApiInfo = new OpenApiInfo
            {
                Title = "Tomato Platform API (.NET 10)",
                Version = "v1",
                Description = "ASP.NET Core Web API migrated from Node.js/Express backend"
            };
            options.SwaggerDoc("v1", openApiInfo);
        });

        return services;
    }

    private static string ResolveClientIp(HttpContext context)
    {
        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    private sealed class NullableDateTimeEmptyStringConverter : JsonConverter<DateTime?>
    {
        public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return null;
            }

            if (reader.TokenType == JsonTokenType.String)
            {
                var raw = reader.GetString();
                if (string.IsNullOrWhiteSpace(raw))
                {
                    return null;
                }

                if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed))
                {
                    return parsed;
                }

                throw new JsonException($"Invalid DateTime value: '{raw}'.");
            }

            throw new JsonException($"Unexpected token {reader.TokenType} when parsing DateTime?.");
        }

        public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
        {
            if (value.HasValue)
            {
                writer.WriteStringValue(value.Value);
            }
            else
            {
                writer.WriteNullValue();
            }
        }
    }
}
