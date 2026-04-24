namespace Herkules.Platform.API.Core.Common;

/// <summary>
/// Defines a contract for specifying sorting criteria and order in a request.
/// </summary>
/// <typeparam name="T">The enumeration type representing the sorting fields.</typeparam>
public interface ISortOrderRequest<T> where T : struct, Enum
{
    /// <summary>
    /// Specifies the property by which sorting is applied. This property is required
    /// and corresponds to a value from the specified enumeration type.
    /// </summary>
    T? SortBy { get; init; }

    /// <summary>
    /// Specifies the direction of sorting, which can either be ascending or descending.
    /// This property is optional and corresponds to a value from the SortDirection enumeration.
    /// </summary>
    SortDirection? SortDirection { get; init; }
}