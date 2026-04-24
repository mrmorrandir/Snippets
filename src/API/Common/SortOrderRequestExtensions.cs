using Herkules.Platform.Application.Core.Common;

namespace Herkules.Platform.API.Core.Common;

public static class SortOrderRequestExtensions
{
    public static SortOrder<TApplicationEnum>? ToApplicationSortOrder<TRequestEnum, TApplicationEnum>(this ISortOrderRequest<TRequestEnum>? request)
        where TRequestEnum : struct, Enum
        where TApplicationEnum : struct, Enum
    {
        if (request == null) 
            return null;
        
        var requestEnumValue = request.SortBy;
        if (requestEnumValue == null) 
            return null;
        
        if (!Enum.TryParse<TApplicationEnum>(requestEnumValue.ToString(), out var applicationEnumValue))
            return null;
        
        return new SortOrder<TApplicationEnum>
        {
            SortBy = applicationEnumValue,
            Direction = request.SortDirection.HasValue 
                ? (Application.Core.Common.SortDirection)request.SortDirection.Value 
                : null
        };
    }
}