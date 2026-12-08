using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RequestsManagement.Core.DB.Infrastructure;
using RequestsManagement.Core.DB.Infrastructure.IRepositories;
using RequestsManagement.Core.DB.Infrastructure.Repositories;

namespace RequestsManagement.Core.DB;

/// <summary>
/// Extension methods for registering DB services in DI container.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers DbContext and Repositories.
    /// </summary>
    public static IServiceCollection RegisterDB(this IServiceCollection services, string connectionString)
    {
        // Database Context
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString));

        // Repositories
        RegisterRepositories(services);

        return services;
    }

    private static void RegisterRepositories(IServiceCollection services)
    {
        services.AddScoped<IRequestRepository, RequestRepository>();
    }
}
