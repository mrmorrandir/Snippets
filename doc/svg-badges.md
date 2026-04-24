# SVG Badge Generation

Kleines API-Feature: Inline-SVG-Status-Badges (ähnlich shields.io) werden serverseitig generiert und direkt als `<img>`-Tags in der Swagger-UI eingebettet.

## Beteiligte Dateien

| Datei | Beschreibung |
|---|---|
| [src/API/Common/Badges/BadgeOptions.cs](../src/API/Common/Badges/BadgeOptions.cs) | Record: Label, Status, Farben, Größe |
| [src/API/Common/Badges/BadgeBuilder.cs](../src/API/Common/Badges/BadgeBuilder.cs) | Erzeugt Single- oder Multi-Badge als SVG-String |
| [src/API/Common/Badges/DependencyInjection.cs](../src/API/Common/Badges/DependencyInjection.cs) | `AddBadges()` registriert `BadgeBuilder` als Transient |

---

## BadgeOptions

```csharp
public record BadgeOptions(
    string Label,
    string Status,
    string StatusColor    = "green",
    string BackgroundColor = "#555",
    int    Width          = 100,
    int    Height         = 20);
```

---

## BadgeBuilder

### Einzelner Badge

```csharp
public string CreateSingleBadge(BadgeOptions options) => $"""
    <svg xmlns="http://www.w3.org/2000/svg" width="{options.Width}" height="{options.Height}">
        <rect width="{options.Width}" height="{options.Height}" fill="{options.BackgroundColor}"/>
        <rect x="{options.Width / 2}" width="{options.Width / 2}" height="{options.Height}" fill="{options.StatusColor}"/>
        <text x="{options.Width / 4}" y="{options.Height / 2}" dy=".35em"
              fill="#fff" font-family="Verdana" font-size="11" text-anchor="middle">{options.Label}</text>
        <text x="{options.Width * 3 / 4}" y="{options.Height / 2}" dy=".35em"
              fill="#fff" font-family="Verdana" font-size="11" text-anchor="middle">{options.Status}</text>
    </svg>
    """;
```

Das Badge ist zweifarbig: linke Hälfte (Label, dunkelgrau) und rechte Hälfte (Status, farbig).

### Mehrere Badges gestapelt

```csharp
public string CreateMultiBadge(IReadOnlyList<BadgeOptions> requests, int spacing = 5)
{
    int totalHeight = (requests.Count * requests[0].Height) + ((requests.Count - 1) * spacing);
    // Jeder Badge wird als <g transform="translate(0,{y})"> gestapelt
}
```

---

## Verwendung in einem Endpunkt

```csharp
app.MapGet("/management/simulations/badge", (BadgeBuilder builder, ISimulation simulation) =>
{
    var svg = builder.CreateSingleBadge(new BadgeOptions(
        Label:       "simulation",
        Status:      simulation.IsEnabled ? "on" : "off",
        StatusColor: simulation.IsEnabled ? "orange" : "green"));

    return Results.Content(svg, "image/svg+xml");
});
```

Die SVG-URL wird in der Swagger-Beschreibung eingebettet – siehe [swagger-openapi.md](swagger-openapi.md).

---

## Registrierung

```csharp
builder.Services.AddBadges();
```
