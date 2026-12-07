using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Constants;

namespace Tomato.Infrastructure.BackgroundJobs;

public sealed class FlashSaleRotationWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<FlashSaleRotationWorker> _logger;

    public FlashSaleRotationWorker(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<FlashSaleRotationWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var enabled = bool.TryParse(_configuration["FlashSale:EnableWorker"], out var flag) && flag;
        if (!enabled)
        {
            _logger.LogInformation("FlashSaleRotationWorker disabled by configuration.");
            return;
        }

        await RunCheckSafeAsync(stoppingToken);

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RunCheckSafeAsync(stoppingToken);
        }
    }

    private async Task RunCheckSafeAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var flashSaleService = scope.ServiceProvider.GetRequiredService<IFlashSaleService>();
            var result = await flashSaleService.EnsureActiveFlashSalesAsync(
                FlashSaleDefaults.BatchSize,
                FlashSaleDefaults.DurationHours,
                ct);
            if (result.Rotated)
            {
                _logger.LogInformation("FlashSaleRotationWorker rotated {Count} items for next {Hours}h", result.FlashSales.Count, FlashSaleDefaults.DurationHours);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Normal shutdown
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "FlashSale auto-rotation check failed");
        }
    }
}
