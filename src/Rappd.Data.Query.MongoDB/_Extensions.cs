using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using System.Linq.Expressions;

#pragma warning disable IDE0130 // Namespace does not match folder structure
#pragma warning disable IDE1006 // Naming Styles

namespace Rappd.Data.Query;

public static class _Extensions
{
    extension<TQueryable, TFilters, TType>(IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression expression)
        where TQueryable : IQueryable<TQueryable, TFilters>
        where TFilters : IQueryable<TQueryable, TFilters>.PropertyFilters, new()
    {
        internal FilterDefinition<TQueryable>? ToFilterDefinition(IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType> filter)
        {
            static string GetFieldName(Expression<Func<TQueryable, TType>> field)
                => new ExpressionFieldDefinition<TQueryable, TType>(field).Render(new RenderArgs<TQueryable>(BsonSerializer.SerializerRegistry.GetSerializer<TQueryable>(), BsonSerializer.SerializerRegistry)).FieldName;
            
            return expression switch
            {
                IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression.EqualsExpression eq => Builders<TQueryable>.Filter.Eq(filter.Field, eq.Value),
                IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression.NotEqualsExpression ne => Builders<TQueryable>.Filter.Ne(filter.Field, ne.Value),
                IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression.InExpression @in => Builders<TQueryable>.Filter.In(filter.Field, @in.Values),
                IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression.OrExpression or => Builders<TQueryable>.Filter.Or([.. or.Expressions.Select(e => e.ToFilterDefinition(filter))]),
                IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression.AndExpression and => Builders<TQueryable>.Filter.Or([.. and.Expressions.Select(e => e.ToFilterDefinition(filter))]),
                IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression.NullExpression @null => Builders<TQueryable>.Filter.Eq(GetFieldName(filter.Field), BsonNull.Value),
                IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression.NotNullExpression nnull => Builders<TQueryable>.Filter.Ne(GetFieldName(filter.Field), BsonNull.Value),
                _ => null
            };
        }
    }

    extension<TQueryable, TFilters, TType>(IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType> filter)
        where TQueryable : IQueryable<TQueryable, TFilters>
        where TFilters : IQueryable<TQueryable, TFilters>.PropertyFilters, new()
    {
        public FilterDefinition<TQueryable>? ToFilterDefinition()
            => filter.Expression?.ToFilterDefinition(filter);
    }

    extension<TQueryable, TFilters>(IAggregateFluent<TQueryable> aggregate)
        where TQueryable : IQueryable<TQueryable, TFilters>
        where TFilters : IQueryable<TQueryable, TFilters>.PropertyFilters, new()
    {
        public IAggregateFluent<PaginationResult<TQueryable>> Paginate(IQueryable<TQueryable, TFilters>.Pagination pagination)
            => aggregate.Facet<PaginationResult<TQueryable>>([
                AggregateFacet.Create(nameof(PaginationResult<>.TotalCount), PipelineDefinition<TQueryable, AggregateCountResult>.Create([
                    PipelineStageDefinitionBuilder.Count<TQueryable>()
                ])),
                AggregateFacet.Create(nameof(PaginationResult<>.Items), PipelineDefinition<TQueryable, TQueryable>.Create([
                    PipelineStageDefinitionBuilder.Skip<TQueryable>((pagination.Page - 1) * pagination.Size),
                    PipelineStageDefinitionBuilder.Limit<TQueryable>(pagination.Size)
                ]))
            ]);
    }
}

public sealed class PaginationResult<TDocument>
{
    [BsonSerializer(typeof(CountFacetSerializer))]
    public long TotalCount { get; set; }
    public TDocument[] Items { get; set; } = [];
}

internal sealed class CountFacetSerializer : SerializerBase<long>
{
    public override long Deserialize(BsonDeserializationContext context, BsonDeserializationArgs args)
    {
        var array = BsonArraySerializer.Instance.Deserialize(context, args);
        return array.Count == 0 ? 0 : array[0].AsBsonDocument.GetValue("count", 0).ToInt64();
    }
}
