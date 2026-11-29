using System.Net;
using System.Net.Http.Json;
using Api.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Api.Tests;

public class ProductApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ProductApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PostProduct_ReturnsCreated_AndGetReturnsOk()
    {
        var sku = $"TEST-{Guid.NewGuid():N}"[..13];
        var request = new SaveProductRequest(sku, "Тестова фарба", "шт", 10);

        // 3!!!
        var postResponse = await _client.PostAsJsonAsync("/api/v1/products", request);

        // Assert 1: 201 Created
        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);

        var location = postResponse.Headers.Location;
        Assert.NotNull(location);
        // 3!!!
        Assert.StartsWith("/api/v1/products/", location.ToString(), StringComparison.OrdinalIgnoreCase);

        // Act 2: GET-запит
        var getResponse = await _client.GetAsync(location);

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }
}
