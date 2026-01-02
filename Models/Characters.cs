using System.Collections.Generic;
using System.Text.Json.Serialization;

public class NpcData
{
    [JsonPropertyName("npcs")]
    public List<Character> Npcs { get; set; } = new();
}

public class Character
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("roles")]
    public List<string> Roles { get; set; } = new();

    public string Role { get; set; } = "";
}
