using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Exceptions;
using Tomato.Domain.Exceptions;

namespace Tomato.Api.Middleware;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IHostEnvironment _env;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IHostEnvironment env)
    {
        _logger = logger;
        _env = env;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, statusText, message) = MapException(exception);

        _logger.LogError(
            exception,
            "Request failed {Method} {Path} -> {StatusCode}: {Message}",
            httpContext.Request.Method,
            httpContext.Request.Path,
            statusCode,
            message);

        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.ContentType = "application/json";

        var payload = new ApiErrorResponse
        {
            Success = false,
            Status = statusText,
            Message = message,
            Stack = _env.IsDevelopment() ? exception.StackTrace : null
        };

        await httpContext.Response.WriteAsJsonAsync(payload, cancellationToken);
        return true;
    }

    private static (int StatusCode, string StatusText, string Message) MapException(Exception exception)
    {
        return exception switch
        {
            ApplicationValidationException valEx => (StatusCodes.Status400BadRequest, "fail", valEx.Message),
            BusinessRuleException ruleEx => (StatusCodes.Status400BadRequest, "fail", ruleEx.Message),
            UnauthorizedDomainException authEx => (StatusCodes.Status401Unauthorized, "fail", authEx.Message),
            ForbiddenAccessException forbEx => (StatusCodes.Status403Forbidden, "fail", forbEx.Message),
            EntityNotFoundException notFoundEx => (StatusCodes.Status404NotFound, "fail", notFoundEx.Message),
            ConflictException conflictEx => (StatusCodes.Status409Conflict, "fail", conflictEx.Message),
            DbUpdateException dbEx when dbEx.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation
                => (StatusCodes.Status400BadRequest, "fail", "Dữ liệu bị trùng lặp"),
            PostgresException pgEx when pgEx.SqlState == PostgresErrorCodes.UniqueViolation
                => (StatusCodes.Status400BadRequest, "fail", "Dữ liệu bị trùng lặp"),
            DbUpdateException dbEx when dbEx.InnerException is PostgresException pgFk && pgFk.SqlState == PostgresErrorCodes.ForeignKeyViolation
                => (StatusCodes.Status400BadRequest, "fail", "Dữ liệu tham chiếu không hợp lệ hoặc không tồn tại"),
            PostgresException pgFk when pgFk.SqlState == PostgresErrorCodes.ForeignKeyViolation
                => (StatusCodes.Status400BadRequest, "fail", "Dữ liệu tham chiếu không hợp lệ hoặc không tồn tại"),
            _ => (StatusCodes.Status500InternalServerError, "error", "Đã xảy ra lỗi hệ thống")
        };
    }
}
