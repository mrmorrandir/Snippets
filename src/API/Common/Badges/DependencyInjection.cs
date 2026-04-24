using Herkules.Platform.API.Core.Common.Badges;

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

public static partial class DependencyInjection
{
    /// <summary>
    /// Registers the necessary services for badge creation in the dependency injection container.
    /// </summary>
    /// <param name="services">The service collection to which the badge services will be added.</param>
    /// <returns>The updated service collection with the badge services registered.</returns>
    /// <seealso cref="BadgeBuilder"/>
    public static IServiceCollection AddBadges(this IServiceCollection services)
    {
        services.AddTransient<BadgeBuilder>();
        return services;
    }
}