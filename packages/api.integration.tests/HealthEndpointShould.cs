using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Api.IntegrationTests;

public class HealthEndpointShould : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public HealthEndpointShould(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task Get_Health_Returns200WithStatusAndVersion()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/health");

        // Assert
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.Equal("healthy", body?.Status);
        Assert.NotNull(body?.Version);
    }

    private sealed record HealthResponse(string Status, string? Version);
}
