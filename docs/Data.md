<p align="center">
   <img width="450" src="../assets/LogoWithText.svg" alt="Rappd logo">
</p>
<h1 align="center">Rapid Application Development Framework</h1>
<p align="center">Speed up your C# software development.</p>

## Features

-   [Data](#data)
-   [Interface handling](#interface-handling)
-   [Query contracts](#query-contracts)

## Data

The Data part of the Rappd Framework helps with the implementation and handling of data classes.

### Installation

Add the package for direct JSON conversion:

```bash
PM> Install-Package Rappd.Data
```

For ASP.NET Core HTTP JSON options, add:

```bash
PM> Install-Package Rappd.Data.AspNet
```

Optional packages provide BSON support and query helpers:

```bash
PM> Install-Package Rappd.Data.Bson
PM> Install-Package Rappd.Data.Query
```

The query adapters are separate packages: `Rappd.Data.Query.MongoDB`, `Rappd.Data.Query.Sql` and `Rappd.Data.Query.Mvvm`.

## Interface handling

Declare an interface and mark its implementation with `[Implements<TInterface>]`. The source generator creates the interface implementation:

```csharp
public interface IPerson
{
    string GivenName { get; }
    string LastName { get; }
}

[Implements<IPerson>]
internal partial record Person;
```

Register known implementation assemblies with `InterfaceConverterFactory` and add it to `System.Text.Json` options:

```csharp
var factory = new InterfaceConverterFactory(typeof(Person).Assembly);
var options = new JsonSerializerOptions();
options.Converters.Add(factory);

var personJson = """{"GivenName":"Sample","LastName":"Person"}""";
var person = JsonSerializer.Deserialize<IPerson>(personJson, options);
```

For ASP.NET Core HTTP JSON handling, register the assembly's implementations with dependency injection:

```csharp
services.AddInterfaceHandling(typeof(Person));
```

Use `[BaseInterface]` and `[SubInterface<TBase>]` when JSON needs to select between derived interface types using a discriminator property. The BSON package provides BSON serializers and conventions for interface models.

## Query contracts

`Rappd.Data.Query` provides a reusable query shape with optional search text, typed filters and pagination. Define a model implementing `IQueryable<TSelf, TFilters>` and a `PropertyFilters` subclass. Each filter uses a field expression and can be set with `Eq`, `Ne`, `In`, `Null`, `NotNull`, `And` or `Or` expressions.

The query has a one-based page number and a page size clamped to 1–200 (default 50). Its result contains the page of items and the total count. Implement the data-loading operation in your application; the query contract does not execute a database query by itself.

The MongoDB and SQL adapters translate filter expressions into provider-specific filters or SQL parameters. The MongoDB adapter also provides aggregate pagination. `Rappd.Data.Query.Mvvm` provides `QueryView<TQueryable, TFilters>` for loading, paging, projection and property-change notifications in a UI.