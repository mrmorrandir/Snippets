# Cookie + API Key Combined Authorization

Zwei parallele Authentifizierungsschemata in einer ASP.NET Core-App:

- **Cookie-Scheme** – für interaktive Browser-Nutzer (Login via LDAP oder lokaler DB)
- **ApiKey-Scheme** – für maschinelle Clients (Header `X-Api-Key`)

Beide können `[Authorize]` auf denselben Endpunkten erfüllen. Policies steuern, welches Schema reicht.

## Beteiligte Dateien

| Datei | Beschreibung |
|---|---|
| [src/API/Auth/ApiKeyAuthenticationDefaults.cs](../src/API/Auth/ApiKeyAuthenticationDefaults.cs) | Konstanten für Schema-Name und Header-Name |
| [src/API/Auth/ApiKeyAuthenticationHandler.cs](../src/API/Auth/ApiKeyAuthenticationHandler.cs) | ASP.NET Core `AuthenticationHandler` für API-Keys |
| [src/API/Auth/ApiKeyAuthenticationOptions.cs](../src/API/Auth/ApiKeyAuthenticationOptions.cs) | Leere Options-Klasse (Erweiterungspunkt) |
| [src/Infrastructure/Auth/IApiKeyStore.cs](../src/Infrastructure/Auth/IApiKeyStore.cs) | Interface: Validierung eines Raw-Keys |
| [src/Infrastructure/Auth/ApiKeyStore.cs](../src/Infrastructure/Auth/ApiKeyStore.cs) | Implementierung: SHA-256-Hash-Vergleich gegen Konfiguration |
| [src/Infrastructure/Auth/ApiKeyEntry.cs](../src/Infrastructure/Auth/ApiKeyEntry.cs) | DTO: Name + gehashter Schlüssel |
| [src/Infrastructure/Auth/LdapService.cs](../src/Infrastructure/Auth/LdapService.cs) | LDAP-Credential-Validierung (TLS 1.2) |
| [src/Infrastructure/Auth/ILdapService.cs](../src/Infrastructure/Auth/ILdapService.cs) | Interface für LDAP-Service |
| [src/Infrastructure/Auth/UserAuthorizationService.cs](../src/Infrastructure/Auth/UserAuthorizationService.cs) | Lädt Claims (Roles + Rights) eines Nutzers aus der DB |
| [src/Infrastructure/Auth/IUserAuthorizationService.cs](../src/Infrastructure/Auth/IUserAuthorizationService.cs) | Interface |
| [src/Infrastructure/Auth/UserManagementService.cs](../src/Infrastructure/Auth/UserManagementService.cs) | CRUD-Operationen für Nutzer/Rollen |
| [src/Infrastructure/Auth/IUserManagementService.cs](../src/Infrastructure/Auth/IUserManagementService.cs) | Interface |
| [src/Infrastructure/Auth/AdminBootstrapService.cs](../src/Infrastructure/Auth/AdminBootstrapService.cs) | Legt Admin-User an, wenn die DB leer ist |
| [src/Infrastructure/Auth/AuthDbContextFactory.cs](../src/Infrastructure/Auth/AuthDbContextFactory.cs) | Design-Time-Factory für EF-Migrations |
| [src/Infrastructure/Auth/Permissions.cs](../src/Infrastructure/Auth/Permissions.cs) | Alle Permission-Konstanten |
| [src/API/Common/SecurityStampValidator.cs](../src/API/Common/SecurityStampValidator.cs) | Cookie-Validator: prüft Security-Stamp periodisch gegen DB |

---

## API Key Handler

Liest den Header `X-Api-Key`, delegiert die Validierung an `IApiKeyStore`. Bei Erfolg werden Claims mit dem konfigurierten Permission-Wert erstellt:

```csharp
protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
{
    var hasHeader = Request.Headers.TryGetValue(ApiKeyAuthenticationDefaults.HeaderName, out var rawKey);
    if (!hasHeader)
        return AuthenticateResult.NoResult();   // kein Key → nächstes Schema versuchen

    var validation = await _apiKeyStore.ValidateAsync(rawKey.ToString());
    if (validation.IsFailed)
        return AuthenticateResult.Fail("Invalid API key.");

    var claims = new[]
    {
        new Claim(ClaimTypes.Name, entry.Name),
        new Claim("permission", Permissions.DeviationViewAll)
    };
    // ...
    return AuthenticateResult.Success(ticket);
}
```

