using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using soluremant.Infrastructure.Persistence;

namespace soluremant.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("postgresdb")
            ?? configuration.GetConnectionString("DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=soluremant;Username=soluremant;Password=soluremant_dev_password";

        services.AddDbContext<SoluremantDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<DevelopmentSeeder>();
        return services;
    }
}
