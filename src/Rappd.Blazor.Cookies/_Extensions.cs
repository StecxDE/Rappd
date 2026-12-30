using Microsoft.Extensions.DependencyInjection;

#pragma warning disable IDE1006 // Naming Styles

namespace Rappd.Blazor.Cookies;

public static partial class _Extensions
{
    public static IServiceCollection AddCookieService(this IServiceCollection services)
        => services.AddScoped<JSCookieService>()
            .AddScoped<ICookieService>(sp =>
                sp.GetRequiredService<JSCookieService>()
            );
}
