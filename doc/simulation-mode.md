# Simulation Mode – X-Simulation Header

Ermöglicht es, einzelne HTTP-Requests in einen "Simulation"-Modus zu versetzen, ohne die globale Konfiguration zu ändern. Nützlich für Tests im Frontend gegen eine Produktiv-API.

## Beteiligte Dateien

| Datei | Beschreibung |
|---|---|
| [src/API/Middlewares/Middlewares/SimulationHeader/SimulationHeaderMiddleware.cs](../src/API/Middlewares/Middlewares/SimulationHeader/SimulationHeaderMiddleware.cs) | Middleware: liest `X-Simulation`-Header und setzt `ISimulationManager` |
| [src/API/Middlewares/Middlewares/SimulationHeader/DependencyInjection.cs](../src/API/Middlewares/Middlewares/SimulationHeader/DependencyInjection.cs) | `UseSimulationHeaderMiddleware()` Extension |
| [src/API/Middlewares/Swagger/AddOptionalSimulationHeaderParameterOperationFilter.cs](../src/API/Middlewares/Swagger/AddOptionalSimulationHeaderParameterOperationFilter.cs) | Swagger-Filter: macht den Header in der UI sichtbar |

---

## Middleware

Wenn der Header vorhanden ist, wird Simulation ein- oder ausgeschaltet. Fehlt der Header, bleibt der Standardwert aus `appsettings` erhalten:

```csharp
public async Task InvokeAsync(HttpContext context, ISimulationManager simulationManager)
{
    if (context.Request.Headers.ContainsKey("X-Simulation"))
    {
        var value = context.Request.Headers["X-Simulation"].ToString();
        if (value.Equals("true", StringComparison.OrdinalIgnoreCase))
            simulationManager.Enable();
        else
            simulationManager.Disable();
    }

    await _next(context);
}
```

---

## Swagger-Integration

Der `AddOptionalSimulationHeaderParameterOperationFilter` fügt allen Operationen einen optionalen `X-Simulation`-Parameter hinzu:

```csharp
operation.Parameters.Add(new OpenApiParameter
{
    Name        = "X-Simulation",
    In          = ParameterLocation.Header,
    Required    = false,
    Description = "Enable / Disable simulation mode for this request.",
    Schema = new OpenApiSchema
    {
        Type = "boolean",
        Enum = [new OpenApiString("true"), new OpenApiString("false")]
    }
});
```

---

## Registrierung (Program.cs)

```csharp
// ISimulationManager muss als Scoped registriert sein
builder.Services.AddScoped<ISimulationManager, SimulationManager>();
builder.Services.AddScoped<ISimulation>(sp => sp.GetRequiredService<ISimulationManager>());

// ...
app.UseSimulationHeaderMiddleware();
```

> `ISimulationManager` (Schreiben) und `ISimulation` (Lesen) sind bewusst getrennte Interfaces – Handler und Services bekommen nur Lesezugriff via `ISimulation`.
