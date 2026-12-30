using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

#pragma warning disable IDE1006 // Naming Styles

namespace Rappd.Blazor.Cookies.Server;

public static partial class _Extensions
{
    public static IServiceCollection AddCookieService(this IServiceCollection services)
    {
        Cookies._Extensions.AddCookieService(services);
        var fallback = services.Last(d => d.ServiceType == typeof(ICookieService) && !d.IsKeyedService);
        services.Remove(fallback);

        return services
            .AddHttpContextAccessor()
            .AddScoped<HttpCookieService>()
            .AddScoped<ICookieService>(sp =>
            {
                var ctx = sp.GetRequiredService<IHttpContextAccessor>().HttpContext;
                return (ctx is not null && !ctx.Response.HasStarted)
                    ? sp.GetRequiredService<HttpCookieService>()
                    : fallback.ImplementationFactory?.Invoke(sp) as ICookieService
                    ?? throw new InvalidOperationException("No matching cookie service registered");
            });
    }
}
