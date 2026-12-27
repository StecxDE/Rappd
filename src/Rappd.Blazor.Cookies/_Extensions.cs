using Microsoft.Extensions.DependencyInjection;

namespace Rappd.Blazor.Cookies;

public static partial class _Extensions
{
    public static IServiceCollection AddCookieService(this IServiceCollection services)
        => services.AddScoped<JSCookieService>()
            .AddScoped<ICookieService>(sp =>
                sp.GetRequiredService<JSCookieService>()
            );
}
