using System;
using System.Text.Json.Serialization;
using Godot;
using System.Collections.Generic;

public class PayloadOptions
{
	public double Temperature { get; set; }

	[JsonPropertyName("top_p")]
	public double TopP { get; set; }

	public int Seed { get; set; }
}

public abstract class BasePayload
{
	public string Model { get; set; } = "";
	public bool Stream { get; set; } = false;
	public PayloadOptions Options { get; set; } = new();
}

public class CanonPayload : BasePayload
{
	private const string PrefixPath = "res://data/world.txt";

	private string _prompt = "";

	private static string? _prefix;
	private static readonly object _lock = new();

	private static string Prefix
	{
		get
		{
			if (_prefix is not null) return _prefix;

			lock (_lock)
			{
				if (_prefix is not null) return _prefix;

				using var file = FileAccess.Open(PrefixPath, FileAccess.ModeFlags.Read);

				if (file == null)
				{
					_prefix = "";
					return _prefix;
				}

				_prefix = file.GetAsText();
				return _prefix;
			}
		}
	}

	public virtual string Prompt
	{
		get => Prefix + _prompt;
		set => _prompt = value ?? "";
	}
}

public abstract class NpcPayload : CanonPayload
{
	public string NpcName { get; set; } = "";
	public string NpcRole { get; set; } = "";
	public List<string> NpcRelationships { get; set; } = new();

	public override string Prompt
	{
		get
		{
			var basePrompt = base.Prompt;
			basePrompt +=
				$"\n--- CHARACTER CONTEXT ---\nYou are {NpcName}, a {NpcRole} in Ashfall.";

			if (NpcRelationships.Count > 0)
			{
				basePrompt += "\n--- RELATIONSHIPS WITH OTHER CHARACTERS ---";
				foreach (var rel in NpcRelationships)
				{
					basePrompt += $"\n- {rel}";
				}
			}

			return basePrompt;
		}
		set => base.Prompt = value;
	}
}

public class NpcDialoguePayload : NpcPayload
{
	public string PlayerInput { get; set; } = "";
	public List<DialogueMessage> ConversationHistory { get; set; } = new();

	public override string Prompt
	{
		get
		{
			var basePrompt = base.Prompt;

			ConversationHistory.ForEach(message =>
			{
				basePrompt +=
					$"\n({message.Speaker})@[{message.Timestamp}] said {message.Message}";
			});

			basePrompt +=
				$"\n--- MOST RECENT MESSAGE ---\n(Player) said {PlayerInput}";

			basePrompt +=
				"\n--- RESPONSE INSTRUCTION ---\n" +
				"Respond to the player's message in character, considering the conversation history " +
				"and your relationships with other characters. Keep your response concise and relevant.";

			return basePrompt;
		}
		set => base.Prompt = value;
	}
}

public sealed class OllamaUrl
{
	public Uri BaseUri { get; init; } = new("http://localhost:11434/");
	public OllamaEndpoint Endpoint { get; init; } = OllamaEndpoint.Generate;

	public enum OllamaEndpoint
	{
		Chat,
		Generate
	}

	public Uri ToUri()
	{
		var path = Endpoint switch
		{
			OllamaEndpoint.Chat => "api/chat",
			OllamaEndpoint.Generate => "api/generate",
			_ => ""
		};

		return new Uri(BaseUri, path);
	}

	public override string ToString() => ToUri().ToString();
}
