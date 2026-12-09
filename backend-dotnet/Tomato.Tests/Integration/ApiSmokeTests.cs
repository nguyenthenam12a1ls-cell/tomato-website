using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Tomato.Tests.Integration;

public sealed class ApiSmokeTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ApiSmokeTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            IntegrationTestDefaults.Configure(builder);
        });
    }

    [Fact]
    public async Task GetRoot_ShouldReturnApiWorking()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Be("API Working");
    }

    [Fact]
    public async Task GetSwaggerJson_ShouldReturn200()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api-docs/v1/swagger.json");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetSharedFoodImage_ShouldServeFromUploadsFolder()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/images/world_pho-bo.jpg");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.Should().Be("image/jpeg");
    }

    [Fact]
    public async Task CookieAuthenticatedUnsafeRequest_WithoutOrigin_ShouldBeRejectedWith403Csrf()
    {
        var webApplicationFactoryClientOptions = new WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        };
        var client = _factory.CreateClient(webApplicationFactoryClientOptions);

        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/health/csrf-probe");
        req.Headers.Add("Cookie", "token=dummy-jwt-token");

        var response = await client.SendAsync(req);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
