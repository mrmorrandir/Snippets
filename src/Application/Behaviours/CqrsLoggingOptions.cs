namespace Herkules.Platform.Application.Core.Behaviours;

public record CqrsLoggingOptions
{
    public required string[]? ExcludedNames { get; init; }
    public required string[]? ExcludedNamespaces { get; init; }
}