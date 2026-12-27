using Rappd.Api.Sample.Abstractions;
using Rappd.CQRS;
using Rappd.Data;
using System.Globalization;

namespace Rappd.Api.Sample.Requests;

public record GetAllowedTypesQuery : ParameterizedQuery<GetAllowedTypesQuery, string, string[]>;
public record GetAllowedTypesQueryHandler : GetAllowedTypesQuery.Handler
{
    public override Task<Result<string[]>> HandleAsync(CancellationToken cancellationToken)
        => Arguments switch
        {
            "user" => Task.FromResult(Results.Data(new[] { IHelloRequest.TYPE })),
            "admin" => Task.FromResult(Results.Data(new[] { IHelloRequest.TYPE, IWorldRequest.TYPE })),
            _ => Task.FromResult<Result<string[]>>(Results.Failed),
        };
}