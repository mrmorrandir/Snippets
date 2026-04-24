# NSwag HTTP Client SDK Integration

Pattern für die Integration eines NSwag-generierten Typed HTTP Clients. NSwag erzeugt einen `partial`-Client; dieser wird durch eigene `partial`-Klassen erweitert, um Serialisierungsverhalten, Fehlerbehandlung und FluentResults-Integration einzubinden.

## Beteiligte Dateien

| Datei | Beschreibung |
|---|---|
| [src/Clients/OrdersClient.cs](../src/Clients/OrdersClient.cs) | `partial`-Erweiterung des generierten Clients (JSON-Einstellungen) |
| [src/Clients/HerkulesApiException.cs](../src/Clients/HerkulesApiException.cs) | Typisierte Exception des generierten Clients |
| [src/Clients/TaskExtensions.cs](../src/Clients/TaskExtensions.cs) | `.ToResult()` – wandelt Client-Task in `FluentResults.Result` um |
| [src/Clients/ErrorResponseExtensions.cs](../src/Clients/ErrorResponseExtensions.cs) | `.ToFluentResult()` – baut Result-Hierarchie aus `ErrorResponse` |
| [src/Clients/ErrorDetail.cs](../src/Clients/ErrorDetail.cs) | DTO für Fehlerhierarchie (Client-seitig) |
| [src/Clients/ErrorResponse.cs](../src/Clients/ErrorResponse.cs) | Container für `ErrorDetail`-Liste |
| [src/Clients/UriValidationAttribute.cs](../src/Clients/UriValidationAttribute.cs) | DataAnnotation: validiert absolute URIs |

---

## JSON-Konfiguration via partial class

NSwag ruft `UpdateJsonSerializerSettings` als partial method auf. So werden case-insensitive Property-Namen aktiviert:

```csharp
public partial class OrdersClient
{
    static partial void UpdateJsonSerializerSettings(JsonSerializerOptions settings)
    {
        settings.PropertyNameCaseInsensitive = true;
    }
}
```

Weitere Converter oder NamingPolicies können hier zentralisiert werden.

---

## HerkulesApiException

Typisierte Exception mit HTTP-Statuscode, Response-Body und Headers:

```csharp
public partial class HerkulesApiException : Exception
{
    public int StatusCode { get; }
    public string? Response { get; }
    public IReadOnlyDictionary<string, IEnumerable<string>> Headers { get; }
}

// Generische Variante trägt den desiealisierten Response-Body:
public partial class HerkulesApiException<TResult> : HerkulesApiException
{
    public TResult Result { get; }
}
```

---

## TaskExtensions – Client-Aufruf als Result

Wrapping des Client-Aufrufs so, dass der Aufrufer immer ein `Result<T>` erhält:

```csharp
var result = await _ordersClient.GetOrderAsync(id).ToResult();

// Intern:
public static async Task<Result<T>> ToResult<T>(this Task<T> task)
{
    try { return await task; }
    catch (HerkulesApiException<ErrorResponse> ex) { return ex.Result!.ToFluentResult(); }
    catch (HerkulesApiException ex)                { return new ExceptionalError(ex); }
    catch (Exception ex)                           { return new ExceptionalError(ex); }
}
```

---

## UriValidationAttribute

Data Annotation für absolut-URI-Validierung, z. B. für die Basis-URL des Clients in `IOptions<ClientOptions>`:

```csharp
public class ClientOptions
{
    [UriValidation]
    public required string BaseUrl { get; init; }
}
```

```csharp
builder.Services.AddOptions<ClientOptions>()
    .BindConfiguration("HerkulesApi")
    .ValidateDataAnnotations()
    .ValidateOnStart();
```

---

## Registrierung (Program.cs)

```csharp
builder.Services.AddHttpClient<OrdersClient>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptions<ClientOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl);
});
```

Für die vollständige Fehler-Pipeline siehe [fluent-results-pipeline.md](fluent-results-pipeline.md).
