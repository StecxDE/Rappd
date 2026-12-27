using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Rappd.Api.Authorization;

public class ApiScopeAuthorizationBuilder(AuthorizationBuilder builder)
{
    public AuthorizationBuilder Builder { get; } = builder;

    public ApiScopeAuthorizationBuilder AddResourceAuthorization<TResource, TSubject, TSubjectProvider>()
        where TSubjectProvider : class, IAuthorizationSubjectProvider<TSubject>
    {
        if (typeof(TSubjectProvider).IsInterface)
            Builder.Services.TryAddSingleton<IAuthorizationSubjectProvider<TSubject>>(sp => sp.GetRequiredService<TSubjectProvider>());
        else
            Builder.Services.TryAddSingleton<IAuthorizationSubjectProvider<TSubject>, TSubjectProvider>();

        Builder.Services
            .AddSingleton<IAuthorizationHandler, ResourceAuthorizationHandler<TResource, TSubject>>();
        return this;
    }

}
