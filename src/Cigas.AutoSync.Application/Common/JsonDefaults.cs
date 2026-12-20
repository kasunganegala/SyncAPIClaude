using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cigas.AutoSync.Application.Common;

/// <summary>JSON settings shared by the payload parser, the command channel and jsonb columns.</summary>
public static class JsonDefaults
{
    public static readonly JsonSerializerOptions Options = Create();

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            NumberHandling = JsonNumberHandling.Strict
        };
        options.MakeReadOnly(populateMissingResolver: true);
        return options;
    }
}
