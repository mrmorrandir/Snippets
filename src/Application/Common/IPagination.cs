namespace Herkules.Platform.Application.Core.Common;

public interface IPagination
{
    int? Offset { get; init; }
    int? Limit { get; init; }
}