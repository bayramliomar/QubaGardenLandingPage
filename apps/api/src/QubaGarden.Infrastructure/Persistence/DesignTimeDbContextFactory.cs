using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace QubaGarden.Infrastructure.Persistence;

/// <summary>
/// Yalnız <c>dotnet ef</c> alətləri üçün. Migration yaratmaq canlı DB tələb etmir —
/// bu connection string heç vaxt açılmır.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<QubaGardenDbContext>
{
    public QubaGardenDbContext CreateDbContext(string[] args)
    {
        // Real connection string konfiqurasiyadan gəlir (SECURITY.md §3) —
        // burada yalnız sxem generasiyası üçün yer tutucudur.
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__Postgres")
            ?? "Host=localhost;Port=5432;Database=qubagarden;Username=postgres";

        var options = new DbContextOptionsBuilder<QubaGardenDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__migrations"))
            .Options;

        return new QubaGardenDbContext(options);
    }
}
