using Microsoft.EntityFrameworkCore;
using soluremant.Infrastructure.Persistence;

namespace soluremant.Application.Tests;

public sealed class DevelopmentSeederTests
{
    [Fact]
    public async Task Seeder_CreatesAcceptanceScenarioCatalogData()
    {
        var options = new DbContextOptionsBuilder<SoluremantDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new SoluremantDbContext(options);

        await new DevelopmentSeeder(db).SeedAsync(CancellationToken.None);

        Assert.Equal(2, await db.Customers.CountAsync());
        Assert.True(await db.Workers.AnyAsync(x => x.Specialty.Contains("Gasfitero")));
        Assert.True(await db.Materials.AnyAsync(x => x.Name.Contains("Cemento") && x.DefaultUnitCost == 32m));
        Assert.True(await db.Tools.AnyAsync(x => x.Name.Contains("Mezcladora")));
        Assert.True(await db.Estimates.AnyAsync(x => x.FinalPrice > 0));
    }
}
