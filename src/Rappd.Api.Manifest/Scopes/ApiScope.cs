using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Runtime.InteropServices.JavaScript;
using System.Security.Cryptography.X509Certificates;

namespace Rappd.Api.Manifest;

public delegate bool Authorize<TResource>(TResource resource, object? subject);
public delegate bool Authorize<TResource, TSubject>(TResource resource, TSubject subject);

public class ApiScope(string name, string value)
{
    public string Name { get; } = name;
    public string Value { get; } = value;
    
    public override bool Equals(object? obj)
        => obj is ApiScope scope && scope.Value == Value;
    public override int GetHashCode()
        => Value.GetHashCode();
    public override string ToString()
        => Value;
}

public class ApiScope<TResource>(string name, string value, Expression<Authorize<TResource>>? isAllowed = null) : ApiScope(name, value)
{
    public Expression<Authorize<TResource>>? IsAllowed { get; } = isAllowed;
}