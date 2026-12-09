using Microsoft.Extensions.FileProviders;
using Tomato.Api.Authorization;
using Tomato.Api.Configuration;
using Tomato.Api.Extensions;
using Tomato.Api.Middleware;
using Tomato.Application;
using Tomato.Application.Interfaces.ExternalServices;
using Tomato.Infrastructure;
using Tomato.Infrastructure.Storage;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.ConfigureTomatoSerilog();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);
builder.Services.AddTomatoAuthentication(builder.Configuration);
builder.Services.AddApiServices(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();

app.UseSwagger(c => c.RouteTemplate = "api-docs/{documentName}/swagger.json");
app.UseSwaggerUI(c =>
{
    c.RoutePrefix = "api-docs";
    c.SwaggerEndpoint("/api-docs/v1/swagger.json", "Tomato API v1");
});

app.UseCors(ApiServiceExtensions.CorsPolicyName);
app.UseRateLimiter();

var storage = app.Services.GetRequiredService<IFileStorageService>() as LocalFileStorageService;
if (storage is not null)
{
    var providers = new List<IFileProvider>();
    if (Directory.Exists(storage.WriteRootPath))
    {
        var physicalFileProvider = new PhysicalFileProvider(storage.WriteRootPath);
        providers.Add(physicalFileProvider);
    }
    if (Directory.Exists(storage.ReadRootPath) &&
        !string.Equals(storage.ReadRootPath, storage.WriteRootPath, StringComparison.OrdinalIgnoreCase))
    {
        var physicalFileProvider = new PhysicalFileProvider(storage.ReadRootPath);
        providers.Add(physicalFileProvider);
    }

    if (providers.Count > 0)
    {
        var staticFileOptions = new StaticFileOptions
        {
            RequestPath = "/images",
            FileProvider = providers.Count == 1 ? providers[0] : new CompositeFileProvider(providers),
            OnPrepareResponse = ctx =>
            {
                ctx.Context.Response.Headers.CacheControl = "public,max-age=86400";
            }
        };
        app.UseStaticFiles(staticFileOptions);
    }
}

app.UseMiddleware<CsrfOriginCheckMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapDefaultEndpoints();

app.Run();

public partial class Program { }
