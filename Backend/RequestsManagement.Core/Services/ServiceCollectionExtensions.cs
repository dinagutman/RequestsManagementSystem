using Microsoft.Extensions.DependencyInjection;
using RequestsManagement.Core.Services.Caching;
using RequestsManagement.Core.Services.IServices;
using RequestsManagement.Core.Services.Mapping;
using RequestsManagement.Core.Services.Services;

namespace RequestsManagement.Core.Services;

/// <summary>
/// Extension methods for registering Services in DI container.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers AutoMapper, cache and Application Services.
    /// </summary>
    public static IServiceCollection RegisterServices(this IServiceCollection services)
    {
        // AutoMapper
        services.AddAutoMapper(typeof(MappingProfile));

        // Cache - Singleton: one cache (and one version counter) per server instance.
        services.AddMemoryCache();
        services.AddSingleton<AggregationsCache>();

        // Application Services - Scoped: they use the scoped DbContext.
        services.AddScoped<IRequestService, RequestService>();
        services.AddScoped<DataSeederService>();

        return services;
    }
}
