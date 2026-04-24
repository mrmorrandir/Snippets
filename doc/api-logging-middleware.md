# API Request Logging Middleware

Middleware, die jeden HTTP-Request und die zugehörige Response in einer Datenbank protokolliert – mit Pfad-/Datei-Ausschlüssen und Wildcard-Unterstützung.

## Beteiligte Dateien

| Datei | Beschreibung |
|---|---|
| [src/API/Middlewares/ApiLogging/ApiLoggingMiddleware.cs](../src/API/Middlewares/ApiLogging/ApiLoggingMiddleware.cs) | Die eigentliche Middleware |
| [src/API/Middlewares/ApiLogging/ApiLoggingOptions.cs](../src/API/Middlewares/ApiLogging/ApiLoggingOptions.cs) | Konfigurationsklasse (Exclude-Pfade/-Dateien) |
| [src/API/Middlewares/ApiLogging/ApiLoggingOptionsBuilder.cs](../src/API/Middlewares/ApiLogging/ApiLoggingOptionsBuilder.cs) | Fluent-Builder für programmatische Konfiguration |
| [src/API/Middlewares/ApiLogging/DependencyInjection.cs](../src/API/Middlewares/ApiLogging/DependencyInjection.cs) | `AddApiLoggingMiddleware()` / `UseApiLoggingMiddleware()` |

---

## Funktionsweise

1. **Exclude-Check**: Pfad-Präfix, Datei-Endung oder Wildcard-Pattern (z. B. `*.js`) → Request überspringen
2. **Request-Body lesen** via `EnableBuffering()` – Body-Stream wird zurückgesetzt
3. **Response-Body puffern** – Original-Stream wird temporär durch `MemoryStream` ersetzt
4. **Handler ausführen**, dabei Stopwatch mitlaufen lassen
5. **Log-Eintrag** in DB schreiben (Request, Response, Duration, User, Simulation-Flag)

```csharp
// Response-Body puffern
var originalBodyStream = httpContext.Response.Body;
using var responseBody = new MemoryStream();
httpContext.Response.Body = responseBody;

var stopwatch = Stopwatch.StartNew();
await next(httpContext);
stopwatch.Stop();

// Response zurückkopieren
httpContext.Response.Body.Seek(0, SeekOrigin.Begin);
var responseText = await new StreamReader(httpContext.Response.Body).ReadToEndAsync();
httpContext.Response.Body.Seek(0, SeekOrigin.Begin);
await responseBody.CopyToAsync(originalBodyStream);
```

---

## Wildcard-Exclude für Dateien

Patterns wie `"hallo*.js"` werden einmalig im Konstruktor in `Regex` kompiliert:

```csharp
_excludedFileRegexes = (options.Value.ExcludedFiles ?? [])
    .Select(pattern => new Regex(
        "^" + Regex.Escape(pattern).Replace("\\*", ".*") + "$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled))
    .ToArray();
```

---

## Konfiguration via `appsettings.json`

```json
"ApiLogging": {
  "ExcludedPaths": ["/health", "/swagger"],
  "ExcludedFiles": ["*.js", "*.css", "favicon.ico"]
}
```

---

## Programmatische Konfiguration (Fluent Builder)

```csharp
services.AddApiLoggingMiddleware(builder =>
    builder
        .WithExcludePath("/health")
        .WithExcludedFile("*.js")
        .WithExcludedFile("*.css"));
```

---

## Registrierung (Program.cs)

```csharp
builder.Services.AddApiLoggingMiddleware();   // oder mit Builder-Overload

// ...
app.UseApiLoggingMiddleware();
```

> Die Middleware ist als `IMiddleware` (nicht als konventionelle Middleware) implementiert – sie muss daher mit `AddScoped` im DI registriert sein, was `AddApiLoggingMiddleware()` übernimmt.
