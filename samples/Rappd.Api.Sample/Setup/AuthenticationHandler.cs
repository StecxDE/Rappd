using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace Rappd.Api.Sample.Setup;

public class AuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder
 ) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "SampleScheme";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (Request.Headers.Authorization.FirstOrDefault() is not { } authorizationHeader)
            return AuthenticateResult.Fail("Missing Authorization Header");
        
        var scopes = Request.Headers.TryGetValue("X-Scope", out var scopeValues) ? scopeValues.Select(s => new Claim("Scope",  s ?? "")).ToArray() : [];

        return AuthenticateResult.Success(new AuthenticationTicket(
            new ClaimsPrincipal(new ClaimsIdentity([
                new("Auth", authorizationHeader),
                ..scopes
            ], Scheme.Name)),
            Scheme.Name
        ));
    }
}
