using Herkules.Platform.API.Core.Middlewares;
using Herkules.Platform.API.Core.Middlewares.SimulationHeader;

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

public static partial class DependencyInjection
{
    public static IApplicationBuilder UseSimulationHeaderMiddleware(this IApplicationBuilder app)
    {
        return app.UseMiddleware<SimulationHeaderMiddleware>();
    }
}