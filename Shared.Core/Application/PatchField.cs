using System.Text.Json;
using System.Text.Json.Serialization;

namespace Shared.Core.Application;

[JsonConverter(typeof(PatchFieldJsonConverterFactory))]
public readonly struct PatchField<T>
{
    public bool IsSet { get; }
    public T? Value { get; }

    private PatchField(bool isSet, T? value)
    {
        IsSet = isSet;
        Value = value;
    }

    public static PatchField<T> Unchanged => default;
    public static PatchField<T> Set(T? value) => new(true, value);

    public static implicit operator PatchField<T>(T? value) => Set(value);
}

public sealed class PatchFieldJsonConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
        => typeToConvert.IsGenericType && typeToConvert.GetGenericTypeDefinition() == typeof(PatchField<>);

    public override JsonConverter? CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        var valueType = typeToConvert.GetGenericArguments()[0];
        var converterType = typeof(PatchFieldJsonConverter<>).MakeGenericType(valueType);
        return (JsonConverter?)Activator.CreateInstance(converterType);
    }

    private sealed class PatchFieldJsonConverter<T> : JsonConverter<PatchField<T>>
    {
        public override PatchField<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return PatchField<T>.Set(default);
            }

            var value = JsonSerializer.Deserialize<T>(ref reader, options);
            return PatchField<T>.Set(value);
        }

        public override void Write(Utf8JsonWriter writer, PatchField<T> value, JsonSerializerOptions options)
        {
            if (!value.IsSet)
            {
                writer.WriteNullValue();
                return;
            }

            JsonSerializer.Serialize(writer, value.Value, options);
        }
    }
}
