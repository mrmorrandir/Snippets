# Swagger / OpenAPI Customizations

Sammlung von Filtern und Konfigurationsklassen, die die automatisch generierte OpenAPI-Dokumentation erweitern.

## Beteiligte Dateien

| Datei | Beschreibung |
|---|---|
| [src/API/Common/Swagger/AuthorizeCheckOperationFilter.cs](../src/API/Common/Swagger/AuthorizeCheckOperationFilter.cs) | Markiert geschützte Endpunkte, fügt 401/403-Responses und Security-Schema ein |
| [src/API/Common/Swagger/EnumSchemaFilter.cs](../src/API/Common/Swagger/EnumSchemaFilter.cs) | Ersetzt numerische Enum-Werte durch String-Namen |
| [src/API/Middlewares/Swagger/ConfigureSwaggerGenOptions.cs](../src/API/Middlewares/Swagger/ConfigureSwaggerGenOptions.cs) | Zentrale SwaggerGen-Konfiguration (Build-Datum, Badges, XML-Docs) |
| [src/API/Middlewares/Swagger/AddOptionalSimulationHeaderParameterOperationFilter.cs](../src/API/Middlewares/Swagger/AddOptionalSimulationHeaderParameterOperationFilter.cs) | Fügt allen Operationen den optionalen `X-Simulation`-Header hinzu |
| [src/API/Middlewares/Swagger/AsParametersContainerAttribute.cs](../src/API/Middlewares/Swagger/AsParametersContainerAttribute.cs) | Markiert einen Endpunkt, damit XML-Kommentare aus dem `[AsParameters]`-Typ übernommen werden |
| [src/API/Middlewares/Swagger/AsParametersXmlCommentsOperationFilter.cs](../src/API/Middlewares/Swagger/AsParametersXmlCommentsOperationFilter.cs) | Liest XML-Summary-Kommentare aus allen `.xml`-Dateien und trägt sie in Swagger ein |

---

## AuthorizeCheckOperationFilter

Erkennt `[Authorize]`-Attribute über die Endpoint-Metadata und:
- Präfixiert die Summary mit `🔒`
- Fügt `401` / `403` zu den Responses hinzu
- Hängt das ApiKey-Security-Schema an, wenn die `DataAnalysisRead`-Policy verlangt ist

```csharp
public void Apply(OpenApiOperation operation, OperationFilterContext context)
{
    var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
    if (!metadata.Any(m => m is IAuthorizeData))
        return;

    operation.Summary = $"🔒 {operation.Summary}";
    operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Unauthorized" });
    operation.Responses.TryAdd("403", new OpenApiResponse { Description = "Forbidden" });

    if (metadata.OfType<IAuthorizeData>().Any(a => a.Policy == ApiPolicies.DataAnalysisRead))
    {
        operation.Security = new List<OpenApiSecurityRequirement>
        {
            new() { { apiKeyScheme, new List<string>() } }
        };
    }
}
```

---

## EnumSchemaFilter

Schreibt Enums als Strings statt Zahlen in das OpenAPI-Schema:

```csharp
public void Apply(OpenApiSchema schema, SchemaFilterContext context)
{
    if (!context.Type.IsEnum) return;
    schema.Enum.Clear();
    schema.Type = "string";
    schema.Format = null;
    foreach (var name in Enum.GetNames(context.Type))
        schema.Enum.Add(new OpenApiString(name));
}
```

---

## AsParameters + XML-Kommentare

Minimal-API-Endpunkte binden Query-Parameter oft über `[AsParameters] MyRequest request`. Swagger übernimmt dabei keine XML-`<summary>`-Kommentare aus dem Request-Typ. Der Filter löst das:

**Schritt 1**: Endpunkt annotieren:
```csharp
[AsParametersContainer(typeof(GetDeviationsRequest))]
app.MapGet("/api/deviations", ([AsParameters] GetDeviationsRequest req) => ...);
```

**Schritt 2**: Filter liest alle `*.xml`-Dateien und trägt die Summary als `Description` ein:
```csharp
var memberName = $"P:{prop.DeclaringType!.FullName}.{prop.Name}";
if (_xmlSummaries.TryGetValue(memberName, out var text))
    opParam.Description = text;
```

---

## ConfigureSwaggerGenOptions

Zentrale Konfiguration via `IConfigureOptions<SwaggerGenOptions>` (DI-freundlich):

```csharp
public void Configure(SwaggerGenOptions options)
{
    options.EnableAnnotations();
    options.CustomSchemaIds(type => type.Name.EndsWith("Dto") ? type.Name[..^3] : type.Name);

    foreach (var file in Directory.GetFiles(AppContext.BaseDirectory, "*.xml"))
        options.IncludeXmlComments(file);

    options.OperationFilter<AsParametersXmlCommentsOperationFilter>();
    options.DescribeAllParametersInCamelCase();

    // Build-Datum + Badge-Images in der API-Beschreibung
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Herkules API",
        Description = $"""
            **Build Date:** {buildDate}
            <img src="{pathBase}/management/simulations/badge" id="simulation-badge"/>
            """
    });

    options.OperationFilter<AddOptionalSimulationHeaderParameterOperationFilter>();
}
```

> `CustomSchemaIds` entfernt das `Dto`-Suffix aus Typnamen in der generierten Dokumentation.

---

## Registrierung (Program.cs)

```csharp
builder.Services.AddTransient<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerGenOptions>();
builder.Services.AddSwaggerGen(options =>
{
    options.OperationFilter<AuthorizeCheckOperationFilter>();
    options.SchemaFilter<EnumSchemaFilter>();
});
```
