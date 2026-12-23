using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QubaGarden.Application.Abstractions;
using QubaGarden.Infrastructure.Calendar;
using QubaGarden.Infrastructure.Persistence;
using QubaGarden.Infrastructure.Persistence.Repositories;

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

        // Oxuma portları. Yazma portu qəsdən qeydiyyatdan keçmir — shadow rejimdə
        // heç bir use case yaza bilməməlidir (ROADMAP Mərhələ 4).
        services.AddScoped<IBlockReader, BlockRepository>();
        services.AddScoped<IChannelListingReader, ChannelListingRepository>();

        // Parse saf əməliyyatdır — vəziyyət saxlamır.
        services.AddSingleton<IIcsParser, IcsParser>();

        return services;
    }
}
