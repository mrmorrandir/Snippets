# Exception Handling Middleware

Globale letzte Verteidigungslinie gegen unbehandelte Exceptions in der HTTP-Pipeline. Gibt eine standardisierte JSON-Fehlerantwort zurück, anstatt den Server abstürzen zu lassen.

## Beteiligte Dateien

| Datei | Beschreibung |
|---|---|
| [src/API/Middlewares/Exceptions/ExceptionHandlingMiddleware.cs](../src/API/Middlewares/Exceptions/ExceptionHandlingMiddleware.cs) | Die Middleware |
| [src/API/Middlewares/Exceptions/DependencyInjection.cs](../src/API/Middlewares/Exceptions/DependencyInjection.cs) | `UseExceptionHandlingMiddleware()` Extension |

---

## Implementierung

```csharp
public async Task InvokeAsync(HttpContext context)
{
    try
    {
        await _next(context);
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "An unhandled exception occurred while processing the request");

        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        context.Response.ContentType = "application/json";

        // Exception wird als FluentResults ExceptionalError verpackt und
        // in eine ErrorResponse konvertiert – gleiches Format wie alle anderen Fehler
        var response = Result.Fail(new ExceptionalError(ex)).GetResponse();
        await context.Response.WriteAsJsonAsync(response);
    }
}
```

Das Response-Format ist identisch mit dem der `ResultExtensions.ToWebResult()`-Methoden, sodass Clients nur einen Error-Typ behandeln müssen – siehe [fluent-results-pipeline.md](fluent-results-pipeline.md).

---

## Registrierung (Program.cs)

```csharp
app.UseExceptionHandlingMiddleware();   // vor allen anderen Middlewares registrieren
```

> Diese Middleware sollte **ganz am Anfang** der Pipeline stehen, damit auch Fehler in nachfolgenden Middlewares abgefangen werden.
