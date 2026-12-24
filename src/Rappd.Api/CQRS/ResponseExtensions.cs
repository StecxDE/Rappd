using Microsoft.AspNetCore.Http;
using Rappd.CQRS;

namespace Rappd.Api;

public static class ResponseExtensions
{
    public static IResult ToResult(this Response response, Func<ErrorResult?, IResult> onError)
        => response.IsSuccess ? Results.Ok() : onError.Invoke(response.Error);
    public static IResult ToResult(this Response response, IResult onError)
        => response.IsSuccess ? Results.Ok() : onError;

    public static IResult ToResult<TData>(this Response<TData> response, Func<ErrorResult?, IResult> onError)
        => response.IsSuccess ? Results.Ok(response.Result) : onError.Invoke(response.Error);
    public static IResult ToResult<TData>(this Response<TData> response, IResult onError)
        => response.IsSuccess ? Results.Ok(response.Result) : onError;
}
