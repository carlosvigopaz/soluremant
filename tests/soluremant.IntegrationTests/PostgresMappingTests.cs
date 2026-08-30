using Microsoft.EntityFrameworkCore;
using soluremant.Domain.Entities;
using soluremant.Infrastructure.Persistence;
using Testcontainers.PostgreSql;
using Xunit.Sdk;

namespace soluremant.IntegrationTests;

public sealed class PostgresMappingTests
{
    [SkippableFact]
    public async Task EfMappings_PersistEstimateWithSnapshotLines()
    {
        Skip.IfNot(await DockerIsAvailable(), "Docker is not running; skipping Testcontainers PostgreSQL integration test.");

        await using var postgres = new PostgreSqlBuilder("postgres:18-alpine")
            .WithDatabase("soluremant_tests")
            .WithUsername("soluremant")
            .WithPassword("soluremant")
            .Build();
        await postgres.StartAsync();

        var options = new DbContextOptionsBuilder<SoluremantDbContext>()
            .UseNpgsql(postgres.GetConnectionString())
            .Options;

        await using var db = new SoluremantDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var customer = new Customer(CustomerType.Company, "Constructora Ejemplo SAC", "20123456789", null, null, null, null);
        var material = new Material("Cemento", "bolsa", 32m, null, null, null);
        var estimate = new Estimate("PRE-2026-000001", 1, customer.Id, null, "Obra", null, "PEN", null, "test");
        estimate.AddMaterialLine(material.Id, material.Name, material.UnitOfMeasure, 20m, material.DefaultUnitCost, null);
        db.AddRange(customer, material, estimate);
        await db.SaveChangesAsync();

        material.Update("Cemento", "bolsa", 45m, null, null, null);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var saved = await db.Estimates.Include(x => x.MaterialLines).SingleAsync();
        Assert.Equal(640m, saved.MaterialCost);
        Assert.Equal(32m, saved.MaterialLines.Single().UnitCostSnapshot);
    }

    private static async Task<bool> DockerIsAvailable()
    {
        try
        {
            using var process = new System.Diagnostics.Process();
            process.StartInfo.FileName = "docker";
            process.StartInfo.ArgumentList.Add("info");
            process.StartInfo.RedirectStandardOutput = true;
            process.StartInfo.RedirectStandardError = true;
            process.StartInfo.UseShellExecute = false;
            process.Start();
            var completed = await Task.Run(() => process.WaitForExit(5000));
            return completed && process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}
