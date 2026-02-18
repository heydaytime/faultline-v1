using System.Collections.Generic;
using System.Text.Json.Serialization;

public class PayloadOptions
{
	public double Temperature { get; set; } = 0.6;

	[JsonPropertyName("top_p")]
	public double TopP { get; set; } = 0.9;

	public int Seed { get; set; } = SeedManager.Instance.Seed;
}

public abstract class BasePayload
{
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
			if (_prefix is not null)
				return _prefix;

			lock (_lock)
			{
				if (_prefix is not null)
					return _prefix;

				using var file = Godot.FileAccess.Open(PrefixPath, Godot.FileAccess.ModeFlags.Read);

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

public class NpcRelationshipPayload : CanonPayload
{
	public Relationship Relationship { private get; init; } = new();
	public override string Prompt
	{
		get
		{
			// temporarily removing basePrompt from NpcRelationshipPayload TODO
			var basePrompt = base.Prompt;

			var systemContent = $@"You are a text processor for a game.
STRICT TASK:
You will be given a relationship description.
Your ONLY job is to replace text inside parentheses() with a believable detail.

ABSOLUTE RULES:
- Do NOT change names
- Do NOT change who feels what toward whom
- Do NOT add or remove sentences
- Do NOT reword anything outside parentheses
- Do NOT add labels, prefixes, or quotes
- Do NOT explain anything
- Output ONLY the final sentence(s)

INPUT(DO NOT MODIFY EXCEPT PARENTHESES):
{Relationship.RelationshipSummary}

OUTPUT: ";


			var sb = new System.Text.StringBuilder();

			sb.Append("<|begin_of_text|><|start_header_id|>system<|end_header_id|>\n\n");
			sb.Append(systemContent);
			sb.Append("<|eot_id|>");

			sb.Append("<|start_header_id|>assistant<|end_header_id|>\n\n");

			return sb.ToString();

		}
	}
}

public abstract class PlayerPayload : CanonPayload
{

	public override string Prompt
	{
		get
		{
			// temporarily removing basePrompt from PlayerPayload TODO
			var basePrompt = base.Prompt;
			basePrompt = "\n--- PLAYER CONTEXT ---\nYou are the Player, an adventurer in Ashfall.";
			return basePrompt;
		}
	}
};


public class PlayerDialoguePayload : PlayerPayload
{
	public string PlayerInput { private get; init; } = "NONE";

	public override string Prompt
	{
		get
		{
			var systemContent = base.Prompt;

			systemContent += "### ROLE: DIALOGUE REFINER";
			systemContent += "\n- ACT AS A GRAMMAR AND TONE FILTER. You do not converse. You do not answer questions.";
			systemContent += "\n- GOAL: Clean up raw player input (slang, typos, internet-speak) into clear, immersive, properly formatted dialogue.";
			systemContent += "\n\n### MANDATORY RULES:";
			systemContent += "\n1. NO HALLUCINATIONS: Do NOT add information not present in the input. If they ask a general question, keep it a general question.";
			systemContent += "\n2. PRESERVE MEANING: Keep the exact intent. If they say 'something interesting,' use those exact words or direct synonyms.";
			systemContent += "\n3. TONE: Professional, immersive, and clear. Remove 'lol', 'lmao', and 'u'. Fix all grammar and punctuation.";
			systemContent += "\n4. ERROR HANDLING: If the input is total gibberish, output: *clears throat* ...Never mind.";
			systemContent += "\n\n### STRICT OUTPUT FORMAT:";
			systemContent += "\n- Output ONLY the refined dialogue. No quotes, labels, or stage directions.";


			var sb = new System.Text.StringBuilder();

			sb.Append("<|begin_of_text|><|start_header_id|>system<|end_header_id|>\n\n");
			sb.Append(systemContent);
			sb.Append("<|eot_id|>");

			sb.Append("<|start_header_id|>user<|end_header_id|>\n\n");
			sb.Append(PlayerInput);
			sb.Append("<|eot_id|>");

			// STOP HERE: Let the AI fill in the space after the header
			sb.Append("<|start_header_id|>assistant<|end_header_id|>\n\n");

			return sb.ToString();
		}
	}
}

public abstract class NpcPayload : CanonPayload
{
	public string NpcName { get; init; } = "";
	public string NpcRole { private get; init; } = "";
	public List<string> NpcRelationships { private get; init; } = new();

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
	}
}

public class NpcDialoguePayload : NpcPayload
{
	public string PlayerInput { private get; init; } = "";
	public List<DialogueMessage> ConversationHistory { private get; init; } = new();

	public override string Prompt
	{
		get
		{
			var systemContent = base.Prompt;

			systemContent += "\n--- RULES ---";
			systemContent += $"\n- You are {NpcName}. Stay STRICTLY in character at all times.";
			systemContent += "\n- You know ONLY what is described in the context above. Do NOT invent facts, lore, locations, or people.";
			systemContent += "\n- If asked about something you don't know, say so in character.";
			systemContent += "\n- Keep responses to 1-2 short sentences. Be concise.";
			systemContent += "\n- NEVER break character or acknowledge you are an AI.";
			systemContent += "\n- NEVER discuss anything outside the game world.";
			systemContent += "\n- NEVER speak as the Player or any other character. Output ONLY your own single reply.";
			systemContent += "\n- Output ONLY your dialogue reply. No labels, no quotes, no markdown, no lists, no explanations.";

			var sb = new System.Text.StringBuilder();

			// System turn
			sb.Append("<|begin_of_text|><|start_header_id|>system<|end_header_id|>\n\n");
			sb.Append(systemContent);
			sb.Append("<|eot_id|>");

			// Conversation history as user/assistant turns
			foreach (var message in ConversationHistory)
			{
				if (message.Speaker == "Player")
				{
					sb.Append("<|start_header_id|>user<|end_header_id|>\n\n");
					sb.Append(message.Message);
					sb.Append("<|eot_id|>");
				}
				else
				{
					sb.Append("<|start_header_id|>assistant<|end_header_id|>\n\n");
					sb.Append(message.Message);
					sb.Append("<|eot_id|>");
				}
			}

			// Current player input
			sb.Append("<|start_header_id|>user<|end_header_id|>\n\n");
			sb.Append(PlayerInput);
			sb.Append("<|eot_id|>");

			// Prompt assistant to respond
			sb.Append("<|start_header_id|>assistant<|end_header_id|>\n\n");

			return sb.ToString();
		}
	}
}
