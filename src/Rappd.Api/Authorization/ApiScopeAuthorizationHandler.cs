using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Rappd.Api.Manifest;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace Rappd.Api.Authorization;

public sealed record ApiScopeRequirement(ApiScope Scope) : IAuthorizationRequirement;

public class ApiScopeAuthorizationHandler(IApiScopesProvider scopesProvider, IApiScopeValidator validator) : AuthorizationHandler<ApiScopeRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ApiScopeRequirement requirement)
    {
        try
        {
            var httpContext = context.Resource as HttpContext
                ?? throw new InvalidOperationException("HttpContext not available");
            var heldScopes = await scopesProvider.GetHeldScopesAsnyc(httpContext.RequestServices, context.User);
            if (await validator.GetStatisfyingScopeAsync(requirement.Scope, heldScopes) is not null)
                context.Succeed(requirement);
        }
        catch (Exception ex)
        {
            context.Fail(new AuthorizationFailureReason(this, ex.ToString()));
        }
    }
}