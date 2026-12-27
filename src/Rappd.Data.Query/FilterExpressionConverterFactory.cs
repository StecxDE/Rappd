using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rappd.Data.Query;

internal class FilterExpressionConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
        => typeToConvert.GetGenericTypeDefinition() == typeof(IQueryable<,>.PropertyFilters.Filter<>.FilterExpression);
    public override JsonConverter? CreateConverter(Type typeToConvert, JsonSerializerOptions options)
        => Activator.CreateInstance(typeof(Converter<,,>).MakeGenericType(typeToConvert.GenericTypeArguments)) as JsonConverter;

    public class Converter<TQueryable, TFilters, TType> : JsonConverter<IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression>
        where TQueryable : IQueryable<TQueryable, TFilters>
        where TFilters : IQueryable<TQueryable, TFilters>.PropertyFilters, new()
    {
        private static readonly Dictionary<string, Type> _knownTypes = BuildKnownTypes();
        private static Dictionary<string, Type> BuildKnownTypes()
        {
            var filterExpressionType = typeof(IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression);
            var genericArguments = filterExpressionType.GetGenericArguments();

            return filterExpressionType
                .GetGenericTypeDefinition()
                .GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic)
                .Where(t => !t.IsAbstract)
                .Select(t => t.IsGenericTypeDefinition ? t.MakeGenericType(genericArguments) : t)
                .Where(filterExpressionType.IsAssignableFrom)
                .ToDictionary(
                    t => ((IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression)RuntimeHelpers.GetUninitializedObject(t)).Type,
                    t => t
                );
        }

        public override IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            var discriminatorPropertyName = options.PropertyNamingPolicy?.ConvertName(nameof(IQueryable<,>.PropertyFilters.Filter<>.FilterExpression.Type)) ?? nameof(IQueryable<,>.PropertyFilters.Filter<>.FilterExpression.Type);
            if (!document.RootElement.TryGetProperty(discriminatorPropertyName, out var typeProperty))
                throw new JsonException($"Missing '{discriminatorPropertyName}' discriminator property.");
            var discriminator = typeProperty.GetString();

            if (discriminator is null || !_knownTypes.TryGetValue(discriminator, out var concreteType))
                throw new JsonException($"Unknown filter expression discriminator '{discriminator}'.");
            return document.Deserialize(concreteType, options) as IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression;
        }

        public override void Write(Utf8JsonWriter writer, IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression value, JsonSerializerOptions options)
            => JsonSerializer.Serialize(writer, value, value.GetType(), options);
    }
}
