using Rappd.Data;
using System.Diagnostics.CodeAnalysis;

namespace Rappd.CQRS;

/// <summary>
/// Represents the response of a request.
/// </summary>
public abstract class ResponseBase
{
    /// <summary>
    /// Indicates if the request was successful.
    /// </summary>
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;
    /// <summary>
    /// The occurred error if the request was not successful.
    /// </summary>
    public ErrorResult? Error { get; protected set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResponseBase"/> class.
    /// </summary>
    private protected ResponseBase() { }

    /// <summary>
    /// Throws an exception if the request was not successful.
    /// </summary>
    /// <exception cref="Exception">Thrown if the request was not successful.</exception>
    public void EnsureSuccess() { if (!IsSuccess) { throw Error.ToException(); } }
}

/// <summary>
/// The response of a request.
/// </summary>
public sealed class Response : ResponseBase
{
    /// <summary>
    /// The returned result if the request was successful.
    /// </summary>
    public Result? Result { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref=Response"/> class with a result.
    /// </summary>
    /// <param name="result">The result of the request.</param>
    internal Response(Result result)
        => (Error, Result) = result is ErrorResult error ? (error, (Result?)null) : (null, result);
}

/// <summary>
/// The response of a request containing data.
/// </summary>
/// <typeparam name="TData">The type of the data returned by the request.</typeparam>
public sealed class Response<TData> : ResponseBase
{
    /// <summary>
    /// The returned data if the request was successful.
    /// </summary>
    public TData Result { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref=Response{TData}"/> class with a result.
    /// </summary>
    /// <param name="result">The result of the request.</param>
    internal Response(Result<TData> result)
    {
        if (result is ErrorProxy<TData> proxy)
            (Error, Result) = (proxy.Error, result.Data);
        else
        {
            var data = result.Data;
            if (TypeToInterfaceConverter.TryConvertTo<TData>(data, out var converted))
                data = converted;
            (Error, Result) = (null, data);
        }
    }

    /// <summary>
    /// Implicitly converts the given response to the returned data.
    /// </summary>
    /// <param name="response">The response to convert.</param>
    /// <exception cref="Exception">Thrown if the request was not successful.</exception>
    public static implicit operator TData(Response<TData> response)
        => response.IsSuccess ? response.Result : throw response.Error.ToException();
}