using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Rappd.Api.Authorization;
using Rappd.Api.Manifest;

#pragma warning disable IDE0130 // Namespace does not match folder structure
#pragma warning disable IDE1006 // Naming Styles

namespace Microsoft.Extensions.DependencyInjection;

public static partial class _Extensions
{
    public static ApiScopeAuthorizationBuilder AddApiScopeAuthorization<TContext>(this AuthorizationBuilder builder)
        where TContext : class, IApiScopesProvider
        => builder.AddApiScopeAuthorization<TContext, DefaultApiScopeValidator>();

    public static ApiScopeAuthorizationBuilder AddApiScopeAuthorization<TContext, TValidator>(this AuthorizationBuilder builder)
        where TContext : class, IApiScopesProvider
        where TValidator : class, IApiScopeValidator
    {
        if (typeof(TContext).IsInterface)
            builder.Services.TryAddSingleton<IApiScopesProvider>(sp => sp.GetRequiredService<TContext>());
        else
            builder.Services.TryAddSingleton<IApiScopesProvider, TContext>();

        builder.Services
            .TryAddSingleton<IApiScopeValidator, TValidator>();

        builder.Services
            .AddSingleton<IAuthorizationHandler, ApiScopeAuthorizationHandler>();

        return new ApiScopeAuthorizationBuilder(builder);
    }

    public static TBuilder RequireApiScope<TBuilder>(this TBuilder builder, ApiScope scope)
        where TBuilder : IEndpointConventionBuilder
        => builder.RequireAuthorization(p => p
            .RequireAuthenticatedUser()
            .AddRequirements(new ApiScopeRequirement(scope))
        ).WithMetadata(new ApiEndpointMetadata<ApiScope>(scope));

    public static TBuilder RequireApiScope<TBuilder, TResource>(this TBuilder builder, ApiScope<TResource> scope, Func<ResourceAuthorizationRequirement<TResource>, ResourceAuthorizationRequirement<TResource>>? configure = null)
        where TBuilder : IEndpointConventionBuilder
    {
        var requirement = new ResourceAuthorizationRequirement<TResource>(scope);
        if(configure is not null)
            requirement = configure(requirement);
        else if (scope.IsAllowed is not null)
            throw new InvalidOperationException($"You need to specify a configuration for the scope {scope}");
        
        if(scope.IsAllowed is not null && !requirement.IsDeferred && requirement.ResourceProvider is null)
            throw new InvalidOperationException($"You need to specify an authorization or defer the authorization for the scope {scope}");

        return builder.RequireAuthorization(p => p
            .RequireAuthenticatedUser()
            .AddRequirements(requirement)
        ).WithMetadata(new ApiEndpointMetadata<ApiScope>(scope));
    }
}
