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
            var basePrompt = base.Prompt;

            basePrompt += "\n--- RULES ---";
            basePrompt += $"\n- You are {NpcName}. Stay STRICTLY in character at all times.";
            basePrompt += "\n- You know ONLY what is described in the context above. Do NOT invent facts, lore, locations, or people.";
            basePrompt += "\n- If asked about something you don't know, say so in character.";
            basePrompt += "\n- Keep responses to 1-2 short sentences. Be concise.";
            basePrompt += "\n- NEVER break character or acknowledge you are an AI.";
            basePrompt += "\n- NEVER discuss anything outside the game world.";
            basePrompt += "\n- NEVER speak as the Player or any other character. Output ONLY your own single reply.";
            basePrompt += "\n- Output ONLY your dialogue reply. No labels, no quotes, no markdown, no lists, no explanations.";

            basePrompt += "\n--- CONVERSATION ---";

            ConversationHistory.ForEach(message =>
            {
                basePrompt += $"\n{message.Speaker}: {message.Message}";
            });

            basePrompt += $"\nPlayer: {PlayerInput}";
            basePrompt += $"\n{NpcName}:";

            return basePrompt;
        }
    }
}
