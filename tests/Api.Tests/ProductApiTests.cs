using System.Net;
using System.Net.Http.Json;
using Api.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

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
        
        var request = new SaveProductRequest("TEST-111", "Тестова фарба", "шт", 10);


        var postResponse = await _client.PostAsJsonAsync("/api/products", request);

        // Assert 1: 201 Created
        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);
        
        
        var location = postResponse.Headers.Location;
        Assert.NotNull(location);

        // Act 2:GET-запит 
        var getResponse = await _client.GetAsync(location);


        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }
}