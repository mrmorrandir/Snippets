namespace Herkules.Platform.Application.Core.Common;

public interface ISortOrder<T> where T : Enum
{
    T SortBy { get; init; }
    SortDirection? Direction { get; init; }
}