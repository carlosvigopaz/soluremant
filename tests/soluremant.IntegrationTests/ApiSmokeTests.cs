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
    public async Task Viewer_CannotCreateUpdateOrDeleteCustomer()
    {
        await using var app = new TestApiFactory();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SoluremantDbContext>();
        var customer = new soluremant.Domain.Entities.Customer(soluremant.Domain.Entities.CustomerType.Company, "Empresa Original", "20111111111", null, null, null, null);
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Roles", "Viewer");

        var createResponse = await client.PostAsJsonAsync("/api/v1/customers", new
        {
            type = 2,
            displayName = "Empresa",
            documentNumber = "20999999999",
            email = "test@example.test",
            telephone = "999",
            address = "Lima",
            notes = ""
        });
        var updateResponse = await client.PutAsJsonAsync($"/api/v1/customers/{customer.Id}", new
        {
            type = 2,
            displayName = "Empresa Editada",
            documentNumber = "20222222222",
            email = "edit@example.test",
            telephone = "999",
            address = "Lima",
            notes = ""
        });
        var deleteResponse = await client.DeleteAsync($"/api/v1/customers/{customer.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, createResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, updateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, deleteResponse.StatusCode);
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

    [Fact]
    public async Task DeleteMaterial_DeactivatesWithoutChangingExistingEstimate()
    {
        await using var app = new TestApiFactory();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SoluremantDbContext>();
        var customer = new soluremant.Domain.Entities.Customer(soluremant.Domain.Entities.CustomerType.Company, "Constructora Ejemplo SAC", "20123456789", null, null, null, null);
        var material = new soluremant.Domain.Entities.Material("Pintura", "galon", 80m, null, null, null);
        var estimate = new soluremant.Domain.Entities.Estimate("PRE-2026-000002", 1, customer.Id, null, "Pintado", null, "PEN", null, "test");
        estimate.AddMaterialLine(material.Id, material.Name, material.UnitOfMeasure, 2m, material.DefaultUnitCost, null);
        db.AddRange(customer, material, estimate);
        await db.SaveChangesAsync();

        var response = await app.CreateClient().DeleteAsync($"/api/v1/materials/{material.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var detail = await app.CreateClient().GetAsync($"/api/v1/estimates/{estimate.Id}");
        using var json = JsonDocument.Parse(await detail.Content.ReadAsStringAsync());
        Assert.Equal(160m, json.RootElement.GetProperty("directCost").GetDecimal());
        Assert.False(await db.Materials.Where(x => x.Id == material.Id).Select(x => x.Active).SingleAsync());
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
