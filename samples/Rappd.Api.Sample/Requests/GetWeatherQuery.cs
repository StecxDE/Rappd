using Rappd.Api.Cache;
using Rappd.Api.Sample.Abstractions;
using Rappd.CQRS;
using Rappd.Data;

namespace Rappd.Api.Sample.Requests;

public record GetWeatherQuery : Query<GetWeatherQuery, IWeatherData>;
public record GetWeatherQueryHandler : GetWeatherQuery.Handler
{
    public static readonly RefreshingValue<IWeatherData> _data = new(
        RefreshPolicy.StaleWhileRevalidate(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15))
    );

    public override async Task<Result<IWeatherData>> HandleAsync(CancellationToken cancellationToken)
        => Results.Data(await _data.GetAsync(async () =>
        {
            await Task.Delay(2000);
            return Implementations.CreateIWeatherData(
                "London",
                DateTime.Now,
                Random.Shared.Next(10, 20)
            );
        }, cancellationToken));
}