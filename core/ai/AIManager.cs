using System;
using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using Godot;

public static class AIManager
{
	private static Process? _server;
	private static readonly int _port = 38421;

	private static string GetServerPath()
	{
		string baseDir = ProjectSettings.GlobalizePath("res://core/ai/bin/");

		string folder = OS.GetName() switch
		{
			"Linux" => "linux_x64",
			"macOS" => "macos_arm64",
			"Windows" => "windows_x64",
			_ => throw new Exception("Unsupported OS"),
		};

		string exe = (OS.GetName() == "Windows") ? "llama-server.exe" : "llama-server";
		return $"{baseDir}{folder}/{exe}";
	}

	public static void StartServer()
	{
		// already running? don't start again
		if (_server != null && !_server.HasExited)
			return;

		string server = GetServerPath();
		string model = ProjectSettings.GlobalizePath(
            "res://core/ai/models/Llama-3.2-3B-Instruct-Q4_K_M.gguf"
		);

		_server = Process.Start(
			new ProcessStartInfo
			{
				FileName = server,
				Arguments = $"-m \"{model}\" -c 4096 --host 127.0.0.1 --port {_port}",
				UseShellExecute = false,
				CreateNoWindow = true,
			}
		);

		// wait until we can hit the server (any HTTP response = it's listening)
		var http = new System.Net.Http.HttpClient
		{
			BaseAddress = new Uri($"http://127.0.0.1:{_port}"),
			Timeout = TimeSpan.FromMilliseconds(200),
		};

		for (int i = 0; i < 50; i++) // ~5 seconds
		{
			try
			{
				http.GetAsync("/health").GetAwaiter().GetResult();
				return;
			}
			catch
			{
				System.Threading.Thread.Sleep(100);
			}
		}

		throw new Exception("Failed to start AI server.");
	}

	public static string Ask(string prompt)
	{
		var http = new System.Net.Http.HttpClient
		{
			BaseAddress = new Uri($"http://127.0.0.1:{_port}"),
		};

		var body = new
		{
			prompt = prompt,
			max_tokens = 128,
			stream = false,
		};
		string json = JsonSerializer.Serialize(body);
		var content = new StringContent(json, Encoding.UTF8, "application/json");

		var resp = http.PostAsync("/v1/completions", content).GetAwaiter().GetResult();
		string respJson = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
		using var doc = JsonDocument.Parse(respJson);

		if (
			doc.RootElement.TryGetProperty("choices", out var choices)
			&& choices.GetArrayLength() > 0
			&& choices[0].TryGetProperty("text", out var textEl)
		)
		{
			return textEl.GetString() ?? "Server returned no content.";
		}

		return respJson;
	}

	public static void StopServer()
	{
		try
		{
			_server?.Kill();
		}
		catch { }
	}
}
