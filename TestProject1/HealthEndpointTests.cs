using System;
using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace TestProject1;

public class HealthEndpointTests
{
    [Fact]
    public async Task GetHealth_ReturnsOkAndHealthy()
    {
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting(
                    "ConnectionStrings:Kursplassen",
                    "Server=127.0.0.1;Port=1;Database=kursplassen_test;User ID=test;");

                builder.UseSetting(
                    "Jwt:SigningKey",
                    Convert.ToBase64String(new byte[32]));
            });

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/health");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", body.Trim());
    }
}