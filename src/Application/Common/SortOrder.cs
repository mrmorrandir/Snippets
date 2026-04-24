namespace Herkules.Platform.Application.Core.Common;

public class SortOrder<T> : ISortOrder<T> where T : Enum
{
    public required T SortBy { get; init; }
    public SortDirection? Direction { get; init; }
}