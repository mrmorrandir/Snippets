using System.Text.Json;
using System.Text.Json.Serialization;
using GearNexus.DeviationReleases.API.Endpoints.Common;
using GearNexus.DeviationReleases.Infrastructure.Services;
using Microsoft.AspNetCore.Http.Features;

namespace GearNexus.DeviationReleases.API.Endpoints.Deviations.Stream;

internal class DeviationStreamEndpoint : IEndpoint
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public void Register(WebApplication app)
    {
        app.MapGet("/api/deviations/stream", HandleAsync)
            .WithTags("Deviations")
            .WithName("Deviations_Stream")
            .Produces(StatusCodes.Status200OK)
            .WithSummary("Stream active deviations for today")
            .WithDescription("Streams active deviations for today as Server-Sent Events (SSE). The stream sends an initial snapshot of active deviations immediately upon connection, followed by real-time updates whenever the set of active deviations changes. This endpoint is ideal for clients that want to display a live-updating list of active deviations without needing to poll the server.")
            .RequireAuthorization();
    }

    private static async Task HandleAsync(
        HttpContext context,
        DeviationChangeNotifier notifier,
        IDeviationService deviationService,
        CancellationToken ct)
    {
        context.Response.Headers.ContentType  = "text/event-stream";
        context.Response.Headers.CacheControl = "no-cache";
        context.Response.Headers["X-Accel-Buffering"] = "no";
        context.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();

        // SemaphoreSlim guards concurrent writes from the heartbeat task and the
        // update loop — HttpResponse is not thread-safe.
        var writeLock = new SemaphoreSlim(1, 1);

        async Task WriteAsync(string text)
        {
            await writeLock.WaitAsync(ct);
            try
            {
                await context.Response.WriteAsync(text, ct);
                await context.Response.Body.FlushAsync(ct);
            }
            finally
            {
                writeLock.Release();
            }
        }

        var channel = notifier.Subscribe();

        // Heartbeat — keeps the connection alive through Traefik / nginx proxies.
        // SSE comments (": …") are silently ignored by browsers.
        _ = Task.Run(async () =>
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    await Task.Delay(TimeSpan.FromSeconds(30), ct);
                    await WriteAsync(": heartbeat\n\n");
                }
            }
            catch (OperationCanceledException) { }
        }, ct);

        // Send an initial snapshot so the client is up-to-date immediately
        // without waiting for the first change.
        var initial = await deviationService.GetActiveTodayAsync(ct);
        if (initial.IsSuccess)
        {
            var json = JsonSerializer.Serialize(initial.Value, _jsonOptions);
            await WriteAsync($"event: update\ndata: {json}\n\n");
        }

        try
        {
            await foreach (var _ in channel.Reader.ReadAllAsync(ct))
            {
                var result = await deviationService.GetActiveTodayAsync(ct);
                if (result.IsSuccess)
                {
                    var json = JsonSerializer.Serialize(result.Value, _jsonOptions);
                    await WriteAsync($"event: update\ndata: {json}\n\n");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Client disconnected — normal, not an error.
        }
        finally
        {
            notifier.Unsubscribe(channel);
        }
    }
}
