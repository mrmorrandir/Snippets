using Herkules.Platform.Application.Core.Simulation;

namespace Herkules.Platform.API.Core.Middlewares.SimulationHeader;

/// <summary>
/// Middleware responsible for managing simulation mode by checking the "X-Simulation" HTTP request header.
/// </summary>
/// <remarks>
/// The middleware inspects the "X-Simulation" header in incoming HTTP requests.
/// If the header value is "true" (case insensitive), it enables simulation mode using the provided ISimulationManager instance.
/// If the header value is not "true" it disables simulation mode.
/// If the header is not present, the simulation mode remains unchanged (as in appsettings).
/// This middleware then forwards the request to the next component in the pipeline.
/// </remarks>
/// <example>
/// This middleware should be added to the application's pipeline configuration,
/// ensuring it is executed for incoming requests that might require simulation mode.
/// Ensure an implementation of ISimulationManager is registered in the dependency injection container.
/// </example>
public class SimulationHeaderMiddleware
{
    private readonly RequestDelegate _next;

    /// <summary>
    /// Middleware responsible for enabling or disabling simulation mode based on the "X-Simulation" HTTP request header.
    /// </summary>
    public SimulationHeaderMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    /// <summary>
    /// Processes the incoming HTTP request to check for an "X-Simulation" header and enables or disables simulation mode accordingly.
    /// </summary>
    /// <param name="context">The HttpContext for the current HTTP request.</param>
    /// <param name="simulationManager">The service responsible for managing simulation mode state.</param>
    /// <returns>A Task that represents the asynchronous execution of the middleware operation.</returns>
    public async Task InvokeAsync(HttpContext context, ISimulationManager simulationManager)
    {
        if (context.Request.Headers.ContainsKey("X-Simulation"))
        {
            var simulationHeader = context.Request.Headers["X-Simulation"].ToString();
            if (simulationHeader.Equals("true", StringComparison.OrdinalIgnoreCase))
                simulationManager.Enable();
            else
                simulationManager.Disable();
        }

        // Call the next middleware in the pipeline
        await _next(context);
    }
}