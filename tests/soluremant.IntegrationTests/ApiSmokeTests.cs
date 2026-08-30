using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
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

    [Fact]
    public async Task CustomersList_DefaultsMissingPageQuery()
    {
        await using var app = new TestApiFactory();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SoluremantDbContext>();
        db.Customers.Add(new soluremant.Domain.Entities.Customer(soluremant.Domain.Entities.CustomerType.Company, "Constructora Ejemplo SAC", "20123456789", null, null, null, null));
        await db.SaveChangesAsync();

        var response = await app.CreateClient().GetAsync("/api/v1/customers?pageSize=100");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(1, json.RootElement.GetProperty("page").GetInt32());
        Assert.Equal(100, json.RootElement.GetProperty("pageSize").GetInt32());
    }

    [Fact]
    public async Task EstimateDetail_ReturnsCustomerNameForFrontend()
    {
        await using var app = new TestApiFactory();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SoluremantDbContext>();
        var customer = new soluremant.Domain.Entities.Customer(soluremant.Domain.Entities.CustomerType.Company, "Constructora Ejemplo SAC", "20123456789", null, null, null, null);
        var estimate = new soluremant.Domain.Entities.Estimate("PRE-2026-000001", 1, customer.Id, null, "Obra", null, "PEN", null, "test");
        estimate.AddOtherExpense("Permiso", 1m, 100m, null);
        db.AddRange(customer, estimate);
        await db.SaveChangesAsync();

        var response = await app.CreateClient().GetAsync($"/api/v1/estimates/{estimate.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Constructora Ejemplo SAC", json.RootElement.GetProperty("customer").GetString());
        Assert.Equal(100m, json.RootElement.GetProperty("directCost").GetDecimal());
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
                var databaseName = Guid.NewGuid().ToString();
                services.RemoveAll<DbContextOptions>();
                services.RemoveAll<DbContextOptions<SoluremantDbContext>>();
                services.RemoveAll<SoluremantDbContext>();
                services.AddDbContext<SoluremantDbContext>(options => options.UseInMemoryDatabase(databaseName));
            });
        }
    }
}
