using FluentResults;

namespace Herkules.Sdk;

public static class TaskExtensions
{
    public static async Task<Result<T>> ToResult<T>(this Task<T> task)
    {
        try
        {
            return await task;
        }
        catch (HerkulesApiException<ErrorResponse> apiException)
        {
            var errorResponse = apiException.Result;
            return errorResponse!.ToFluentResult();
        }
        catch (HerkulesApiException apiException)
        {
            return new ExceptionalError(apiException);
        }
        catch (Exception ex)
        {
            return new ExceptionalError(ex);
        }
    }
    
    public static async Task<Result> ToResult(this Task task)
    {
        try
        {
            await task;
            return Result.Ok();
        }
        catch (HerkulesApiException<ErrorResponse> apiException)
        {
            var errorResponse = apiException.Result;
            return errorResponse!.ToFluentResult();
        }
        catch (HerkulesApiException apiException)
        {
            return new ExceptionalError(apiException);
        }
        catch (Exception ex)
        {
            return new ExceptionalError(ex);
        }
    }
}
