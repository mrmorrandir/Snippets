using FluentResults;

namespace Herkules.Sdk;

public static class ErrorResponseExtensions
{
    public static Result ToFluentResult(this ErrorResponse errorResponse)
    {
        var result = new Result();
        foreach (var errorDetail in errorResponse.Errors)
            result.WithError(errorDetail.GetError());
        if (errorResponse.Errors.Count == 0)
            result.WithError(new Error("Unknown error"));
        return result;
    }

    public static Error GetError(this ErrorDetail errorDetail)
    {
        var error = new Error(errorDetail.Message);
        foreach(var detail in errorDetail.CausedBy)
        {
            error.CausedBy(GetError(detail));
        }
        return error;
    }
}