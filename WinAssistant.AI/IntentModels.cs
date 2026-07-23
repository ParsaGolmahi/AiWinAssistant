using System.Text.Json.Serialization;

namespace WinAssistant.AI;

public class Intent
{
    [JsonPropertyName("action")]
    public string Action { get; set; } = "";

    [JsonPropertyName("params")]
    public Dictionary<string, string> Params { get; set; } = new();
}