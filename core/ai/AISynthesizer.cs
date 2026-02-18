using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;

public static class AISynthesizer
{
	public static async Task<string> Synthesize(string input)
	{
		PlayerDialoguePayload payload = new PlayerDialoguePayload
		{
			Stream = false,
			PlayerInput = input,
		};

		try
		{

			var llamaRequest = new
			{
				prompt = payload.Prompt,
				max_tokens = 128,
				temperature = payload.Options.Temperature,
				top_p = payload.Options.TopP,
				seed = payload.Options.Seed,
				stream = payload.Stream,
				stop = new[] { "<|eot_id|>", "\n---", "----", "\nPlayer:", "Player:", "\nNPC:", "(Player)", "(NPC)" },
			};


			string response = await LlamaServer.PostCompletionAsync(
				new LlamaServerUrl { Endpoint = LlamaServerUrl.LlamaServerEndpoint.Completions },
				llamaRequest
			);


			var obj = JsonSerializer.Deserialize<LlamaCompletionResponse>(response);
			string? AIresponse = obj?.Choices?.FirstOrDefault()?.Text?.Trim();

			GD.Print($"Llama-server response: {AIresponse}");

			if (!string.IsNullOrEmpty(AIresponse))
			{
				return AIresponse;
			}
			else
			{

				GD.PrintErr("Empty response from llama-server");
				return "...";
			}

		}
		catch (Exception e)
		{
			GD.PrintErr($"llama-server error: {e.Message}");
			return "[AI generation failed]";
		}
	}
}
