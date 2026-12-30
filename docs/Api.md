<p align="center">
   <img width="450" src="../assets/LogoWithText.svg" alt="Rappd logo">
</p>
<h1 align="center">Rapid Application Development Framework</h1>
<p align="center">Speed up your C# software development.</p>

## Features

-   [Api](#api)
-   [Authorization](#authorization)
-   [Cache](#cache)

## Api

The Api part of the Rappd Framework is a fast and simple feature used to implement REST APIs.

### Installation

Add the packages used by your application:

```bash
PM> Install-Package Rappd.Api
PM> Install-Package Rappd.Api.Manifest
PM> Install-Package Rappd.Api.Authorization
```

### Manifest

A manifest describes API properties, scopes and endpoints. `LightApi<TManifest>` can compare the declared endpoints with the mapped routes when the application starts.

```csharp
public sealed class Manifest : ApiManifest<Manifest.ManifestProperties, Manifest.ManifestScopes, Manifest.ManifestEndpoints>
{
    public sealed class ManifestProperties : ApiProperties<ManifestProperties>
    {
        public string Name { get; } = Set(nameof(Name), "Example API");
    }

    public sealed class ManifestScopes : ApiScopes<ManifestScopes>
    {
        public ApiScope Read { get; } = Create(nameof(Read), "example:read");
    }

    public sealed class ManifestEndpoints : ApiEndpoints<ManifestEndpoints>
    {
        public ApiEndpoint GetItems { get; } = Get("/items")
            .WithRequiredScope(Scopes.Read);
    }
}
```

`ApiValidationMode.Strict` is the default and throws when mapped routes, query parameters or metadata do not match the manifest. `Loose` logs mismatches; `None` disables validation.

### Endpoint mapping

Map routes with the HTTP verb extensions and group them under a shared prefix when needed:

```csharp
route.Map(
    "/items".Get(() => Results.Ok()),
    "/items/{id}".Get((string id) => Results.Ok(id))
);
```

The `ApiEndpoint` manifest entries can also declare query parameter names with `WithQueryParameters` and required scopes with `WithRequiredScope`.

## Authorization

Register a provider for the caller's held scopes and add the authorization handlers:

```csharp
services.AddAuthorizationBuilder()
    .AddApiScopeAuthorization<UserScopesProvider>()
    .AddResourceAuthorization<IRequest, UserSubject, UserSubjectProvider>();
```

Implement `IApiScopesProvider` to resolve the caller's scopes and `IAuthorizationSubjectProvider<TSubject>` to resolve the subject used for resource checks. The default `IApiScopeValidator` requires an exact scope match. Supply a custom `IApiScopeValidator` when your API supports scope aliases or broader grants.

Require a scope on a mapped route with `RequireApiScope`:

```csharp
"/items".Get(GetItems)
    .RequireApiScope(Manifest.Scopes.Read);
```

For resource-level authorization, define an `ApiScope<TResource>` with an `IsAllowed` predicate and configure a resource provider:

```csharp
"/items".Post((AuthorizedResource<IRequest> request) => Results.Ok(request.Value))
    .RequireApiScope(Manifest.Scopes.Write, requirement => requirement.Authorize<RequestResourceProvider>());
```

The provider implements `IAuthorizationResourceProvider<TResource>` and supplies the resource from the current `HttpContext`. If it needs per-endpoint configuration, implement `IAuthorizationResourceProvider<TResource, TOptions>` and pass options through the overload:

```csharp
"/items".Post((AuthorizedResource<IRequest> request) => Results.Ok(request.Value))
    .RequireApiScope(Manifest.Scopes.Write,
        requirement => requirement.Authorize<RequestResourceProvider, RequestOptions>(options =>
            options.Name = "request"));
```

The handler puts an authorized value in `HttpContext.Items`, which `AuthorizedResource<TResource>` binds as a minimal API delegate parameter. The resource is read once, so the endpoint can use the authorized value without binding the request body again.

For checks that need to run against a resource created by the endpoint, use `Defer()` and accept `ResourceAuthorizer<TResource>` in the delegate. Call `Authorize(resource)` before returning the resource. Its `IsAllowed` property exposes the same check as an `Expression<Func<TResource, bool>>` with the subject already bound, so it can be composed into a database query or provider filter. The validator's satisfying scope is used for the resource check; a matching grant scope without an `IsAllowed` predicate allows the resource check.

A custom validator can recognize a broader scope such as `example:read:all` for `example:read`. The validator must return the actual held scope that satisfies the requirement; that scope's predicate determines resource authorization.

## Cache

Install `Rappd.Api.Cache` to use refreshable in-memory values:

```bash
PM> Install-Package Rappd.Api.Cache
```

`RefreshingValue<T>` loads on demand and coalesces concurrent refreshes. `GetAsync` returns the cached value until its policy requires refresh; it can also return the stale value while refreshing in the background. `RefreshAsync` always waits for a new value.

```csharp
var cache = new RefreshingValue<IWeatherData>(
    RefreshPolicy.StaleWhileRevalidate(
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(15)),
    LoadWeatherAsync);

var weather = await cache.GetAsync(cancellation: cancellationToken);
```

For key-based caching through dependency injection, register `IRefreshingCache` with `services.AddRefreshingCache()` and inject it where needed:

```csharp
services.AddRefreshingCache();

var cache = serviceProvider.GetRequiredService<IRefreshingCache>();
var weather = await cache.GetAsync(
    "weather",
    RefreshPolicy.StaleWhileRevalidate(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15)),
    LoadWeatherAsync,
    cancellationToken);
```

Each key is associated with one value type; using the same key with a different type throws. Each `GetAsync` call supplies the current policy and factory. A changed policy replaces the previous policy for that key and is applied to the cached value based on its original load time. Use `TryGetValue` to read the current value without triggering a refresh, or `Remove` to evict a key.

`RefreshPolicy.Blocking` waits for a refreshed value after its TTL. `StaleWhileRevalidate` returns the prior value after the soft TTL and blocks for a refresh after the hard TTL. Both policies support optional TTL jitter. Dispose the cache when its owning service is disposed.

Use `RefreshingDictionary<TKey, TValue>` when each key needs its own independent refresh policy and single-flight loading.