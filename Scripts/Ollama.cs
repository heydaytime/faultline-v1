using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

public static class Ollama
{
    static readonly HttpClient http = new HttpClient();

    public static async Task<string> PostAsync<T>(string url, T payload)
    {
        // 1) object -> json
        string json = JsonSerializer.Serialize(payload);

        // 2) json -> HttpContent
        using var content = new StringContent(json, Encoding.UTF8);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        // 3) post + read
        using var resp = await http.PostAsync(url, content);
        resp.EnsureSuccessStatusCode();

        return await resp.Content.ReadAsStringAsync();
    }
}
