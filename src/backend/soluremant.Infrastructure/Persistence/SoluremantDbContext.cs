using Microsoft.EntityFrameworkCore;
using soluremant.Domain.Entities;

namespace soluremant.Infrastructure.Persistence;

public sealed class SoluremantDbContext(DbContextOptions<SoluremantDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Worker> Workers => Set<Worker>();
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<Tool> Tools => Set<Tool>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Estimate> Estimates => Set<Estimate>();
    public DbSet<ApplicationSetting> ApplicationSettings => Set<ApplicationSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("soluremant");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SoluremantDbContext).Assembly);
    }
}
