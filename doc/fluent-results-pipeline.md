# FluentResults: Backend → Frontend Pipeline

Das Pattern überträgt `FluentResults`-Fehler aus der Application/Infrastructure-Schicht verlustfrei durch die API bis in den SDK-Client. Jede Schicht hat ihre eigenen Typen + Extensions, die nahtlos ineinander greifen.

## Schichten-Überblick

```
Application/Infrastructure
  Result<T> / Result
       │ .GetResponse()          (Extension in API)
       ▼
API → ErrorResponse { Errors: [ErrorDetail { Message, CausedBy, Meta }] }
       │ JSON
       ▼
Client SDK → ErrorResponse { Errors: [ErrorDetail { Message, CausedBy }] }
       │ .ToFluentResult()       (Extension in SDK)
       ▼
Result / Result<T>              (FluentResults im Client-Code)
```

## Beteiligte Dateien

| Datei | Beschreibung |
|---|---|
| [src/API/Common/ErrorDetail.cs](../src/API/Common/ErrorDetail.cs) | API-seitiges DTO – mit `Meta`-Liste |
| [src/API/Common/ErrorMeta.cs](../src/API/Common/ErrorMeta.cs) | Key-Value-Metadaten für einen Fehler |
| [src/API/Common/ErrorResponse.cs](../src/API/Common/ErrorResponse.cs) | Container: `List<ErrorDetail>` |
| [src/API/Common/ResultExtensions.cs](../src/API/Common/ResultExtensions.cs) | `ToWebResult()` – konvertiert `Result`/`Result<T>` in `IResult` |
| [src/Application/Common/ErrorJsonConverter.cs](../src/Application/Common/ErrorJsonConverter.cs) | `JsonConverter<Error>` für Serialisierung von FluentResults-Fehlern |
| [src/Application/Common/CqrsJsonSerializerOptions.cs](../src/Application/Common/CqrsJsonSerializerOptions.cs) | Zentrale `JsonSerializerOptions` inkl. `ErrorJsonConverter` |
| [src/Clients/ErrorDetail.cs](../src/Clients/ErrorDetail.cs) | Client-SDK-DTO (ohne `Meta`) |
| [src/Clients/ErrorResponse.cs](../src/Clients/ErrorResponse.cs) | Client-SDK-Container |
| [src/Clients/ErrorResponseExtensions.cs](../src/Clients/ErrorResponseExtensions.cs) | `.ToFluentResult()` – baut FluentResults aus dem SDK-DTO |
| [src/Clients/HerkulesApiException.cs](../src/Clients/HerkulesApiException.cs) | Exception-Typ des NSwag-generierten Clients |
| [src/Clients/TaskExtensions.cs](../src/Clients/TaskExtensions.cs) | `.ToResult()` – wandelt Client-Task in `Result` um |

---

## 1. API-Seite: `ToWebResult()`

Extension-Methoden für alle Varianten von `Result` und `Task<Result>` / `ValueTask<Result>`:

```csharp
// Task<Result<T>> → IResult
public static async Task<IResult> ToWebResult<T>(this Task<Result<T>> resultTask)
{
    var result = await resultTask;
    if (result.IsSuccess)
        return Results.Ok(result.Value);

    return Results.BadRequest(result.GetResponse());   // ErrorResponse als JSON
}

// Result → IResult  (ohne Wert)
public static IResult ToWebResult(this Result result)
{
    if (result.IsSuccess)
        return Results.Ok();

    return Results.BadRequest(result.GetResponse());
}
```

Verwendung in einem Minimal-API-Endpunkt:
```csharp
app.MapPost("/api/deviations", async (IMediator mediator, CreateDeviationCommand cmd) =>
    await mediator.Send(cmd).ToWebResult());
```

---

## 2. ErrorResponse / ErrorDetail (API)

`ErrorDetail` unterstützt Hierarchien via `CausedBy` und beliebige Key-Value-Metadaten via `Meta`:

```csharp
public class ErrorDetail
{
    public string Message { get; set; } = "Error";
    public List<ErrorDetail> CausedBy { get; set; } = new();
    public List<ErrorMeta> Meta { get; set; } = new();
}

public record ErrorMeta(string Key, string Value);  // vereinfacht
```

---

## 3. `ErrorJsonConverter` (Application)

Serialisiert/Deserialisiert `FluentResults.Error`-Objekte korrekt (inkl. `Reasons`/`Metadata`):

```csharp
public class ErrorJsonConverter : JsonConverter<Error>
{
    public override Error? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        // liest "message", "metadata", "reasons" aus dem JSON
        var error = new Error(message);
        if (metadata != null)
            foreach (var kvp in metadata)
                error.WithMetadata(kvp.Key, kvp.Value);
        if (reasons != null)
            error.CausedBy(reasons);
        return error;
    }
}
```

Registriert in `CqrsJsonSerializerOptions.Default` – wird für CQRS-Logging verwendet.

---

## 4. Client-SDK: `TaskExtensions.ToResult()`

Der NSwag-Client wirft typisierte `HerkulesApiException<ErrorResponse>`. Die Extension fängt diese und wandelt sie in `Result` um:

```csharp
public static async Task<Result<T>> ToResult<T>(this Task<T> task)
{
    try
    {
        return await task;
    }
    catch (HerkulesApiException<ErrorResponse> apiException)
    {
        return apiException.Result!.ToFluentResult();   // ErrorResponse → Result
    }
    catch (HerkulesApiException apiException)
    {
        return new ExceptionalError(apiException);
    }
    catch (Exception ex)
    {
        return new ExceptionalError(ex);
    }
}
```

Verwendung:
```csharp
var result = await _ordersClient.GetOrderAsync(id).ToResult();
if (result.IsFailed)
    // behandle Fehler als FluentResult
```

---

## 5. `ErrorResponseExtensions.ToFluentResult()`

Baut rekursiv eine FluentResults-Hierarchie aus dem Client-DTO auf:

```csharp
public static Result ToFluentResult(this ErrorResponse errorResponse)
{
    var result = new Result();
    foreach (var errorDetail in errorResponse.Errors)
        result.WithError(errorDetail.GetError());
    if (errorResponse.Errors.Count == 0)
        result.WithError(new Error("Unknown error"));
    return result;
}

public static Error GetError(this ErrorDetail errorDetail)
{
    var error = new Error(errorDetail.Message);
    foreach (var detail in errorDetail.CausedBy)
        error.CausedBy(GetError(detail));   // rekursiv
    return error;
}
```

---

## Zusammenfassung: Fehler-Fluss

```
ValidationBehaviour     → Result.Fail(new Error("Validation").CausedBy(...))
        ↓
ResultExtensions        → Results.BadRequest(result.GetResponse())
        ↓  JSON
{"errors":[{"message":"Validation","causedBy":[{"message":"Name is required"}]}]}
        ↓
TaskExtensions          → HerkulesApiException<ErrorResponse> abgefangen
        ↓
ErrorResponseExtensions → Result.Fail(new Error("Validation") { Reasons = [...] })
        ↓
Blazor/Client           → result.Errors[0].Message + result.Errors[0].Reasons
```
