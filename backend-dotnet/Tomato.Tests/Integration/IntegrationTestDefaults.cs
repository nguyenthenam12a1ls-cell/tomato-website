using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace Tomato.Tests.Integration;

internal static class IntegrationTestDefaults
{
    private const string DefaultTestConnection =
        "Host=127.0.0.1;Port=5432;Database=tomato_website_test;Username=postgres;Password=123456789";

    public static void Configure(
        IWebHostBuilder builder,
        IReadOnlyDictionary<string, string?>? extraSettings = null)
    {
        // Environment variables override appsettings.json inside WebApplication.CreateBuilder
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")))
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", DefaultTestConnection);
        }

        var tempUploads = Path.Combine(Path.GetTempPath(), "tomato-test-uploads");
        Directory.CreateDirectory(tempUploads);
        Environment.SetEnvironmentVariable("Storage__WritePath", tempUploads);

        builder.UseSetting("environment", "Testing");
        builder.ConfigureAppConfiguration((_, cfg) =>
        {
            var settings = new Dictionary<string, string?>
            {
                ["Jwt:Secret"] = "tomato-integration-test-secret-32-chars-minimum"
            };
            if (extraSettings is not null)
            {
                foreach (var kv in extraSettings)
                {
                    settings[kv.Key] = kv.Value;
                }
            }
            cfg.AddInMemoryCollection(settings);
        });
    }
}
