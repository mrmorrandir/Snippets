using FluentResults;

namespace GearNexus.DeviationReleases.Infrastructure.Auth;

/// <summary>
/// Validates raw API keys against configured hashed entries.
/// </summary>
public interface IApiKeyStore
{
    /// <summary>
    /// Validates the given raw API key and returns the matching entry on success.
    /// </summary>
    Task<Result<ApiKeyEntry>> ValidateAsync(string rawKey);
}