> `NoResult()` statt `Fail()` ist wichtig: ASP.NET Core fällt bei `NoResult` auf das nächste Schema (z. B. Cookie) zurück.

---

## API Key Store – SHA-256-Hash-Vergleich

Schlüssel werden **nie im Klartext** gespeichert – nur als SHA-256-Hex in der Konfiguration:

```csharp
public Task<Result<ApiKeyEntry>> ValidateAsync(string rawKey)
{
    var hash = ComputeHash(rawKey);
    var entry = _options.Keys.FirstOrDefault(k =>
        string.Equals(k.HashedKey, hash, StringComparison.OrdinalIgnoreCase));

    if (entry is null)
        return Task.FromResult(Result.Fail<ApiKeyEntry>(new Error("Invalid API key.")));

    return Task.FromResult(Result.Ok(entry));
}

private static string ComputeHash(string input)
{
    using var sha = SHA256.Create();
    var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
    return Convert.ToHexString(bytes).ToLowerInvariant();
}
```

Konfiguration (`appsettings.json`):
```json
"ApiKeys": {
  "Keys": [
    { "Name": "DataPipeline", "HashedKey": "e3b0c44..." }
  ]
}
```

---

## Security Stamp Validator (Cookie-Scheme)

Verhindert, dass ungültig gemachte Cookies (z. B. nach Passwortänderung oder Deaktivierung des Nutzers) weiterhin Zugang gewähren. Der Stamp im Cookie wird periodisch gegen die DB geprüft:

```csharp
internal static Func<CookieValidatePrincipalContext, Task> CreateHandler(TimeSpan interval) =>
    async ctx =>
    {
        // Interval-Check: DB nur abfragen wenn nötig
        var intervalElapsed = /* ... */;
        if (!isFirstValidation && !intervalElapsed)
            return;

        var stampInCookie = ctx.Principal?.FindFirstValue("security_stamp");
        // ...

        var isValid = user is not null
            && user.IsActive
            && user.SecurityStamp == stampInCookie;

        if (!isValid)
        {
            ctx.RejectPrincipal();
            await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
        else
        {
            ctx.Properties.Items[_lastValidatedKey] = DateTimeOffset.UtcNow.ToString("O");
            ctx.ShouldRenew = true;   // Cookie-Lifetime verlängern
        }
    };
```

---

## LDAP-Validierung (Login-Flow)

Stellt eine TLS 1.2-Verbindung her und führt einen LDAP-Bind durch:

```csharp
var connectionOptions = new LdapConnectionOptions()
    .UseSsl()
    .ConfigureSslProtocols(SslProtocols.Tls12)
    .ConfigureRemoteCertificateValidationCallback((_, _, _, _) => true);

var bindDn = $"{_options.Domain}\\{username}";
var bindResult = await Result.Try(() => connection.BindAsync(bindDn, password));
if (bindResult.IsFailed)
    return new Error("Invalid username or password.");
```

> Das Callback `(_, _, _, _) => true` deaktiviert die Zertifikats­prüfung – geeignet für interne Server mit selbst­signierten Certs, in Produktion ggf. einschränken.

---

## Permissions

Alle Berechtigungen als Konstanten – müssen mit den `Right.Name`-Seed-Werten in der DB übereinstimmen:

```csharp
public static class Permissions
{
    public const string DeviationViewAll       = "deviation.view_all";
    public const string DeviationManualCreate  = "deviation.manual.create";
    public const string UsersManage            = "users.manage";
    // ...
}
```

---

## Admin Bootstrap

Legt beim ersten Start einen Admin-User an, falls die `Users`-Tabelle leer ist:

```csharp
public async Task EnsureAdminUserAsync()
{
    var hasUsers = await context.Users.AnyAsync();
    if (hasUsers)
        return;
    // Erstellt User + weist "Administrator"-Rolle zu
}
```

Typischerweise im `Program.cs` aufgerufen:
```csharp
await app.Services.GetRequiredService<AdminBootstrapService>().EnsureAdminUserAsync();
```

---

## Swagger-Integration

Der `AuthorizeCheckOperationFilter` markiert geschützte Endpunkte in der Swagger-UI und fügt das ApiKey-Security-Schema ein – siehe [swagger-openapi.md](swagger-openapi.md).
