using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Tracker.Kit;

public static class KitServiceCollectionExtensions
{
    /// <summary>
    /// Adds the shared shell: options, toasts and a default (empty) search.
    /// Register your own <see cref="ISearchProvider"/> to make Ctrl+K find your things.
    /// </summary>
    public static IServiceCollection AddTrackerKit(this IServiceCollection services, Action<KitOptions> configure)
    {
        services.Configure(configure);
        services.AddScoped<Toasts>();
        services.TryAddScoped<ISearchProvider, NoSearch>();
        return services;
    }
}
