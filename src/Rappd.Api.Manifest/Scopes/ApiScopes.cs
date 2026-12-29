using System.Linq.Expressions;

namespace Rappd.Api.Manifest;

public abstract class ApiScopes<TSelf>
    where TSelf : ApiScopes<TSelf>
{
    private static readonly Dictionary<string, ApiScope> _allScopes = [];

    public IReadOnlyList<ApiScope> AllScopes => [.. _allScopes.Values];

    protected static Expression<Authorize<TResource>> ToObjectSubject<TResource, TSubject>(Expression<Authorize<TResource, TSubject>> expression)
    {
        var resource = expression.Parameters[0];
        var subject = Expression.Parameter(typeof(object), expression.Parameters[1].Name);

        var body = new ReplaceParameterVisitor(
            expression.Parameters[1],
            Expression.Convert(subject, typeof(TSubject)))
            .Visit(expression.Body)!;

        return Expression.Lambda<Authorize<TResource>>(
            Expression.AndAlso(Expression.TypeIs(subject, typeof(TSubject)), body),
            resource,
            subject);
    }

    protected static TScope Register<TScope>(TScope scope)
        where TScope : ApiScope
    {
        _allScopes[scope.ToString()] = scope;
        return scope;
    }

    protected static ApiScope Create(string name, string value)
        => Register(new ApiScope(name, value));
    protected static ApiScope<TResource> Create<TResource>(string name, string value)
        => Register(new ApiScope<TResource>(name, value, null));
    protected static ApiScope<TResource> Create<TResource, TSubject>(string name, string value, Expression<Authorize<TResource, TSubject>> isAllowed)
        => Register(new ApiScope<TResource>(name, value, ToObjectSubject(isAllowed)));

    internal void AppendValues(ManifestHasher hasher)
    {
        foreach (var scope in _allScopes.OrderBy(s => s.Key, StringComparer.Ordinal))
            hasher.Append(scope.Value);
    }

    private sealed class ReplaceParameterVisitor(ParameterExpression source, Expression replacement) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node)
            => node == source ? replacement : base.VisitParameter(node);
    }
}

public abstract class ApiScopes<TSelf, TSubject>() : ApiScopes<TSelf>
    where TSelf : ApiScopes<TSelf, TSubject>
{
    protected static ApiScope<TResource> Create<TResource>(string name, string value, Expression<Authorize<TResource, TSubject>> isAllowed)
        => Register(new ApiScope<TResource>(name, value, ToObjectSubject(isAllowed)));
}