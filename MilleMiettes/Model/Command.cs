using System.Text.Json;
using System.Text.Json.Serialization;

namespace MilleMiettes
{
    /// <summary>
    ///  Payload asking a node to do something, or answering such a request (see contracts\command.schema.json)
    /// </summary>
    public class Command
    {
        public Command(string name, string status, Guid? @ref = null, JsonElement? args = null, string? message = null)
        {
            Name = name;
            Status = status;
            Ref = @ref;
            Args = args;
            Message = message;
        }

        // Action requested, e.g. "register"
        [JsonPropertyName("command")]
        public string Name { get; private set; }

        // "pending" for a request, "ok" or "error" for an answer
        [JsonPropertyName("status")]
        public string Status { get; private set; }

        // Id of the request's envelope, only in an answer
        [JsonPropertyName("ref")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Guid? Ref { get; private set; }

        // Parameters (request) or result (answer). Kept as raw JSON: its shape depends on the command
        [JsonPropertyName("args")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public JsonElement? Args { get; private set; }

        // Human-readable explanation, mostly when Status is "error"
        [JsonPropertyName("message")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Message { get; private set; }
    }
}
