using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Godot;

public static class LlamaManager
{
	private static Process? _server; // this will be the WATCHDOG process
	private static readonly int _port = 38421;

	// Heartbeat config (watchdog listens for UDP heartbeats)
	private static readonly int _hbPort = 38422;
	private static readonly int _hbTimeoutSeconds = 60; // increased from 10 to cover 8B model load

	private static System.Threading.Timer? _hbTimer;
	private static string? _hbToken;

	private static string GetBinBaseDir()
	{
		return ProjectSettings.GlobalizePath("res://core/ai/llama.cpp/bin/");
	}

	private static string GetPlatformFolder()
	{
		return OS.GetName() switch
		{
			"Linux" => "linux_x64",
			"macOS" => "macos_arm64",
			"Windows" => "windows_x64",
			_ => throw new Exception("Unsupported OS"),
		};
	}

	private static string GetServerPath()
	{
		string baseDir = GetBinBaseDir();
		string folder = GetPlatformFolder();

		string exe = (OS.GetName() == "Windows") ? "llama-server.exe" : "llama-server";
		return $"{baseDir}{folder}/{exe}";
	}

	private static string GetWatchdogPath()
	{
		string baseDir = GetBinBaseDir();
		string folder = GetPlatformFolder();

		string exe = (OS.GetName() == "Windows") ? "llama-watchdog.exe" : "llama-watchdog";
		return $"{baseDir}{folder}/{exe}";
	}

	private static void StartHeartbeat()
	{
		_hbTimer?.Dispose();
		_hbTimer = null;

		if (string.IsNullOrEmpty(_hbToken))
			return;

		_hbTimer = new System.Threading.Timer(
			_ =>
			{
				try
				{
					using var udp = new UdpClient();
					byte[] bytes = Encoding.UTF8.GetBytes($"HB {_hbToken}");
					udp.Send(bytes, bytes.Length, "127.0.0.1", _hbPort);
				}
				catch { }
			},
			null,
			dueTime: 0,
			period: 1000
		);
	}

	private static void StopHeartbeat(bool sendStopPacket)
	{
		try
		{
			_hbTimer?.Dispose();
			_hbTimer = null;

			if (sendStopPacket && !string.IsNullOrEmpty(_hbToken))
			{
				try
				{
					using var udp = new UdpClient();
					byte[] bytes = Encoding.UTF8.GetBytes($"STOP {_hbToken}");
					udp.Send(bytes, bytes.Length, "127.0.0.1", _hbPort);
				}
				catch { }
			}

			_hbToken = null;
		}
		catch { }
	}

	public static async Task StartServerAsync()
	{
		// already running? don't start again
		if (_server != null && !_server.HasExited)
			return;

		string watchdog = GetWatchdogPath();
		string server = GetServerPath();

		string model = ProjectSettings.GlobalizePath(
// "res://core/ai/llama.cpp/models/Meta-Llama-3.1-8B-Instruct-Q4_K_M.gguf"
"Llama-3.2-3B-Instruct-Q4_K_M.gguf"
		);

		// Debug: check if files actually exist on disk
		GD.Print($"[AI] Watchdog path: {watchdog}  exists: {System.IO.File.Exists(watchdog)}");
		GD.Print($"[AI] Server path:   {server}  exists: {System.IO.File.Exists(server)}");
		GD.Print($"[AI] Model path:    {model}  exists: {System.IO.File.Exists(model)}");

		_hbToken = Guid.NewGuid().ToString("N");

		// llama-server args
		string serverArgs = $"-m \"{model}\" -c 2048 --host 127.0.0.1 --port {_port}";

		// watchdog args:
		// --hb-port <port> --timeout <seconds> --token <token> -- "<llama-server-path>" <llama args...>
		string watchdogArgs =
			$"--hb-port {_hbPort} --timeout {_hbTimeoutSeconds} --token {_hbToken} -- \"{server}\" {serverArgs}";

		GD.Print($"[AI] Launching watchdog with args: {watchdogArgs}");

		_server = Process.Start(
			new ProcessStartInfo
			{
				FileName = watchdog,
				Arguments = watchdogArgs,
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
			}
		);

		if (_server == null)
		{
			GD.PrintErr("[AI] Process.Start returned null — watchdog failed to launch.");
			throw new Exception("Failed to start AI server.");
		}

		// Log stdout/stderr in background so we can see what's happening
		_server.OutputDataReceived += (s, e) =>
		{
			// if (!string.IsNullOrEmpty(e.Data))
			// GD.Print($"[AI stdout] {e.Data}");
		};
		_server.ErrorDataReceived += (s, e) =>
		{
			// if (!string.IsNullOrEmpty(e.Data))
			// 	GD.Print($"[AI stderr] {e.Data}");
		};
		_server.BeginOutputReadLine();
		_server.BeginErrorReadLine();

		// start sending heartbeats so watchdog keeps llama-server alive
		StartHeartbeat();

		// wait until we can hit the server (any HTTP response = it's listening)
		var http = new System.Net.Http.HttpClient
		{
			BaseAddress = new Uri($"http://127.0.0.1:{_port}"),
			Timeout = TimeSpan.FromMilliseconds(500),
		};

		for (int i = 0; i < 120; i++) // ~60 seconds with 500ms delay
		{
			// Check if watchdog already died
			if (_server.HasExited)
			{
				GD.PrintErr($"[AI] Watchdog exited early with code: {_server.ExitCode}");
				throw new Exception($"AI server process died with exit code {_server.ExitCode}");
			}

			try
			{
				await http.GetAsync("/health");
				GD.Print("[AI] Server is up!");
				return;
			}
			catch
			{
				await Task.Delay(500);
			}
		}

		throw new Exception("Failed to start AI server.");
	}
}
