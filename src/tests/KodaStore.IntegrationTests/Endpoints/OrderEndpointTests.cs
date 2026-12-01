using System.Net;
using System.Text.Json;
using Xunit;
using Microsoft.AspNetCore.Mvc.Testing;
using KodaStore.IntegrationTests.Fixtures;

namespace KodaStore.IntegrationTests.Endpoints;

public class OrderEndpointTests
    : IClassFixture<KodaApiFactory>, IDisposable
{
  private readonly HttpClient _client;

  public OrderEndpointTests(
      KodaApiFactory factory)
  {
    _client = factory.CreateClient(
        new WebApplicationFactoryClientOptions
        {
          BaseAddress = new Uri("https://localhost"),
          AllowAutoRedirect = false
        }
    );
  }

  [Fact]
  public async Task GetOrder_WhenOrderExists_ShouldReturn200()
  {
    string url = "/api/v1/orders/1";

    using var response = await _client.GetAsync(url);

    Assert.Equal(HttpStatusCode.OK, response.StatusCode);

    string content = await response.Content.ReadAsStringAsync();

    using var json = JsonDocument.Parse(content);

    Assert.Equal(
        1L,
        json.RootElement
            .GetProperty("orderId")
            .GetInt64()
    );
  }

  public void Dispose()
  {
    _client.Dispose();
  }
}