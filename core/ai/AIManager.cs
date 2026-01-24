using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using Godot;

public static class LlamaManager
{
	private static Process? _server; // this will be the WATCHDOG process
	private static readonly int _port = 38421;

	// Heartbeat config (watchdog listens for UDP heartbeats)
	private static readonly int _hbPort = 38422;
	private static readonly int _hbTimeoutSeconds = 10;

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

	public static void StartServer()
	{
		// already running? don't start again
		if (_server != null && !_server.HasExited)
			return;

		string watchdog = GetWatchdogPath();
		string server = GetServerPath();

		string model = ProjectSettings.GlobalizePath(
            "res://core/ai/llama.cpp/models/Llama-3.2-3B-Instruct-Q4_K_M.gguf"
		);

		_hbToken = Guid.NewGuid().ToString("N");

		// llama-server args (same as before)
		string serverArgs = $"-m \"{model}\" -c 4096 --host 127.0.0.1 --port {_port}";

		// watchdog args:
		// --hb-port <port> --timeout <seconds> --token <token> -- "<llama-server-path>" <llama args...>
		string watchdogArgs =
			$"--hb-port {_hbPort} --timeout {_hbTimeoutSeconds} --token {_hbToken} -- \"{server}\" {serverArgs}";

		_server = Process.Start(
			new ProcessStartInfo
			{
				FileName = watchdog,
				Arguments = watchdogArgs,
				UseShellExecute = false,
				CreateNoWindow = true,
			}
		);

		// start sending heartbeats so watchdog keeps llama-server alive
		StartHeartbeat();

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
				Thread.Sleep(100);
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
			// stop heartbeats + tell watchdog to stop immediately (optional but nice)
			StopHeartbeat(sendStopPacket: true);

			if (_server == null)
				return;

			if (!_server.HasExited)
			{
				// killing watchdog will also kill llama-server (watchdog owns it)
				_server.Kill(entireProcessTree: true);
				_server.WaitForExit(1000);
			}

			_server.Dispose();
			_server = null;
		}
		catch { }
	}
}

public static class StableDiffusionManager
{
	private static string GetSdRoot()
	{
		return ProjectSettings.GlobalizePath("res://core/ai/stable-diffusion.cpp/");
	}

	private static string GetCliPath()
	{
		string baseDir = GetSdRoot() + "bin/";

		string folder = OS.GetName() switch
		{
			"Linux" => "linux_x64",
			"macOS" => "macos_arm64",
			"Windows" => "windows_x64",
			_ => throw new Exception("Unsupported OS"),
		};

		string exe = OS.GetName() == "Windows" ? "sd-cli.exe" : "sd-cli";
		return Path.Combine(baseDir, folder, exe);
	}

	public static string GenerateImage(string prompt)
	{
		string sdRoot = GetSdRoot();
		string cliPath = GetCliPath();

		var psi = new ProcessStartInfo
		{
			FileName = cliPath,
			WorkingDirectory = sdRoot,
			UseShellExecute = false,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
		};

		// ===== Arguments =====
		psi.ArgumentList.Add("--model");
		psi.ArgumentList.Add("models/sd3.5_medium-Q4_1.gguf");

		psi.ArgumentList.Add("--clip_g");
		psi.ArgumentList.Add("models/clip_g.safetensors");

		psi.ArgumentList.Add("--clip_l");
		psi.ArgumentList.Add("models/clip_l.safetensors");

		psi.ArgumentList.Add("--t5xxl");
		psi.ArgumentList.Add("models/t5xxl_fp8_e4m3fn.safetensors");

		psi.ArgumentList.Add("--vae");
		psi.ArgumentList.Add("models/diffusion_pytorch_model.safetensors");

		psi.ArgumentList.Add("--mmap");

		psi.ArgumentList.Add("--prompt");
		psi.ArgumentList.Add(prompt);

		psi.ArgumentList.Add("--width");
		psi.ArgumentList.Add("256");

		psi.ArgumentList.Add("--height");
		psi.ArgumentList.Add("256");

		psi.ArgumentList.Add("--steps");
		psi.ArgumentList.Add("30");

		psi.ArgumentList.Add("--cfg-scale");
		psi.ArgumentList.Add("5.0");

		psi.ArgumentList.Add("--seed");
		psi.ArgumentList.Add("42");

		psi.ArgumentList.Add("--output");
		psi.ArgumentList.Add("images/output.png");

		// THIS IS TEMPORARY FOR ONLY MY MACHINE # TODO REMOVE IN PROD
		// ===== NixOS: LD_LIBRARY_PATH =====
		string existingLd = System.Environment.GetEnvironmentVariable("LD_LIBRARY_PATH") ?? "";
		psi.Environment["LD_LIBRARY_PATH"] =
            "/run/opengl-driver/lib:/run/opengl-driver-32/lib"
			+ (string.IsNullOrEmpty(existingLd) ? "" : ":" + existingLd);

		// ===== Run =====
		using var process = new Process { StartInfo = psi };
		process.Start();

		string stdout = process.StandardOutput.ReadToEnd();
		string stderr = process.StandardError.ReadToEnd();

		process.WaitForExit();

		if (process.ExitCode != 0)
		{
			GD.PushError(stderr);
			throw new Exception("sd-cli failed:\n" + stderr);
		}

		return stdout;
	}
}
