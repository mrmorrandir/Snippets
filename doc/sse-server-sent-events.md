# Server-Sent Events (SSE)

Echtzeit-Push vom Server zum Browser ohne WebSocket. Der Client hält eine einzelne HTTP-Verbindung offen; der Server schreibt Ereignisse im `text/event-stream`-Format darauf.

## Beteiligte Dateien

| Datei | Beschreibung |
|---|---|
| [src/API/Endpoints/Deviations/Stream/DeviationStreamEndpoint.cs](../src/API/Endpoints/Deviations/Stream/DeviationStreamEndpoint.cs) | Minimal-API-Endpunkt – nimmt SSE-Verbindungen entgegen |
| [src/Infrastructure/Services/DeviationChangeNotifier.cs](../src/Infrastructure/Services/DeviationChangeNotifier.cs) | Singleton-Fan-out – verteilt Änderungs­meldungen an alle aktiven Clients |

---

## DeviationChangeNotifier

Jeder verbundene Client bekommt einen eigenen `Channel<string>`. Der Notifier hält eine Liste davon; bei einer Daten­änderung schreibt er in alle Kanäle.

```csharp
// Singleton-Felder
private readonly List<Channel<string>> _clients = [];
private readonly object _lock = new();

public Channel<string> Subscribe()
{
    var channel = Channel.CreateUnbounded<string>();
    lock (_lock)
        _clients.Add(channel);
    return channel;
}

public void Unsubscribe(Channel<string> channel)
{
    lock (_lock)
        _clients.Remove(channel);
    channel.Writer.TryComplete();
}

public async Task NotifyAllAsync(string message = "update")
{
    List<Channel<string>> snapshot;
    lock (_lock)
        snapshot = [.._clients];          // Snapshot → Lock sofort freigeben

    foreach (var client in snapshot)
        await client.Writer.WriteAsync(message);
}
```

> `Unsubscribe` muss im `finally`-Block des Endpoints aufgerufen werden, sonst Memory-Leak.

---

## DeviationStreamEndpoint

Der Endpunkt setzt die nötigen SSE-Response-Header, startet einen Heartbeat-Task (verhindert Proxy-Timeouts), schickt sofort einen initialen Snapshot und wartet dann auf Kanal-Nachrichten.

```csharp
// Response-Header für SSE + Proxy-Kompatibilität
context.Response.Headers.ContentType  = "text/event-stream";
context.Response.Headers.CacheControl = "no-cache";
context.Response.Headers["X-Accel-Buffering"] = "no";      // nginx/Traefik
context.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
```

Ein `SemaphoreSlim(1,1)` schützt das gleichzeitige Schreiben aus Heartbeat- und Update-Task, da `HttpResponse` nicht thread-safe ist:

```csharp
var writeLock = new SemaphoreSlim(1, 1);

async Task WriteAsync(string text)
{
    await writeLock.WaitAsync(ct);
    try
    {
        await context.Response.WriteAsync(text, ct);
        await context.Response.Body.FlushAsync(ct);
    }
    finally { writeLock.Release(); }
}
```

Heartbeat alle 30 s – SSE-Kommentare werden vom Browser ignoriert:

```csharp
_ = Task.Run(async () =>
{
    while (!ct.IsCancellationRequested)
    {
        await Task.Delay(TimeSpan.FromSeconds(30), ct);
        await WriteAsync(": heartbeat\n\n");
    }
}, ct);
```

Event-Format: `event: <name>\ndata: <json>\n\n`

```csharp
await WriteAsync($"event: update\ndata: {json}\n\n");
```

---

## Verwendung (Client-seitig, JavaScript)

```js
const source = new EventSource('/api/deviations/stream');
source.addEventListener('update', e => {
    const deviations = JSON.parse(e.data);
    render(deviations);
});
```

Beispiel: [src/API/wwwroot/js/deviations.js](../src/API/wwwroot/js/deviations.js)

---

## Abhängigkeiten / DI-Registrierung

`DeviationChangeNotifier` muss als **Singleton** registriert sein (Zustand über alle Requests hinweg). `DeviationStreamEndpoint` wird über das `IEndpoint`-Pattern auto-registriert – siehe [iendpoint-pattern.md](iendpoint-pattern.md).
