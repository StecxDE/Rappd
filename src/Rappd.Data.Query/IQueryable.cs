using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Text.Json.Serialization;

namespace Rappd.Data.Query;

public interface IQueryable<TSelf, TFilters>
    where TSelf : IQueryable<TSelf, TFilters>
    where TFilters : IQueryable<TSelf, TFilters>.PropertyFilters, new()
{
    public class Query
    {
        public string? Search { get; set; }

        [JsonInclude]
        [JsonConverter(typeof(FiltersConverterFactory))]
        public TFilters Filters { get; private set; } = new();

        [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
        public Pagination Pagination { get; } = new();

        public class Result 
        {
            public required TSelf[] Items { get; init; }
            public required long TotalCount { get; init; }
        }
    }

    public sealed class Pagination
    {
        public int Page { get; set => field = value < 1 ? 1 : value; } = 1;
        public int Size
        {
            get; set => field = value switch
            {
                < 1 => 1,
                > 200 => 200,
                _ => value
            };
        } = 50;

    }

    public abstract class PropertyFilters
    {
        public sealed class Filter<TType>
        {
            [JsonIgnore]
            public Expression<Func<TSelf, TType>> Field { get; }
            [JsonIgnore]
            [MemberNotNullWhen(true, nameof(Expression))]
            public bool IsSet => Expression is not null;
            [JsonInclude]
            public FilterExpression? Expression { get; private set; } = null;

            internal Filter(Expression<Func<TSelf, TType>> field)
            {
                Field = field;
            }

            public void Set(Func<FilterExpression.Builder, FilterExpression> build)
                => Expression = build(FilterExpression.Builder.Instance);

            public bool Evaluate(TType value)
                => Expression?.Evaluate(value) ?? false;

            [JsonConverter(typeof(FilterExpressionConverterFactory))]
            public abstract class FilterExpression
            {
                public abstract string Type { get; }

                public abstract bool Evaluate(TType value);

                public class Builder
                {
                    internal static Builder Instance { get; } = new Builder();
                    private Builder() { }

                    public FilterExpression Eq(TType value)
                        => new EqualsExpression { Value = value };
                    public FilterExpression Ne(TType value)
                        => new NotEqualsExpression { Value = value };
                    public FilterExpression In(params TType[] values)
                        => new InExpression { Values = values };
                    public FilterExpression Null()
                        => new NullExpression();
                    public FilterExpression NotNull()
                        => new NotNullExpression();
                    public FilterExpression Or(params FilterExpression[] expressions)
                        => new OrExpression { Expressions = expressions };
                    public FilterExpression And(params FilterExpression[] expressions)
                        => new AndExpression { Expressions = expressions };
                }

                public sealed class OrExpression : FilterExpression
                {
                    public override string Type => "or";
                    public required FilterExpression[] Expressions { get; set; }

                    public override bool Evaluate(TType value)
                        => Expressions.Any(expression => expression.Evaluate(value));
                }
                public sealed class AndExpression : FilterExpression
                {
                    public override string Type => "and";
                    public required FilterExpression[] Expressions { get; set; }

                    public override bool Evaluate(TType value)
                        => Expressions.All(expression => expression.Evaluate(value));
                }
                public sealed class EqualsExpression : FilterExpression
                {
                    public override string Type => "eq";
                    public required TType Value { get; set; }

                    public override bool Evaluate(TType value)
                        => (value, Value) switch
                        {
                            (null, null) => true,
                            (null, _) => false,
                            (_, null) => false,
                            _ => value.Equals(Value)
                        };
                }
                public sealed class NotEqualsExpression : FilterExpression
                {
                    public override string Type => "ne";
                    public required TType Value { get; set; }

                    public override bool Evaluate(TType value)
                        => (value, Value) switch
                        {
                            (null, null) => false,
                            (null, _) => true,
                            (_, null) => true,
                            _ => !value.Equals(Value)
                        };
                }
                public sealed class InExpression : FilterExpression
                {
                    public override string Type => "in";
                    public required TType[] Values { get; set; }

                    public override bool Evaluate(TType value)
                        => Values.Contains(value);
                }
                public sealed class NullExpression : FilterExpression
                {
                    public override string Type => "null";

                    public override bool Evaluate(TType value)
                        => value is null;
                }
                public sealed class NotNullExpression : FilterExpression
                {
                    public override string Type => "nnull";
                    public override bool Evaluate(TType value)
                        => value is not null;
                }

                public static FilterExpression operator |(FilterExpression expression1, FilterExpression expression2)
                    => Builder.Instance.Or(expression1, expression2);
                public static FilterExpression operator &(FilterExpression expression1, FilterExpression expression2)
                    => Builder.Instance.And(expression1, expression2);
            }
        }

        protected static Filter<TType> Create<TType>(Expression<Func<TSelf, TType>> field, Func<Filter<TType>.FilterExpression.Builder, Filter<TType>.FilterExpression>? @default = null)
        {
            var filter = new Filter<TType>(field);
            if (@default is not null)
                filter.Set(@default);
            return filter;
        }
    }
}
