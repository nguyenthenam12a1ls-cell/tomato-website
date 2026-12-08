var builder = DistributedApplication.CreateBuilder(args);

var api = builder.AddDotnetProject("tomato-api", "../Tomato.Api/Tomato.Api.csproj")
    .WithHttpHealthCheck("/health");

builder.AddViteApp("frontend", "../../frontend")
    .WithReference(api)
    .WaitFor(api)
    .WithEnvironment("VITE_API_URL", api.GetEndpoint("http"))
    .WithEndpoint("http", endpoint => endpoint.Port = 5173);

builder.AddViteApp("admin", "../../admin")
    .WithReference(api)
    .WaitFor(api)
    .WithEnvironment("VITE_API_URL", api.GetEndpoint("http"))
    .WithEndpoint("http", endpoint => endpoint.Port = 5174);

builder.AddViteApp("merchant", "../../merchant")
    .WithReference(api)
    .WaitFor(api)
    .WithEnvironment("VITE_API_URL", api.GetEndpoint("http"))
    .WithEndpoint("http", endpoint => endpoint.Port = 5175);

builder.Build().Run();
