using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RequestsManagement.Core.DB;
using Xunit;

namespace RequestsManagement.Tests.Integration;

/// <summary>
/// Runs the real API in-process against a real SQL Server (LocalDB) database created for this test run.
/// SQL Server is used on purpose (not InMemory/SQLite): the tests depend on rowversion,
/// conditional UPDATE and transactions - exactly what an in-memory substitute does not reproduce.
/// The database is created by the app's own migrations + seeder and dropped at the end.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const int SeedCount = 300;

    private readonly string _connectionString =
        $"Server=(localdb)\\MSSQLLocalDB;Database=RequestsManagement_Tests_{Guid.NewGuid():N};Trusted_Connection=True;TrustServerCertificate=True;";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", _connectionString);
        builder.UseSetting("Seed:RequestCount", SeedCount.ToString());
    }

    public Task InitializeAsync()
    {
        // Touching Services starts the host -> migrations + seeding run.
        _ = Services;
        return Task.CompletedTask;
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        using (var scope = Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureDeletedAsync();
        }
        await base.DisposeAsync();
    }

    public async Task<T> WithDbAsync<T>(Func<AppDbContext, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
