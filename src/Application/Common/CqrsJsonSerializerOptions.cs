using System.Text.Json;
using System.Text.Json.Serialization;

namespace Herkules.Platform.Application.Core.Common;

public static class CqrsJsonSerializerOptions
{
    public static JsonSerializerOptions Default => new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters =
        {
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter(),
            new ErrorJsonConverter()
        }
    };
}

