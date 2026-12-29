using Microsoft.AspNetCore.Http;
using Rappd.Api.Manifest;
using System.Linq.Expressions;
using System.Reflection;

namespace Rappd.Api.Authorization;

public sealed record ResourceAuthorizer<TResource>
{
    internal static object ItemKey { get; } = new object();

    private readonly Func<TResource, bool> _isAllowed;

    public bool IsAuthorizationNeeded { get; }
    public Expression<Func<TResource, bool>> IsAllowed { get; }

    public ResourceAuthorizer(Expression<Authorize<TResource>>? isAllowed, object? subject)
    {
        IsAuthorizationNeeded = isAllowed is not null;
        IsAllowed = BindSubject(isAllowed, subject);
        _isAllowed = IsAllowed.Compile();
    }

    public bool Authorize(TResource resource)
        => _isAllowed(resource);

    private static Expression<Func<TResource, bool>> BindSubject(Expression<Authorize<TResource>>? authorizeExpression, object? subject)
    {
        if (authorizeExpression is null)
            return resource => true;

        var resource = authorizeExpression.Parameters[0];
        var body = new SubjectBindingVisitor(authorizeExpression.Parameters[1], subject).Visit(authorizeExpression.Body)!;
        return Expression.Lambda<Func<TResource, bool>>(body, resource);
    }

    private sealed class SubjectBindingVisitor(ParameterExpression subjectParameter, object? subject) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node)
            => node == subjectParameter ? Expression.Constant(subject, subjectParameter.Type) : base.VisitParameter(node);

        protected override Expression VisitTypeBinary(TypeBinaryExpression node)
        {
            var expression = Visit(node.Expression);
            if (expression is ConstantExpression constant)
                return Expression.Constant(node.TypeOperand.IsInstanceOfType(constant.Value));
            return node.Update(expression);
        }

        protected override Expression VisitUnary(UnaryExpression node)
        {
            var operand = Visit(node.Operand);
            if (node.NodeType is ExpressionType.Convert or ExpressionType.ConvertChecked
                && operand is ConstantExpression constant
                && (constant.Value is null ? !node.Type.IsValueType || Nullable.GetUnderlyingType(node.Type) is not null : node.Type.IsInstanceOfType(constant.Value)))
                return Expression.Constant(constant.Value, node.Type);
            return node.Update(operand);
        }

        protected override Expression VisitBinary(BinaryExpression node)
        {
            var left = Visit(node.Left);
            var right = Visit(node.Right);
            if (node.NodeType == ExpressionType.AndAlso && left is ConstantExpression { Value: bool leftValue })
                return leftValue ? right : left;
            return node.Update(left, node.Conversion, right);
        }
    }

    public static ValueTask<ResourceAuthorizer<TResource>> BindAsync(HttpContext context, ParameterInfo parameter)
    {
        if (context.Items.TryGetValue(ItemKey, out var value) && value is ResourceAuthorizer<TResource> resource)
            return ValueTask.FromResult(resource);
        throw new InvalidOperationException($"Resource authorizer {typeof(TResource).Name} was not available.");
    }
}
