using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QubaGarden.Infrastructure.Persistence;

namespace QubaGarden.Infrastructure;

/// <summary>Infrastructure qatının DI qeydiyyatı — kompozisiya kökü burada bitir.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<QubaGardenDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsHistoryTable("__migrations");
                npgsql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorCodesToAdd: null);
            }));

        return services;
    }
}
