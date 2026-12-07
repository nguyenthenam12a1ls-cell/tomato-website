using Serilog;

namespace Tomato.Api.Configuration;

public static class SerilogConfiguration
{
    public static void ConfigureTomatoSerilog(this WebApplicationBuilder builder)
    {
        builder.Host.UseSerilog((context, services, configuration) =>
        {
            configuration
                .ReadFrom.Configuration(context.Configuration)
                .ReadFrom.Services(services)
                .Enrich.FromLogContext()
                .WriteTo.Console()
                .WriteTo.File(
                    Path.Combine(context.HostingEnvironment.ContentRootPath, "logs", "tomato-.log"),
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 14);
        });
    }
}
