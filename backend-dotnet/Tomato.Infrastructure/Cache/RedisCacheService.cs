using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using Tomato.Application.Interfaces.ExternalServices;

namespace Tomato.Infrastructure.Cache;

public sealed class RedisCacheService : ICacheService, IDisposable
{
    private readonly IConnectionMultiplexer? _redis;
    private readonly ILogger<RedisCacheService> _logger;

    public RedisCacheService(string? redisConnectionString, ILogger<RedisCacheService> logger)
    {
        _logger = logger;
        if (string.IsNullOrWhiteSpace(redisConnectionString))
        {
            return;
        }

        try
        {
            var options = ConfigurationOptions.Parse(redisConnectionString);
            options.AbortOnConnectFail = false;
            options.ConnectTimeout = 3000;
            options.ConnectRetry = 1;
            _redis = ConnectionMultiplexer.Connect(options);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Redis unavailable, running without cache: {Message}", ex.Message);
        }
    }

    public async Task<string?> GetStringAsync(string key, CancellationToken ct = default)
    {
        if (_redis is null || !_redis.IsConnected)
        {
            return null;
        }
        try
        {
            var val = await _redis.GetDatabase().StringGetAsync(key);
            return val.HasValue ? val.ToString() : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Redis GET failed for {Key}: {Message}", key, ex.Message);
            return null;
        }
    }

    public async Task SetStringAsync(string key, string value, TimeSpan? ttl = null, CancellationToken ct = default)
    {
        if (_redis is null || !_redis.IsConnected)
        {
            return;
        }
        try
        {
            var db = _redis.GetDatabase();
            if (ttl.HasValue)
            {
                await db.StringSetAsync(key, value, ttl.Value);
            }
            else
            {
                await db.StringSetAsync(key, value);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Redis SET failed for {Key}: {Message}", key, ex.Message);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default)
    {
        if (_redis is null || !_redis.IsConnected)
        {
            return;
        }
        try
        {
            await _redis.GetDatabase().KeyDeleteAsync(key);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Redis DEL failed for {Key}: {Message}", key, ex.Message);
        }
    }

    public void Dispose()
    {
        _redis?.Dispose();
    }
}
