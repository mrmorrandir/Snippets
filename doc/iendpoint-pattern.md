# IEndpoint Pattern – Minimal API Auto-Registrierung

Statt alle Endpunkte in `Program.cs` zu registrieren, implementiert jede Endpoint-Klasse das Interface `IEndpoint`. Per Reflection werden alle Implementierungen aus den angegebenen Assemblies automatisch entdeckt und registriert.

## Beteiligte Dateien

| Datei | Beschreibung |
|---|---|
| [src/API/Endpoints/Common/IEndpoint.cs](../src/API/Endpoints/Common/IEndpoint.cs) | Interface mit einer Methode: `Register(WebApplication)` |
| [src/API/Endpoints/Common/DependencyInjection.cs](../src/API/Endpoints/Common/DependencyInjection.cs) | `AddEndpoints()` / `UseEndpoints()` Extension-Methoden |
| [src/API/Endpoints/Deviations/Stream/DeviationStreamEndpoint.cs](../src/API/Endpoints/Deviations/Stream/DeviationStreamEndpoint.cs) | Beispiel-Implementierung (SSE-Endpunkt) |

---

## Interface

```csharp
public interface IEndpoint
{
    void Register(WebApplication app);
}
```

---

## Automatische Entdeckung

`AddEndpoints()` scannt die Assemblies und registriert alle konkreten `IEndpoint`-Typen als Scoped-Services:

```csharp
public static IServiceCollection AddEndpoints(this IServiceCollection services, params Assembly[] assemblies)
{
    if (assemblies.Length == 0)
        assemblies = [Assembly.GetEntryAssembly()!];

    var endpoints = assemblies
        .SelectMany(a => a.GetTypes())
        .Where(t => t is { IsAbstract: false, IsInterface: false })
        .Where(t => typeof(IEndpoint).IsAssignableFrom(t));

    foreach (var endpoint in endpoints)
        services.AddScoped(typeof(IEndpoint), endpoint);

    return services;
}
```

`UseEndpoints()` löst alle registrierten `IEndpoint`-Instanzen auf und ruft `Register` auf:

```csharp
public static WebApplication UseEndpoints(this WebApplication app)
{
    using var scope = app.Services.CreateScope();
    foreach (var endpoint in scope.ServiceProvider.GetServices<IEndpoint>())
        endpoint.Register(app);
    return app;
}
```

`UseEndpoints()` konfiguriert außerdem eingebettete statische Dateien (`wwwroot`) aus der Assembly.

---

## Beispiel-Implementierung

```csharp
internal class DeviationStreamEndpoint : IEndpoint
{
    public void Register(WebApplication app)
    {
        app.MapGet("/api/deviations/stream", HandleAsync)
            .WithTags("Deviations")
            .WithSummary("Stream active deviations for today")
            .RequireAuthorization();
    }

    private static async Task HandleAsync(HttpContext context, ...) { ... }
}
```

---

## Registrierung (Program.cs)

```csharp
builder.Services.AddEndpoints();      // oder: AddEndpoints(typeof(MyEndpoint).Assembly)
// ...
app.UseEndpoints();
```
