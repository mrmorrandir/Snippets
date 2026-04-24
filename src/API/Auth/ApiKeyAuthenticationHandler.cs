using System.Security.Claims;
using System.Text.Encodings.Web;
using GearNexus.DeviationReleases.Infrastructure.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace GearNexus.DeviationReleases.API.Auth;

internal sealed class ApiKeyAuthenticationHandler : AuthenticationHandler<ApiKeyAuthenticationOptions>
{
    private readonly IApiKeyStore _apiKeyStore;

    public ApiKeyAuthenticationHandler(
        IOptionsMonitor<ApiKeyAuthenticationOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IApiKeyStore apiKeyStore) : base(options, logger, encoder)
    {
        _apiKeyStore = apiKeyStore;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var hasHeader = Request.Headers.TryGetValue(ApiKeyAuthenticationDefaults.HeaderName, out var rawKey);
        if (!hasHeader)
            return AuthenticateResult.NoResult();

        var validation = await _apiKeyStore.ValidateAsync(rawKey.ToString());
        if (validation.IsFailed)
            return AuthenticateResult.Fail("Invalid API key.");

        var entry = validation.Value;

        // API keys grant exactly one fixed permission: read-only data access.
        // No other permission can be unlocked via an API key by design.
        var claims = new[]
        {
            new Claim(ClaimTypes.Name, entry.Name),
            new Claim("permission", Permissions.DeviationViewAll)
        };

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        Logger.LogInformation("API key authentication succeeded for client '{ClientName}'", entry.Name);
        return AuthenticateResult.Success(ticket);
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }
}


