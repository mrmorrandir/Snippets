# CQRS Pipeline Behaviours (MediatR-Style)

Pipeline-Behaviours werden als Decorator-Chain vor und nach jedem Command/Query-Handler ausgeführt. Die Snippets verwenden `Mediator` (Mediator.SourceGenerator oder ähnlich), das Interface `IPipelineBehavior<TRequest, TResponse>` mit `ValueTask`.

## Beteiligte Dateien

| Datei | Beschreibung |
|---|---|
| [src/Application/Behaviours/ValidationBehaviour.cs](../src/Application/Behaviours/ValidationBehaviour.cs) | FluentValidation – bricht bei Fehlern als `Result.Fail` ab |
| [src/Application/Behaviours/UnhandledExceptionBehaviour.cs](../src/Application/Behaviours/UnhandledExceptionBehaviour.cs) | Fängt Exceptions und gibt `Result.Fail(ExceptionalError)` zurück |
| [src/Application/Behaviours/PerformanceBehaviour.cs](../src/Application/Behaviours/PerformanceBehaviour.cs) | Stopwatch-Log – Warning bei Überschreitung des Schwellwerts |
| [src/Application/Behaviours/LoggingBehaviour.cs](../src/Application/Behaviours/LoggingBehaviour.cs) | Einfaches Request/Response-Logging |
| [src/Application/Behaviours/CqrsLoggingBehaviour.cs](../src/Application/Behaviours/CqrsLoggingBehaviour.cs) | DB-Audit-Log aller CQRS-Operationen |
| [src/Application/Behaviours/CqrsLoggingOptions.cs](../src/Application/Behaviours/CqrsLoggingOptions.cs) | Konfiguration: ausgeschlossene Namespaces/Namen |
| [src/Application/Common/CqrsJsonSerializerOptions.cs](../src/Application/Common/CqrsJsonSerializerOptions.cs) | Gemeinsame `JsonSerializerOptions` für CQRS-Serialisierung |

---

## ValidationBehaviour

Führt alle registrierten `IValidator<TRequest>` aus und gibt bei Fehlern sofort ein `Result.Fail` zurück – ohne den eigentlichen Handler aufzurufen:

```csharp
public async ValueTask<TResponse> Handle(TRequest request, MessageHandlerDelegate<TRequest, TResponse> next, CancellationToken ct)
{
    if (!_validators.Any())
        return await next(request, ct);

    var failures = (await Task.WhenAll(_validators.Select(v => v.ValidateAsync(request, ct))))
        .SelectMany(r => r.Errors)
        .ToList();

    if (!failures.Any())
        return await next(request, ct);

    // Reflection, da TResponse generisch ist (Result oder Result<T>)
    var genericType = typeof(TResponse).GetGenericArguments()[0];
    var failMethod = typeof(Result)
        .GetMethod(nameof(Result.Fail), 1, [typeof(IError)])!
        .MakeGenericMethod(genericType);
    return (TResponse)failMethod.Invoke(null, [new Error("Validation").CausedBy(...)])!;
}
```

---

## UnhandledExceptionBehaviour

Wandelt jede unbehandelte Exception in ein `Result.Fail(new ExceptionalError(ex))` um, sodass der Aufrufer nie eine Exception bekommt:

```csharp
catch (Exception ex)
{
    _logger.LogError(ex, "Unhandled exception for {RequestType}", typeof(TRequest).Name);

    var failMethod = typeof(Result)
        .GetMethod(nameof(Result.Fail), 1, [typeof(IError)])!
        .MakeGenericMethod(genericType);
    return (TResponse)failMethod.Invoke(null, [new ExceptionalError(ex)])!;
}
```

---

## PerformanceBehaviour

Konfigurierbare Warnschwelle (Standard: 1000 ms):

```csharp
public PerformanceBehaviour(ILogger<...> logger, int millisecondsWarningThreshold = 1000) { ... }

// Nach dem Handler-Aufruf:
if (elapsedMilliseconds > _millisecondsWarningThreshold)
    _logger.LogWarning("Long Running Request: {Name} ({ElapsedMilliseconds}ms)", requestName, elapsed);
```

---

## CqrsLoggingBehaviour

Schreibt jede CQRS-Operation als `CqrsLog`-Eintrag in die Datenbank. Unterstützt Namespace- und Namens-Filter zum Ausschließen von noise-lastigen Queries:

```csharp
// Filter: Namespaces / Namen überspringen
if (_options.Value.ExcludedNamespaces?.Any(ns =>
        typeof(TRequest).Namespace?.StartsWith(ns) == true) == true)
    return response;

var cqrsLog = new CqrsLog
{
    Timestamp             = DateTimeOffset.UtcNow,
    Name                  = typeof(TRequest).Name,
    DurationMilliseconds  = stopwatch.ElapsedMilliseconds,
    IsSuccess             = response.IsSuccess,
    IsSimulation          = _simulation.IsEnabled,
    InputJson             = JsonSerializer.Serialize(request, CqrsJsonSerializerOptions.Default),
    OutputJson / Errors   = /* je nach IsSuccess */
};
```

Konfiguration:
```json
"CqrsLogging": {
  "ExcludedNamespaces": ["MyApp.Application.Queries.Health"],
  "ExcludedNames": ["Ping"]
}
```

---

## Registrierungs-Reihenfolge

Die Behaviours werden in der Reihenfolge ausgeführt, in der sie registriert werden (äußerster Decorator zuerst):

```csharp
services.AddMediator(options =>
{
    options.AddOpenBehavior(typeof(UnhandledExceptionBehaviour<,>));
    options.AddOpenBehavior(typeof(ValidationBehaviour<,>));
    options.AddOpenBehavior(typeof(PerformanceBehaviour<,>));
    options.AddOpenBehavior(typeof(CqrsLoggingBehaviour<,>));
    options.AddOpenBehavior(typeof(LoggingBehaviour<,>));
});
```
