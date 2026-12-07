using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Tomato.Application.Services.Interfaces;

namespace Tomato.Infrastructure.BackgroundJobs;

public sealed class UnpaidOrderCleanupWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<UnpaidOrderCleanupWorker> _logger;

    public UnpaidOrderCleanupWorker(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<UnpaidOrderCleanupWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var enabled = bool.TryParse(_configuration["Order:EnableCleanupWorker"], out var flag) && flag;
        if (!enabled)
        {
            _logger.LogInformation("UnpaidOrderCleanupWorker disabled by configuration.");
            return;
        }

        var timeoutMinutes = int.TryParse(_configuration["Order:UnpaidTimeoutMinutes"], out var mins) && mins > 0
            ? mins
            : 30;

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var orderService = scope.ServiceProvider.GetRequiredService<IOrderService>();
                var cleaned = await orderService.CleanupExpiredUnpaidOnlineOrdersAsync(
                    TimeSpan.FromMinutes(timeoutMinutes),
                    stoppingToken);
                if (cleaned > 0)
                {
                    _logger.LogInformation("UnpaidOrderCleanupWorker released {Count} expired pending online orders", cleaned);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Normal shutdown
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "UnpaidOrderCleanupWorker cycle failed");
            }
        }
    }
}
