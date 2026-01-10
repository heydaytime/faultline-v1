using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;

public static class Ollama
{
	private static readonly System.Net.Http.HttpClient _http = new System.Net.Http.HttpClient();

	public static async Task<string> PostAsync<T>(OllamaUrl url, T payload)
	{
		// 1) object -> json
		string json = JsonSerializer.Serialize(payload);

		// 2) json -> HttpContent
		using var content = new StringContent(json, Encoding.UTF8);
		content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

		// 3) post + read
		using var resp = await _http.PostAsync(url.ToString(), content);
		resp.EnsureSuccessStatusCode();

		return await resp.Content.ReadAsStringAsync();
	}
}
