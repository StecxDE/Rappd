using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Rappd.Api.Manifest;
using System.ComponentModel.DataAnnotations;

namespace Rappd.Api.Authorization;

public sealed record ResourceAuthorizationRequirement<TResource>(ApiScope<TResource> Scope) : IAuthorizationRequirement
{
    public bool IsDeferred { get; private init; } = false;
    public Type? ResourceProvider { get; private init; } = null;
    internal Func<object, HttpContext, Task<TResource?>>? GetResourceAsync { get; private init; }

    public ResourceAuthorizationRequirement<TResource> Defer()
        => this with { IsDeferred = true };
    public ResourceAuthorizationRequirement<TResource> Authorize<TContext>()
        where TContext : class, IAuthorizationResourceProvider<TResource>
        => this with
        {
            ResourceProvider = typeof(TContext),
            GetResourceAsync = (provider, context) => ((IAuthorizationResourceProvider<TResource>)provider).GetResourceAsync(context)
        };
    public ResourceAuthorizationRequirement<TResource> Authorize<TContext, TOptions>(Action<TOptions> configure)
        where TContext : class, IAuthorizationResourceProvider<TResource, TOptions>
        where TOptions : class, new()
        => this with
        {
            ResourceProvider = typeof(TContext),
            GetResourceAsync = (provider, context) =>
            {
                var options = new TOptions();
                configure(options);
                return ((IAuthorizationResourceProvider<TResource, TOptions>)provider).GetResourceAsync(context, options);
            }
        };
}

public class ResourceAuthorizationHandler<TResource, TSubject>(IApiScopesProvider scopesProvider, IApiScopeValidator validator, IAuthorizationSubjectProvider<TSubject> subjectProvider) : AuthorizationHandler<ResourceAuthorizationRequirement<TResource>>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ResourceAuthorizationRequirement<TResource> requirement)
    {
        try
        {
            var httpContext = context.Resource as HttpContext
                ?? throw new InvalidOperationException("HttpContext not available");

            var heldScopes = await scopesProvider.GetHeldScopesAsnyc(httpContext, context.User);
            if (await validator.GetStatisfyingScopeAsync(requirement.Scope, heldScopes) is { } satisfyingScope)
            {
                var resource = requirement.ResourceProvider is not null
                    ? await (requirement.GetResourceAsync?.Invoke(
                        httpContext.RequestServices.GetService(requirement.ResourceProvider) ??
                        ActivatorUtilities.CreateInstance(httpContext.RequestServices, requirement.ResourceProvider),
                        httpContext)
                        ?? throw new InvalidOperationException("Resource provider configuration is invalid."))
                    : default;

                if(resource is not null)
                    httpContext.Items[AuthorizedResource<TResource>.ItemKey] = new AuthorizedResource<TResource>(resource);

                var subject = await subjectProvider.GetSubjectAsync(httpContext, context.User);

                var authorizer = new ResourceAuthorizer<TResource>((satisfyingScope as ApiScope<TResource>)?.IsAllowed, subject);
                httpContext.Items[ResourceAuthorizer<TResource>.ItemKey] = authorizer;

                if (!authorizer.IsAuthorizationNeeded)
                    context.Succeed(requirement);
                else if (!requirement.IsDeferred)
                {
                    if (resource is null)
                        throw new InvalidOperationException("Authorized resource not found.");
                    if (authorizer.Authorize(resource))
                        context.Succeed(requirement);
                }
                else
                    context.Succeed(requirement);
            }

        }
        catch (Exception ex)
        {
            context.Fail(new AuthorizationFailureReason(this, ex.ToString()));
        }
    }
}