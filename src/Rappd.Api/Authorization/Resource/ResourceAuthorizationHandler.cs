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

    public ResourceAuthorizationRequirement<TResource> Defer()
        => this with { IsDeferred = true };
    public ResourceAuthorizationRequirement<TResource> Authorize<TContext>()
        where TContext : class, IAuthorizationResourceProvider<TResource>
        => this with { ResourceProvider = typeof(TContext) };
}

public class ResourceAuthorizationHandler<TResource, TSubject>(IApiScopesProvider scopesProvider, IApiScopeValidator validator, IAuthorizationSubjectProvider<TSubject> subjectProvider) : AuthorizationHandler<ResourceAuthorizationRequirement<TResource>>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ResourceAuthorizationRequirement<TResource> requirement)
    {
        try
        {
            var httpContext = context.Resource as HttpContext
                ?? throw new InvalidOperationException("HttpContext not available");

            var heldScopes = await scopesProvider.GetHeldScopesAsnyc(httpContext.RequestServices, context.User);
            if (await validator.GetStatisfyingScopeAsync(requirement.Scope, heldScopes) is { } satisfyingScope)
            {
                var resourceProvider = requirement.ResourceProvider is not null
                    ? ActivatorUtilities.CreateInstance(httpContext.RequestServices, requirement.ResourceProvider) as IAuthorizationResourceProvider<TResource>
                    : (IAuthorizationResourceProvider<TResource>?)null;
                var resource = await (resourceProvider?.GetResourceAsync(httpContext) ?? Task.FromResult<TResource?>(default));

                if(resource is not null)
                    httpContext.Items[AuthorizedResource<TResource>.ItemKey] = new AuthorizedResource<TResource>(resource);

                var subject = await subjectProvider.GetSubjectAsync(httpContext.RequestServices, context.User);
                Authorize<TResource>? authorize = (satisfyingScope as ApiScope<TResource>)?.IsAllowed;

                if (authorize is null)
                {
                    httpContext.Items[ResourceAuthorizer<TResource>.ItemKey] = new ResourceAuthorizer<TResource>((r, s) => true, subject);
                    context.Succeed(requirement);
                }
                else
                {
                    httpContext.Items[ResourceAuthorizer<TResource>.ItemKey] = new ResourceAuthorizer<TResource>(authorize, subject);

                    if (!requirement.IsDeferred)
                    {
                        if (resource is null)
                            throw new InvalidOperationException("Authorized resource not found.");
                        if (authorize(resource, subject))
                            context.Succeed(requirement);
                    }
                    else
                        context.Succeed(requirement);
                }
            }

        }
        catch (Exception ex)
        {
            context.Fail(new AuthorizationFailureReason(this, ex.ToString()));
        }
    }
}