using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Rappd.Api;
using Rappd.Api.Authorization;
using Rappd.Api.Manifest;
using Rappd.Api.Sample;
using Rappd.Api.Sample.Abstractions;
using Rappd.Api.Sample.Setup;
using Rappd.CQRS;
using Rappd.Data;
using System.Security.Claims;
using Requests = Rappd.Api.Sample.Requests;

[assembly: ImplementsFrom<Program>]

await new LightApi<Manifest>(
    // Add services to the container
    configure: static (config, services) => services
    
        .AddInterfaceHandling()

        .AddAuthentication(AuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, AuthenticationHandler>(AuthenticationHandler.SchemeName, _ => { })
        .Services

        .AddAuthorizationBuilder()
            .AddApiScopeAuthorization<UserScopesProvider, ScopesValidator>()
                .AddResourceAuthorization<IRequest, (string auth, string[] allowedTypes), SubjectProvider>()
            .Builder
        .Services

        .AddHttpClient()

    // Configure the HTTP request pipeline
    , build: static (app, pipeline) => pipeline

        .ConfigureCqrs()

        .UseAuthentication()
        .UseAuthorization()

    // Define the HTTP endpoints
    , map: static (config, route) => route.Map(
        "/weather".Get(async () =>
            (await Requests.GetWeatherQuery.SendAsync()).ToResult(Results.InternalServerError())
        ),
        "/request".Get(async ([FromQuery(Name = "type")]string type, ResourceAuthorizer<IRequest> authorizer) =>
        {
            IRequest? request = type switch
            {
                IHelloRequest.TYPE => Implementations.CreateIHelloRequest("World"),
                IWorldRequest.TYPE => Implementations.CreateIWorldRequest("Hello"),
                _ => null
            };

            if(request is null)
                return Results.BadRequest();

            if (!authorizer.IsAllowed(request))
                return Results.Forbid();
            else
                return Results.Ok(request);

        }).RequireApiScope(Manifest.Scopes.Read, c => c.Defer()),
        "/request".Post(async (AuthorizedResource<IRequest> request) =>
            request.Value switch
            {
                IHelloRequest hello => Results.Ok($"{hello.Type}: {hello.Hello}"),
                IWorldRequest world => Results.Ok($"{world.Type}: {world.World}"),
                _ => Results.BadRequest()
            }
        ).RequireApiScope(Manifest.Scopes.Write, c => c.Authorize<RequestFromBodyProvider>())
    )
    , validationMode: ApiValidationMode.Loose
).RunAsync(args);