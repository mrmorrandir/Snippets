using System.Text.Json;
using System.Text.Json.Serialization;

namespace Herkules.Platform.Application.Core.Common;

public class ErrorJsonConverter : JsonConverter<Error>
{
    public override Error? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException();

        string? message = null;
        Dictionary<string, object>? metadata = null;
        List<Error>? reasons = null;

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
                break;

            if (reader.TokenType == JsonTokenType.PropertyName)
            {
                var propertyName = reader.GetString();
                reader.Read(); // Move to property value

                switch (propertyName)
                {
                    case "message":
                        message = reader.GetString();
                        break;
                    case "metadata":
                        metadata = JsonSerializer.Deserialize<Dictionary<string, object>>(ref reader, options);
                        break;
                    case "reasons":
                        reasons = JsonSerializer.Deserialize<List<Error>>(ref reader, options);
                        break;
                    default:
                        reader.Skip(); // Skip unknown properties
                        break;
                }
            }
        }

        var error = message != null ? new Error(message) : new Error("");
        if (metadata != null)
            foreach (var kvp in metadata)
                error.WithMetadata(kvp.Key, kvp.Value);
        if (reasons != null) error.CausedBy(reasons);
        return error;
    }

    public override void Write(Utf8JsonWriter writer, Error value, JsonSerializerOptions options)
    {
        JsonSerializer.Serialize(writer, value, options);
    }
}