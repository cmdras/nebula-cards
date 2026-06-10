using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Api.IntegrationTests;

public class OpenApiEndpointShould : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public OpenApiEndpointShould(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task GetSchema_InDevelopment_Returns200()
    {
        // Arrange
        var client = _factory.WithWebHostBuilder(b => b.UseEnvironment("Development")).CreateClient();

        // Act
        var response = await client.GetAsync("/openapi/v1.json");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetSchema_InProduction_Returns404()
    {
        // Arrange
        var client = _factory.WithWebHostBuilder(b => b.UseEnvironment("Production")).CreateClient();

        // Act
        var response = await client.GetAsync("/openapi/v1.json");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetUi_InProduction_Returns404()
    {
        // Arrange
        var client = _factory.WithWebHostBuilder(b => b.UseEnvironment("Production")).CreateClient();

        // Act
        var response = await client.GetAsync("/openapi");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
