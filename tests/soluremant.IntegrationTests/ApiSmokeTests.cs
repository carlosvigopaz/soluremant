using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using soluremant.Infrastructure.Persistence;

namespace soluremant.IntegrationTests;

public sealed class ApiSmokeTests
{
    [Fact]
    public async Task HealthEndpoint_ReturnsHealthy()
    {
        await using var app = new TestApiFactory();
        var response = await app.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Viewer_CannotCreateCustomer()
    {
        await using var app = new TestApiFactory();
        var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Roles", "Viewer");

        var response = await client.PostAsJsonAsync("/api/v1/customers", new
        {
            type = 2,
            displayName = "Empresa",
            documentNumber = "20999999999",
            email = "test@example.test",
            telephone = "999",
            address = "Lima",
            notes = ""
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private sealed class TestApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Database:AutoMigrate"] = "false",
                    ["Database:SeedDevelopmentData"] = "false"
                });
            });
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<SoluremantDbContext>));
                if (descriptor is not null) services.Remove(descriptor);
                services.AddDbContext<SoluremantDbContext>(options => options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
            });
        }
    }
}
