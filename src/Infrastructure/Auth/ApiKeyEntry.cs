namespace GearNexus.DeviationReleases.Infrastructure.Auth;

/// <summary>
/// Represents a configured API key with its associated client name.
/// A key always grants read-only access via the DataAnalysisRead policy.
/// </summary>
public class ApiKeyEntry
{
    /// <summary>The human-readable client name used for logging.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>SHA-256 hash (lower-case hex) of the raw API key.</summary>
    public string HashedKey { get; set; } = string.Empty;
}

