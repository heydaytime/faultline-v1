using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using Godot;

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
            if (_prefix is not null)
                return _prefix;

            lock (_lock)
            {
                if (_prefix is not null)
                    return _prefix;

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

            // Keep history compact and label-free
            ConversationHistory.ForEach(message =>
            {
                basePrompt += $"\n{message.Speaker}: {message.Message}";
            });

            basePrompt += $"\nPlayer: {PlayerInput}";
            basePrompt +=
                $"\nRespond as {NpcName} in character. Output ONLY your reply text (no labels, no quotes, no explanations).";

            return basePrompt;
        }
    }
}
