# Pagination + Sorting

Cross-Layer-Pattern für einheitliche Paginierung und Sortierung – von der API über die Application-Schicht bis zur Datenbank-Query.

## Beteiligte Dateien

| Schicht | Datei | Beschreibung |
|---|---|---|
| Application | [src/Application/Common/IPagination.cs](../src/Application/Common/IPagination.cs) | Interface: `Offset` + `Limit` |
| Application | [src/Application/Common/ISortOrder.cs](../src/Application/Common/ISortOrder.cs) | Interface: `SortBy<T>` + `Direction` |
| Application | [src/Application/Common/SortOrder.cs](../src/Application/Common/SortOrder.cs) | Konkrete Implementierung |
| Application | [src/Application/Common/SortDirection.cs](../src/Application/Common/SortDirection.cs) | Enum: `Ascending` / `Descending` |
| Application | [src/Application/Common/PaginatedList.cs](../src/Application/Common/PaginatedList.cs) | Ergebnis-Container mit Metadaten |
| Application | [src/Application/Common/QueryableExtensions.cs](../src/Application/Common/QueryableExtensions.cs) | `.ToPaginatedListAsync()` Extension |
| API | [src/API/Common/SortOrderRequest.cs](../src/API/Common/SortOrderRequest.cs) | API-Request-Interface mit Enum-Parameter |
| API | [src/API/Common/SortDirection.cs](../src/API/Common/SortDirection.cs) | API-seitiger `SortDirection`-Enum (gespiegelt) |
| API | [src/API/Common/SortOrderRequestExtensions.cs](../src/API/Common/SortOrderRequestExtensions.cs) | Konvertierung API-Enum → Application-Enum |

---

## Application-Schicht

### IPagination / PaginatedList

```csharp
public interface IPagination
{
    int? Offset { get; init; }
    int? Limit  { get; init; }
}

public class PaginatedList<T>
{
    public int? Offset { get; }
    public int? Limit  { get; }
    public int  Total  { get; }
    public List<T> Items { get; }

    public static async Task<Result<PaginatedList<T>>> CreateAsync(
        IQueryable<T> source, int? offset = null, int? limit = null, CancellationToken ct = default)
    {
        var total = await source.CountAsync(ct);
        var itemsResult = await Result.Try(() =>
            source.Skip(offset ?? 0).Take(limit ?? total).ToListAsync(ct));
        if (itemsResult.IsFailed)
            return new Error("Failed to get paginated list").CausedBy(itemsResult.Errors);
        return new PaginatedList<T>(itemsResult.Value, offset, limit, total);
    }
}
```

### QueryableExtensions

```csharp
// Mit expliziten Werten
queryable.ToPaginatedListAsync(offset: 0, limit: 20, ct);

// Mit IPagination-Objekt (z. B. aus Command/Query)
queryable.ToPaginatedListAsync(pagination, ct);
```

### ISortOrder / SortOrder

```csharp
public interface ISortOrder<T> where T : Enum
{
    T SortBy { get; init; }
    SortDirection? Direction { get; init; }
}
```

---

## API-Schicht

### ISortOrderRequest

```csharp
public interface ISortOrderRequest<T> where T : struct, Enum
{
    T? SortBy { get; init; }
    SortDirection? SortDirection { get; init; }
}
```

### Konvertierung API → Application

Der API-Enum wird per Name in den Application-Enum übersetzt (kein gemeinsamer Typ erforderlich):

```csharp
public static SortOrder<TApplicationEnum>? ToApplicationSortOrder<TRequestEnum, TApplicationEnum>(
    this ISortOrderRequest<TRequestEnum>? request)
    where TRequestEnum   : struct, Enum
    where TApplicationEnum : struct, Enum
{
    if (request?.SortBy is null) return null;

    if (!Enum.TryParse<TApplicationEnum>(request.SortBy.ToString(), out var appEnum))
        return null;

    return new SortOrder<TApplicationEnum>
    {
        SortBy    = appEnum,
        Direction = request.SortDirection.HasValue
            ? (Application.Core.Common.SortDirection)request.SortDirection.Value
            : null
    };
}
```

---

## Typischer Ablauf

```csharp
// 1. API-Request (Query-Parameter)
record GetDeviationsRequest(int? Offset, int? Limit, DeviationSortBy? SortBy, SortDirection? SortDirection)
    : ISortOrderRequest<DeviationSortBy>, IPagination { ... }

// 2. Im Endpunkt → Mapping auf Application-Command
var command = new GetDeviationsQuery
{
    Offset    = request.Offset,
    Limit     = request.Limit,
    SortOrder = request.ToApplicationSortOrder<DeviationSortBy, AppDeviationSortBy>()
};

// 3. Im Handler → EF Core Query
var result = await _context.Deviations
    .OrderBy(/* SortOrder auswerten */)
    .ToPaginatedListAsync(command, ct);
```
