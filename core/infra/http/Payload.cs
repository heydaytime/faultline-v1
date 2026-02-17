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
