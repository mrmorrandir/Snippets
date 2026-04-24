# How-To: ASP.NET Core — WebApp & API als Monolith

Diese Checkliste beschreibt die wichtigsten Konfigurationsbausteine, um in einer einzigen ASP.NET Core-Anwendung **Razor Pages (UI)** und **Minimal API (REST)** sicher und produktionsreif zu betreiben. Als Referenzimplementierung dient das Projekt `GearNexus.DeviationReleases.API`.

---

## Inhaltsverzeichnis

1. [X-Forwarded-Headers hinter Traefik vertrauen](#1-x-forwarded-headers-hinter-traefik-vertrauen)
2. [Path-Base für Reverse-Proxy-Deployments](#2-path-base-für-reverse-proxy-deployments)
3. [Enums als Strings in API und Swagger](#3-enums-als-strings-in-api-und-swagger)
4. [Cookie-Authentifizierung (für Razor Pages / UI)](#4-cookie-authentifizierung-für-razor-pages--ui)
5. [API-Key-Authentifizierung (für REST-Clients)](#5-api-key-authentifizierung-für-rest-clients)
6. [Kombination: Cookies und API-Keys in einer Policy](#6-kombination-cookies-und-api-keys-in-einer-policy)
7. [Razor Pages — Authorization und anonyme Seiten](#7-razor-pages--authorization-und-anonyme-seiten)

---

## 1. X-Forwarded-Headers hinter Traefik vertrauen

### Worum geht es?

Wenn die App hinter einem Reverse Proxy (z. B. Traefik) läuft, sieht sie nur die interne Docker-Netzwerk-IP des Proxys. Der eigentliche Client-IP und das verwendete Protokoll (`http`/`https`) werden vom Proxy als HTTP-Header weitergegeben:

- `X-Forwarded-For` → Original-Client-IP
- `X-Forwarded-Proto` → Original-Protokoll (`https`)

Ohne Konfiguration ignoriert ASP.NET Core diese Header und `Request.Scheme` bleibt fälschlicherweise `http`. Das bricht absolute URL-Generierung, Auth-Redirects und HTTPS-Enforcements.

### Konfiguration

```csharp
// Program.cs — Service-Registrierung
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // KnownNetworks und KnownProxies leeren, weil Traefik über ein Docker-Bridge-Netzwerk
    // kommuniziert und keine Loopback-Adresse hat — ASP.NET würde die Header sonst
    // still ignorieren.
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});
```

```csharp
// Program.cs — Middleware-Pipeline
// Muss VOR UsePathBase stehen, damit Request.Scheme bereits "https" ist,
// wenn Auth-Redirects absolute URLs aufbauen.
app.UseForwardedHeaders();
app.UsePathBase(pathBase);
```

### Wichtige Reihenfolge

> ⚠️ `UseForwardedHeaders()` muss **vor** jeder Middleware aufgerufen werden, die `Request.Scheme`, `Request.Host` oder `Request.PathBase` liest (insbesondere vor `UseAuthentication`, `UseAuthorization` und `UsePathBase`).

---

## 2. Path-Base für Reverse-Proxy-Deployments

### Worum geht es?

Wird die App unter einem Unterverzeichnis betrieben (z. B. `https://example.com/gearnexus/`), muss ASP.NET Core wissen, dass der Pfad `/gearnexus` zum Mounting-Punkt gehört und **nicht** zur Route. Ohne `UsePathBase` würden alle Links und Redirects falsche URLs erzeugen.

Der Wert wird aus der Konfiguration gelesen (`PathBase` in `appsettings.json` oder als Umgebungsvariable) und im DI-Container als `BasePathProvider` bereitgestellt, damit andere Komponenten denselben Wert verwenden können.

### Konfiguration

```csharp
// Program.cs — Service-Registrierung
builder.Services.AddSingleton<BasePathProvider>(
    _ => new BasePathProvider(builder.Configuration["PathBase"] ?? "/"));
```

```csharp
// BasePathProvider.cs
public class BasePathProvider(string basePath)
{
    public string GetBasePath() => basePath.TrimEnd('/');
}
```

```csharp
// Program.cs — Middleware-Pipeline
var pathBaseProvider = app.Services.GetRequiredService<BasePathProvider>();
var pathBase = pathBaseProvider.GetBasePath();

app.UseForwardedHeaders(); // muss zuerst kommen (siehe Abschnitt 1)
app.UsePathBase(pathBase);
```

### Konfigurationswert

In `appsettings.json` (oder als Docker-/Umgebungsvariable):

```json
{
  "PathBase": "/gearnexus"
}
```

Wenn `PathBase` fehlt oder leer ist, wird `/` verwendet — die App läuft dann direkt unter der Root-URL.

---

## 3. Enums als Strings in API und Swagger

### Worum geht es?

Standardmäßig serialisiert System.Text.Json Enums als Zahlen (`0`, `1`, `2`, …). Das ist für REST-API-Konsumenten und Swagger-UI schwer lesbar. Mit zwei unabhängigen Konfigurationen wird sichergestellt, dass Enums **sowohl im JSON-Response/Request-Body als auch im OpenAPI-Schema** als Strings erscheinen.

### Konfiguration

**1. JSON-Serialisierung für alle Minimal-API-Endpunkte:**

```csharp
// Program.cs
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
```

> `ConfigureHttpJsonOptions` wirkt auf Minimal API. Für MVC/Razor Pages wäre `AddJsonOptions` nötig — in einem reinen Minimal-API-Monolith reicht ersteres.

**2. OpenAPI-Schema in Swagger UI:**

Ohne zusätzliche Maßnahme zeigt Swagger UI trotzdem Zahlen an, weil Swashbuckle das Schema unabhängig von der Laufzeit-Serialisierung generiert. Ein `ISchemaFilter` korrigiert das:

```csharp
// EnumSchemaFilter.cs
internal class EnumSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (!context.Type.IsEnum)
            return;

        schema.Enum.Clear();
        schema.Type = "string";
        schema.Format = null;

        foreach (var name in Enum.GetNames(context.Type))
            schema.Enum.Add(new OpenApiString(name));
    }
}
```

```csharp
// Program.cs — SwaggerGen-Registrierung
builder.Services.AddSwaggerGen(options =>
{
    options.SchemaFilter<EnumSchemaFilter>();
    // ...
});
```

### Ergebnis

| Ohne Konfiguration | Mit Konfiguration |
|---|---|
| `"status": 1` | `"status": "Approved"` |
| Schema: `integer` | Schema: `string`, Enum: `["Pending", "Approved", …]` |

---

## 4. Cookie-Authentifizierung (für Razor Pages / UI)

### Worum geht es?

Razor Pages benötigen eine Session-basierte Authentifizierung. ASP.NET Core Cookies eignen sich dafür ideal: Nach dem Login wird ein verschlüsseltes Cookie gesetzt, das bei jedem Request mitgeschickt wird. Die Konfiguration hier deckt folgende Aspekte ab:

- **Sliding Expiration**: Das Cookie wird bei jeder Anfrage verlängert (30-Tage-Fenster).
- **Security Stamp**: Jedes gespeicherte Cookie wird periodisch gegen die Datenbank geprüft — wird ein Nutzer deaktiviert oder sein Passwort geändert, wird das Cookie sofort ungültig.
- **API-Kompatibilität**: Wenn ein API-Endpunkt (`/api/…`) einen unauthentifizierten Request erhält, wird **kein HTML-Redirect** zur Login-Seite gesendet, sondern ein `401`/`403`-Statuscode — so können REST-Clients maschinenlesbar reagieren.

### Konfiguration

```csharp
// Program.cs
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
        options.LoginPath = "/Login";
        options.AccessDeniedPath = "/AccessDenied";
        options.Events = new CookieAuthenticationEvents
        {
            // Prüft periodisch, ob der Security Stamp im Cookie noch mit der DB übereinstimmt.
            // Schlägt die Prüfung fehl (z. B. Nutzer deaktiviert), wird das Cookie sofort
            // verworfen und der Nutzer abgemeldet.
            OnValidatePrincipal = SecurityStampValidator.CreateHandler(TimeSpan.FromMinutes(1)),

            // Für /api-Pfade: kein Redirect zur Login-Seite, sondern HTTP 401.
            OnRedirectToLogin = ctx =>
            {
                if (ctx.Request.Path.StartsWithSegments("/api"))
                {
                    ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                }
                ctx.Response.Redirect(ctx.RedirectUri);
                return Task.CompletedTask;
            },

            // Für /api-Pfade: kein Redirect zur AccessDenied-Seite, sondern HTTP 403.
            OnRedirectToAccessDenied = ctx =>
            {
                if (ctx.Request.Path.StartsWithSegments("/api"))
                {
                    ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                }
                ctx.Response.Redirect(ctx.RedirectUri);
                return Task.CompletedTask;
            }
        };
    });
```

### Security Stamp

Der `SecurityStampValidator` lädt den aktuellen Stamp aus der Datenbank und vergleicht ihn mit dem im Cookie gespeicherten Wert. Das Intervall (`TimeSpan.FromMinutes(1)`) verhindert einen DB-Hit bei jedem einzelnen Request.

```csharp
// SecurityStampValidator.cs (vereinfacht)
internal static Func<CookieValidatePrincipalContext, Task> CreateHandler(TimeSpan interval) =>
    async ctx =>
    {
        // Nur prüfen, wenn das Intervall abgelaufen ist
        // ...
        var isValid = user is not null && user.IsActive && user.SecurityStamp == stampInCookie;

        if (!isValid)
        {
            ctx.RejectPrincipal();
            await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    };
```

---

## 5. API-Key-Authentifizierung (für REST-Clients)

### Worum geht es?

Für externe Systeme oder Analyse-Tools, die keinen interaktiven Login durchführen können, wird ein API-Key-Mechanismus über den HTTP-Header `X-Api-Key` bereitgestellt. Der Handler ist bewusst **schreibgeschützt** — ein API-Key gewährt immer nur Lesezugriff, niemals schreibende Operationen.

Die Implementierung folgt dem Standard-`AuthenticationHandler`-Muster von ASP.NET Core und integriert sich nahtlos in die Authorization-Pipeline.

### Konfiguration

**Options-Klasse** (kann leer bleiben, wenn keine scheme-spezifischen Optionen nötig sind):

```csharp
// ApiKeyAuthenticationOptions.cs
internal sealed class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions { }
```

**Handler:**

```csharp
// ApiKeyAuthenticationHandler.cs
internal sealed class ApiKeyAuthenticationHandler : AuthenticationHandler<ApiKeyAuthenticationOptions>
{
    private readonly IApiKeyStore _apiKeyStore;

    // ...

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // Kein Header vorhanden → kein Ergebnis (andere Schemes werden noch probiert)
        var hasHeader = Request.Headers.TryGetValue("X-Api-Key", out var rawKey);
        if (!hasHeader)
            return AuthenticateResult.NoResult();

        var validation = await _apiKeyStore.ValidateAsync(rawKey.ToString());
        if (validation.IsFailed)
            return AuthenticateResult.Fail("Invalid API key.");

        // API-Keys bekommen genau eine feste Permission: Lesezugriff.
        var claims = new[]
        {
            new Claim(ClaimTypes.Name, entry.Name),
            new Claim("permission", Permissions.DeviationViewAll)
        };

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
        return AuthenticateResult.Success(ticket);
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }
}
```

**Registrierung als zweites Authentication-Scheme** (an die bestehende `.AddAuthentication()`-Chain anhängen):

```csharp
// Program.cs
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(/* ... */)
    .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(
        "ApiKey", _ => { });
```

**Swagger — Security Definition für API-Keys:**

```csharp
// Program.cs
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Name = "X-Api-Key",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Description = "API key authentication via 'X-Api-Key' header."
    });

    // Hängt automatisch 401/403-Responses und das Schloss-Icon an geschützte Endpunkte
    options.OperationFilter<AuthorizeCheckOperationFilter>();
    options.SchemaFilter<EnumSchemaFilter>();
});
```

---

## 6. Kombination: Cookies und API-Keys in einer Policy

### Worum geht es?

Ein klassischer Monolith hat ein Problem: Manche Endpunkte sollen sowohl vom **Browser-Nutzer** (Cookie-Session) als auch von **externen Tools** (API-Key) erreichbar sein — ohne dass man dafür zwei separate Endpunkte braucht.

ASP.NET Core löst das mit **multi-scheme Authorization Policies**: Eine Policy kann mehrere Authentication-Schemes akzeptieren. Der erste Scheme, der einen gültigen Principal liefert, gewinnt.

### Konfiguration

**Policy-Konstante:**

```csharp
// ApiPolicies.cs
internal static class ApiPolicies
{
    /// Lesezugriff — akzeptiert Cookie-Session oder API-Key.
    public const string DataAnalysisRead = "DataAnalysisRead";
}
```

**Policy-Registrierung:**

```csharp
// Program.cs
builder.Services.AddAuthorization(options =>
{
    // Normale permission-basierte Policies (nur Cookie):
    options.AddPolicy(Permissions.DeviationViewAll,
        p => p.RequireClaim("permission", Permissions.DeviationViewAll));

    // Kombinierte Policy: Cookie ODER API-Key — beide müssen aber das permission-Claim mitbringen.
    options.AddPolicy(ApiPolicies.DataAnalysisRead, policy =>
    {
        policy.AddAuthenticationSchemes(
            CookieAuthenticationDefaults.AuthenticationScheme,
            "ApiKey");
        policy.RequireClaim("permission", Permissions.DeviationViewAll);
    });
});
```

**Endpunkt-Absicherung:**

```csharp
// Beispiel-Endpunkt
app.MapGet("/api/deviations", async (/* ... */) =>
{
    // ...
})
.RequireAuthorization(ApiPolicies.DataAnalysisRead)
.WithName("Deviations_GetAll");
```

### Funktionsweise

```
Request an /api/deviations
│
├─ Hat Cookie? ──→ CookieAuthenticationHandler prüft Session
│                    → Erfolg: Principal mit "permission"-Claim
│
├─ Hat X-Api-Key? → ApiKeyAuthenticationHandler prüft Key in DB
│                    → Erfolg: Principal mit "permission"-Claim
│
└─ Keines von beidem? → 401 Unauthorized
```

> **Sicherheitsprinzip**: Der API-Key-Handler setzt bewusst nur das Lesezugriff-Claim. Schreibende Operationen (`approve`, `reject`, `create`) sind durch eigene Policies abgesichert, die kein API-Key-Scheme akzeptieren.

---

## 7. Razor Pages — Authorization und anonyme Seiten

### Worum geht es?

Razor Pages können über **Conventions** global oder seitenweise mit Authorization-Regeln versehen werden. Die einfachste und sicherste Strategie ist **"alles gesperrt, explizit öffnen"**: Der gesamte Pages-Ordner wird mit `AuthorizeFolder("/")` geschützt, dann werden einzelne öffentliche Seiten mit `AllowAnonymousToPage` freigegeben.

Für Seiten, die zusätzlich eine spezifische Permission benötigen, gibt es die Basisklasse `AuthorizedPageModel`.

### Konfiguration

**Conventions in `AddRazorPages`:**

```csharp
// Program.cs
builder.Services.AddRazorPages(options =>
{
    // Gesamter /Pages-Ordner erfordert einen authentifizierten Nutzer.
    options.Conventions.AuthorizeFolder("/");

    // Ausnahmen: Seiten, die ohne Login erreichbar sein müssen.
    options.Conventions.AllowAnonymousToPage("/Login");
    options.Conventions.AllowAnonymousToPage("/Logout");
    options.Conventions.AllowAnonymousToPage("/AccessDenied");
    options.Conventions.AllowAnonymousToPage("/Error");
    options.Conventions.AllowAnonymousToPage("/WorkerDashboard"); // öffentliches Dashboard
});
```

**Middleware-Pipeline (Reihenfolge beachten!):**

```csharp
// Program.cs
app.UseAuthentication(); // Cookie/API-Key prüfen
app.UseAuthorization();  // Policy auswerten

app.MapRazorPages().RequireAuthorization(); // Fallback: alle Pages brauchen Auth
```

**Basisklasse für geschützte Pages:**

```csharp
// AuthorizedPageModel.cs
[Authorize]
public abstract class AuthorizedPageModel : PageModel { }
```

Jede geschützte Page erbt von `AuthorizedPageModel`:

```csharp
// Pages/Deviations.cshtml.cs
public class DeviationsModel : AuthorizedPageModel
{
    // ...
}
```

**Öffentliche Pages** bekommen stattdessen `[AllowAnonymous]` auf die Page-Model-Klasse:

```csharp
[AllowAnonymous]
public class LoginModel : PageModel
{
    // ...
}
```

### Warum beide Wege (Convention + Attribut)?

Die Conventions in `AddRazorPages` greifen auf Routing-Ebene und sind damit die erste Verteidigungslinie. Das `[Authorize]`-Attribut auf `AuthorizedPageModel` ist eine zweite, explizite Absicherung direkt am Code — lesbar, nachvollziehbar und unabhängig von der Reihenfolge der Convention-Registrierung.

---

## Middleware-Reihenfolge — Zusammenfassung

Die korrekte Reihenfolge in der Pipeline ist entscheidend. Hier die vollständige empfohlene Sequenz:

```csharp
app.UseForwardedHeaders();   // 1. Proxy-Header auswerten (Scheme, Client-IP)
app.UsePathBase(pathBase);   // 2. Unterverzeichnis-Prefix abschneiden
// app.UseHttpsRedirection(); // 3. Optional: HTTP → HTTPS (ggf. vom Proxy erledigt)
app.UseStaticFiles();        // 4. Statische Assets ausliefern (kein Auth nötig)
app.UseAuthentication();     // 5. Wer bist du? (Cookie / API-Key prüfen)
app.UseAuthorization();      // 6. Was darfst du? (Policy auswerten)
app.MapRazorPages();         // 7. Razor Page Routing
app.UseEndpoints();          // 8. Minimal API Endpunkte
```

> ⚠️ `UseAuthentication` **muss** vor `UseAuthorization` stehen. Beide **müssen** nach `UseRouting` (implizit in `MapRazorPages`) stehen.

