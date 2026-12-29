using QubaGarden.Application.Admin;
using QubaGarden.Application.Alerts;
using QubaGarden.Application.Bookings;
using QubaGarden.Application.Visits;
using QubaGarden.Infrastructure;

namespace QubaGarden.Bot;

/// <summary>
/// Sahibkarın yeganə Telegram botu: panelin linki, xidmətlərin vəziyyəti, girişlər və xətalar.
/// Yeni xəbər və əmrlər bura əlavə olunur, ayrıca bot yaradılmır.
/// Bazaya yazdıqları: ünvanın blokdan çıxması, endirimə cavab, rezervasiyanın təsdiqi və onun günlərinin bağlanması.
/// Panelə girə, günləri aça və saytı dəyişə bilmir.
/// </summary>
public static class BotHost
{
    public static async Task<int> Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);
        builder.Services.AddTelegram();
        builder.Services.AddSingleton(TimeProvider.System);

        if (args is ["pair", ..])
        {
            builder.Logging.ClearProviders();
            builder.Services.AddSingleton<Pairing>();
            using var pairing = builder.Build();
            return await pairing.Services.GetRequiredService<Pairing>().RunAsync(Console.Error, Console.Out).ConfigureAwait(false);
        }

        builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("ConnectionStrings:Postgres təyin edilməyib."));
        builder.Services.AddAlerts();
        builder.Services.AddScoped<FindAlerts>();
        builder.Services.AddSingleton(RefreshPages.Read(builder.Configuration));
        builder.Services.AddScoped<RemindRefresh>();
        builder.Services.AddBookingStore();
        builder.Services.AddScoped<ManageBookings>();
        builder.Services.AddScoped<GetBookings>();
        builder.Services.AddScoped<FindBookingNews>();
        builder.Services.AddScoped<AddressGuard>();
        builder.Services.AddScoped<GetVisitStats>();
        builder.Services.AddScoped<VisitReports>();
        builder.Services.AddSingleton<ServiceAlerts>();
        builder.Services.AddSingleton<SendBackup>();
        builder.Logging.AddErrorReports(builder.Configuration, "bot");
        builder.Services.AddSingleton(BotOptions.Read(builder.Configuration));
        builder.Services.AddHostedService<CommandWorker>();
        builder.Services.AddHostedService<AlertWorker>();

        await builder.Build().RunAsync().ConfigureAwait(false);
        return 0;
    }
}
