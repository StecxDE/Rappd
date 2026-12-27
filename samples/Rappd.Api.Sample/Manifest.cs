using Rappd.Api.Manifest;
using Rappd.Api.Sample.Abstractions;
using System.Runtime.InteropServices;

namespace Rappd.Api.Sample;

public sealed class Manifest : ApiManifest<Manifest.ManifestProperties, Manifest.ManifestScopes, Manifest.ManifestEndpoints>
{
    public sealed class ManifestProperties : ApiProperties<ManifestProperties>
    {
        public string Name { get; } = Set(nameof(Name), "Rappd.Api.Sample");
        public string Version { get; } = Set(nameof(Version), "1.0.0");
    }

    public sealed class ManifestScopes : ApiScopes<ManifestScopes, (string Auth, string[] AllowedTypes)>
    {
        public ApiScope<IRequest> Read { get; } = Create<IRequest>(nameof(Read), "sample:read", (r, t) => t.AllowedTypes.Contains(r.Type));
        public ApiScope<IRequest> ReadAll { get; } = Create<IRequest>(nameof(ReadAll), "sample:read:all");
        public ApiScope<IRequest> Write { get; } = Create<IRequest>(nameof(Write), "sample:write", (r, t) => t.AllowedTypes.Contains(r.Type));
        public ApiScope<IRequest> WriteAll { get; } = Create<IRequest>(nameof(WriteAll), "sample:write:all");
    }

    public sealed class ManifestEndpoints : ApiEndpoints<ManifestEndpoints>
    {
        public ApiEndpoint GetWeather { get; } = Get("/weather")
            .WithRequiredScope(Scopes.Read);
        public ApiEndpoint GetRequest { get; } = Get("/request")
            .WithQueryParameters("type")
            .WithRequiredScope(Scopes.Read);
        public ApiEndpoint PostRequest { get; } = Post("/request")
            .WithRequiredScope(Scopes.Write);
    }
}
