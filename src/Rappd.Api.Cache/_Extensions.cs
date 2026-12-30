using Rappd.Api.Cache;

#pragma warning disable IDE0130 // Namespace does not match folder structure
#pragma warning disable IDE1006 // Naming Styles

namespace Microsoft.Extensions.DependencyInjection;

public static partial class _Extensions
{
    public static IServiceCollection AddRefreshingCache(this IServiceCollection services)
        => services.AddRefreshingCache<RefreshingCache>();
    public static IServiceCollection AddRefreshingCache<TImplementation>(this IServiceCollection services)
        where TImplementation : class, IRefreshingCache
        => services.AddSingleton<IRefreshingCache, TImplementation>();
}
