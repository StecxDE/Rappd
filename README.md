<p align="center">
   <img width="450" src="assets/LogoWithText.svg" alt="Rappd logo">
</p>

<h1 align="center">Rapid Application Development Framework</h1>
<p align="center">
   <a href="https://dev.azure.com/Stecx/Rappd/_build/latest?definitionId=18&branchName=master"><img src="https://dev.azure.com/Stecx/Rappd/_apis/build/status%2FStecxDE.Rappd?branchName=master"/></a>
   <a href="https://app.codacy.com/gh/StecxDE/Rappd/dashboard?utm_source=gh&utm_medium=referral&utm_content=&utm_campaign=Badge_grade"><img src="https://app.codacy.com/project/badge/Grade/2fae5c5014054f88a62c69f04157f3a8"/></a>
<a href="https://app.codacy.com/gh/StecxDE/Rappd/dashboard?utm_source=gh&utm_medium=referral&utm_content=&utm_campaign=Badge_coverage"><img src="https://app.codacy.com/project/badge/Coverage/2fae5c5014054f88a62c69f04157f3a8"/></a>
</P>
<p align="center">Speed up your C# software development.</p>

## Features

-   [CQRS](#cqrs---command-and-query-responsibility-segregation)
-   [Data](#data)
-   [Api](#api)
-   [Blazor](#blazor)

## CQRS - Command and Query Responsibility Segregation

The CQRS part of the Rappd Framework is a fast and simple feature used to implement Commands and Queries in your application.

### Installation

Add the respective package to your project:

AspNet (DI support)
```bash
PM> Install-Package Rappd.CQRS.AspNet
```

Direct
```bash
PM> Install-Package Rappd.CQRS
```

### Usage

1.  Define a Query and its handler

```csharp
public record TestQuery : Query<TestQuery, int>;

public record TestQueryHandler : TestQuery.Handler
{
    public override Task<Result<int>> HandleAsync(CancellationToken cancellationToken)
        => Task.FromResult<Result<int>>(1);
}
```

2.  Configure handler discovery in an ASP.NET application and send the query

```csharp
app.ConfigureCqrs(typeof(Program));
var response = await TestQuery.SendAsync();
```

#### For the full documentation of this feature look at the docs: [Docs: CQRS](/docs/CQRS.md)

## Data

The Data part of the Rappd Framework helps with interface-based data models, JSON conversion, and filtering and pagination for query APIs.

### Installation

Add the respective package to your project:

ASP.NET JSON support
```bash
PM> Install-Package Rappd.Data.AspNet
```

Direct JSON support
```bash
PM> Install-Package Rappd.Data
```

Query contracts, filters and pagination
```bash
PM> Install-Package Rappd.Data.Query
```

### Usage

1.  Define an interface

```csharp
public interface IPerson
{
    string GivenName { get; }
    string LastName { get; }
}
```

2.  Define an implementation

```csharp
[Implements<IPerson>]
internal partial record Person;
```

3.  Deserialize data directly as the interface

```csharp
var factory = new InterfaceConverterFactory(typeof(Person).Assembly);
var options = new JsonSerializerOptions();
options.Converters.Add(factory);

var personJson = """{"GivenName":"Sample","LastName":"Person"}""";
var person = JsonSerializer.Deserialize<IPerson>(personJson, options);
```

#### For the full documentation of this feature look at the docs: [Docs: Data](/docs/Data.md)

## Api

The Api part of the Rappd Framework provides endpoint mapping, API manifests, authorization helpers, and refreshable in-memory caching.

### Installation

```bash
PM> Install-Package Rappd.Api
PM> Install-Package Rappd.Api.Manifest
PM> Install-Package Rappd.Api.Authorization
PM> Install-Package Rappd.Api.Cache
```

#### For the full documentation of this feature look at the docs: [Docs: Api](/docs/Api.md)

## Blazor

The Blazor packages provide reusable functionality for Blazor applications. Cookie support is the first implemented feature, with browser-side and ASP.NET Core implementations.

### Installation

For the currently available cookie services, use the browser-side implementation:

```bash
PM> Install-Package Rappd.Blazor.Cookies
```

Use the server-side implementation when running in an ASP.NET Core request:

```bash
PM> Install-Package Rappd.Blazor.Cookies.Server
```

#### For the full documentation of this feature look at the docs: [Docs: Blazor](/docs/Blazor.md)

## Visual Studio

This repository uses the newer `.slnx` solution format. For Visual Studio and migration details, see [Docs: Visual Studio](/docs/VisualStudio.md).