using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Api.IntegrationTests;

public class PingEndpointShould : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public PingEndpointShould(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task Get_Ping_ReturnsOk()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/ping");

        // Assert
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<PingResponse>();
        Assert.Equal("ok", body?.Status);
    }

    private sealed record PingResponse(string Status);
}
