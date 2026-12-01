using System.Text;
using KodaStore.Application.DTOs;
using KodaStore.Application.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Moq;

namespace KodaStore.IntegrationTests.Fixtures;

public class KodaApiFactory : WebApplicationFactory<Program>
{
  protected override IHost CreateHost(IHostBuilder builder)
  {
    // Wajib di-set sebelum base.CreateHost() menjalankan Program.cs (baris 51-84)
    if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("Jwt__SigningKeyBase64")))
    {
      var testSigningKeyBase64 = Convert.ToBase64String(
          Encoding.UTF8.GetBytes("TestingJwtSigningKeyMinimal32Bytes!!")
      );

      Environment.SetEnvironmentVariable("Jwt__SigningKeyBase64", testSigningKeyBase64);
    }

    return base.CreateHost(builder);
  }

  protected override void ConfigureWebHost(IWebHostBuilder builder)
  {
    builder.UseEnvironment("Testing");

    builder.ConfigureTestServices(services =>
    {
      var repositoryMock = new Mock<IOrderRepository>();

      var order = new OrderDetailResponse(1,
          "ORD-TEST-001",
          new DateTimeOffset(2026, 11, 27, 0, 0, 0, TimeSpan.Zero),
          "Pending", 100_000m, new[]
          {
                new OrderItemResponse("P001", "Keyboard", 1, 100_000m, 100_000m)
          });

      // Order ID 1
      repositoryMock.Setup(repository =>
              repository.GetByIdAsync(1, It.IsAny<CancellationToken>()
              )).ReturnsAsync(order);

      // Order ID 999
      repositoryMock.Setup(repository =>
              repository.GetByIdAsync(999,
              It.IsAny<CancellationToken>()
          )).ReturnsAsync((OrderDetailResponse?)null);

      // Order ID 5000
      repositoryMock
              .Setup(repository => repository.GetByIdAsync(
                  5000,
                  It.IsAny<CancellationToken>()
              ))
              .ThrowsAsync(
                  new InvalidOperationException(
                      "Simulated repository failure"
                  )
              );

      services.RemoveAll<IOrderRepository>();

      services.AddScoped<IOrderRepository>(
              _ => repositoryMock.Object
          );
    });
  }
}