using Microsoft.AspNetCore.Builder;
using Rappd.CQRS;
using System.Reflection;

#pragma warning disable IDE0130 // Namespace does not match folder structure
#pragma warning disable IDE1006 // Naming Styles

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extension methods for configuring CQRS in an application.
/// </summary>
public static class _Extensions
{
    /// <summary>
    /// Configures CQRS for the given application.
    /// </summary>
    /// <param name="app">The <see cref="IApplicationBuilder"/>.</param>
    /// <returns>The <see cref="IApplicationBuilder"/>.</returns>
    public static IApplicationBuilder ConfigureCqrs(this IApplicationBuilder app)
        => app.ConfigureCqrs([]);
    /// <summary>
    /// Configures CQRS for the given application.
    /// </summary>
    /// <param name="app">The <see cref="IApplicationBuilder"/>.</param>
    /// <param name="type">A type contained in the assembly containing the handlers.</param>
    /// <returns>The <see cref="IApplicationBuilder"/>.</returns>
    public static IApplicationBuilder ConfigureCqrs(this IApplicationBuilder app, Type type)
        => app.ConfigureCqrs([type.Assembly]);
    /// <summary>
    /// Configures CQRS for the given application.
    /// </summary>
    /// <param name="app">The <see cref="IApplicationBuilder"/>.</param>
    /// <param name="assemblies">The assemblies containing the handlers.</param>
    /// <returns>The <see cref="IApplicationBuilder"/>.</returns>
    public static IApplicationBuilder ConfigureCqrs(this IApplicationBuilder app, params Assembly[] assemblies)
    {
        CqrsProvider.Configure(assemblies, t => ActivatorUtilities.CreateInstance(app.ApplicationServices, t));
        return app.Use((next) => async (ctx) =>
        {
            CqrsProvider.SetTemporaryActivator(t => ActivatorUtilities.CreateInstance(ctx.RequestServices, t));
            try
            {
                await next(ctx);
            }
            finally
            {
                CqrsProvider.UnsetTemporaryActivator();
            }
        });
    }
}