using System.Security.Cryptography;
using System.Text;
using FluentResults;
using GearNexus.DeviationReleases.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace GearNexus.DeviationReleases.Infrastructure.Auth;

internal sealed class ApiKeyStore : IApiKeyStore
{
    private readonly ApiKeyOptions _options;

    public ApiKeyStore(IOptions<ApiKeyOptions> options)
    {
        _options = options.Value;
    }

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
}

