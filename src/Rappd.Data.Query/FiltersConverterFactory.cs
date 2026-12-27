using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rappd.Data.Query;

internal class FiltersConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
        => typeToConvert.BaseType?.GetGenericTypeDefinition() == typeof(IQueryable<,>.PropertyFilters);

    public override JsonConverter? CreateConverter(Type typeToConvert, JsonSerializerOptions options)
        => Activator.CreateInstance(typeof(Converter<,>).MakeGenericType(typeToConvert.BaseType?.GenericTypeArguments ?? [])) as JsonConverter;

    internal class Converter<TQueryable, TFilters> : JsonConverter<IQueryable<TQueryable, TFilters>.PropertyFilters>
        where TQueryable : IQueryable<TQueryable, TFilters>
        where TFilters : IQueryable<TQueryable, TFilters>.PropertyFilters, new()
    {
        public override IQueryable<TQueryable, TFilters>.PropertyFilters? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var overrideOptions = new JsonSerializerOptions(options);
            overrideOptions.PreferredObjectCreationHandling = JsonObjectCreationHandling.Populate;
            return JsonSerializer.Deserialize(ref reader, typeToConvert, overrideOptions) as IQueryable<TQueryable, TFilters>.PropertyFilters;
        }

        public override void Write(Utf8JsonWriter writer, IQueryable<TQueryable, TFilters>.PropertyFilters value, JsonSerializerOptions options)
            => JsonSerializer.Serialize(writer, value, value.GetType(), options);
    }
}
