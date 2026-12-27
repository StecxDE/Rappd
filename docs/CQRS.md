<p align="center">
   <img width="450" src="../assets/LogoWithText.svg" alt="Rappd logo">
</p>
<h1 align="center">Rapid Application Development Framework</h1>
<p align="center">Speed up your C# software development.</p>

## Features

-   [CQRS](#cqrs---command-and-query-responsibility-segregation)

## CQRS - Command and Query Responsibility Segregation

The CQRS part of the Rappd Framework is a fast and simple feature used to implement Commands and Queries in your application.

### Installation

Add the package for your application:

```bash
PM> Install-Package Rappd.CQRS
```

For ASP.NET Core integration, including request-scoped handler activation, add:

```bash
PM> Install-Package Rappd.CQRS.AspNet
```

### Configure handlers

For ASP.NET Core, configure handler discovery in the application pipeline. Pass a type from the assembly containing the handlers:

```csharp
app.ConfigureCqrs(typeof(Program));
```

Without the ASP.NET integration, call `CqrsProvider.Configure` with the handler assemblies and an activator, or register handler types with `CqrsProvider.Register<THandler>()`.

### Templates

Query without arguments
```csharp
public record TestQuery : Query<TestQuery, int>;

public record TestQueryHandler : TestQuery.Handler
{
    public override Task<Result<int>> HandleAsync(CancellationToken cancellationToken)
        => Task.FromResult<Result<int>>(1);
}

var response = await TestQuery.SendAsync();
```

Query with arguments
```csharp
public record TestQuery : ParameterizedQuery<TestQuery, int, int>;

public record TestQueryHandler : TestQuery.Handler
{
    public override Task<Result<int>> HandleAsync(CancellationToken cancellationToken)
        => Task.FromResult<Result<int>>(Arguments * 2);
}

var response = await TestQuery.SendAsync(21);
```

Command without arguments
```csharp
public record TestCommand : Command<TestCommand>;

public record TestCommandHandler : TestCommand.Handler
{
    public override Task<Result> HandleAsync(CancellationToken cancellationToken)
        => Task.FromResult(Results.Ok);
}

var response = await TestCommand.SendAsync();
```

Commands can also return data with `Command<TRequest, TData>`. Use `ParameterizedCommand<TRequest, TArguments>` or `ParameterizedCommand<TRequest, TArguments, TData>` for commands with arguments. Queries and commands return response objects containing a result; errors such as a missing handler are represented in that result.