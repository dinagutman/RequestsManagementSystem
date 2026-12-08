using Microsoft.EntityFrameworkCore;
using RequestsManagement.Core.DB;
using RequestsManagement.Core.Services.Services;

namespace RequestsManagement.Api;

/// <summary>
/// Applies EF Core migrations and seeds the test data on startup.
/// Run with "--reseed" to delete all requests/history and generate the test data again.
/// </summary>
public static class DatabaseInitializer
{
    public const string ReseedArgument = "--reseed";

    public static async Task InitializeAsync(WebApplication app, string[] args)
    {
        using var scope = app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var seeder = scope.ServiceProvider.GetRequiredService<DataSeederService>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializer));

        int seedCount = app.Configuration.GetValue("Seed:RequestCount", 100_000);

        await EnsureNotLegacySchemaAsync(context);
        await context.Database.MigrateAsync();

        if (args.Contains(ReseedArgument, StringComparer.OrdinalIgnoreCase))
        {
            logger.LogInformation("Re-creating test data ({Count} requests)...", seedCount);
            await seeder.ReseedAsync(seedCount);
        }
        else
        {
            await seeder.SeedAsync(seedCount);
        }
    }

    /// <summary>
    /// The first version of the project created the schema with EnsureCreated (no migrations history).
    /// Such a database cannot be migrated - stop with a clear message instead of a confusing SQL error.
    /// </summary>
    private static async Task EnsureNotLegacySchemaAsync(AppDbContext context)
    {
        if (!await context.Database.CanConnectAsync())
            return;

        const string sql = """
            SELECT CASE WHEN OBJECT_ID('dbo.Requests') IS NOT NULL
                         AND OBJECT_ID('dbo.__EFMigrationsHistory') IS NULL THEN 1 ELSE 0 END AS [Value]
            """;

        bool isLegacy = await context.Database.SqlQueryRaw<int>(sql).SingleAsync() == 1;
        if (isLegacy)
        {
            throw new InvalidOperationException(
                "The database was created by an older version of the project (without migrations). " +
                "Drop it once and start again: sqlcmd -S \"(localdb)\\MSSQLLocalDB\" -Q \"DROP DATABASE RequestsManagement\"");
        }
    }
}
