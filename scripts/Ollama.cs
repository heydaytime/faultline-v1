using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

public static class Ollama
{
    private static readonly HttpClient http = new HttpClient();

    public static async Task<string> GenerateNpcBackstory(Npcs db)
    {
        string npcJson = JsonSerializer.Serialize(db);

        var payload = new
        {
            model = "qwen3:8b",
            stream = false,
            prompt = $"Here is NPC data as JSON:\n{npcJson}\n\nReply with a short summary of each NPC.",
        };

        string body = JsonSerializer.Serialize(payload);
        var content = new StringContent(body, Encoding.UTF8, "application/json");

        var response = await http.PostAsync("http://localhost:11434/api/generate", content);
        response.EnsureSuccessStatusCode();

        string responseJson = await response.Content.ReadAsStringAsync();

        using var doc = JsonDocument.Parse(responseJson);
        return doc.RootElement.GetProperty("response").GetString() ?? "";
    }
}
