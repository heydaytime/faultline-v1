using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;

public partial class DialogueManager : Node
{
    public static DialogueManager Instance { get; private set; }

    // Track conversation history per NPC
    private Dictionary<string, List<DialogueMessage>> conversationHistory = new();

    // Currently active NPC for dialogue
    public string ActiveNpcId { get; private set; } = "";

    // Max messages to keep in history for context
    private const int MaxHistorySize = 10;

    [Signal]
    public delegate void DialogueStartedEventHandler(string npcId, string npcName, string npcRole);

    [Signal]
    public delegate void DialogueEndedEventHandler();

    [Signal]
    public delegate void ResponseReceivedEventHandler(string response);

    public override void _Ready()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            QueueFree();
        }
    }

    public void StartDialogue(string npcId)
    {
        if (string.IsNullOrEmpty(npcId))
        {
            GD.PrintErr("Cannot start dialogue with null/empty NPC ID");
            return;
        }

        var npc = NpcManager.Npcs.FirstOrDefault(n => n.Id == npcId);
        if (npc == null)
        {
            GD.PrintErr($"NPC with ID '{npcId}' not found");
            return;
        }

        ActiveNpcId = npcId;

        // Initialize conversation history if needed
        if (!conversationHistory.ContainsKey(npcId))
        {
            conversationHistory[npcId] = new List<DialogueMessage>();
        }

        GD.Print($"Started dialogue with {npc.Id} ({npc.Role})");
        EmitSignal(SignalName.DialogueStarted, npc.Id, npc.Id, npc.Role);
    }

    public void EndDialogue()
    {
        if (!string.IsNullOrEmpty(ActiveNpcId))
        {
            GD.Print($"Ended dialogue with {ActiveNpcId}");
            ActiveNpcId = "";
            EmitSignal(SignalName.DialogueEnded);
        }
    }

    // GDScript-friendly wrapper that doesn't return Task
    public void SendMessageAsync(string playerMessage)
    {
        _ = SendMessage(playerMessage);
    }

    public async Task<string> SendMessage(string playerMessage)
    {
        if (string.IsNullOrEmpty(ActiveNpcId))
        {
            GD.PrintErr("No active NPC for dialogue");
            return "Error: No active NPC";
        }

        var npc = NpcManager.Npcs.FirstOrDefault(n => n.Id == ActiveNpcId);
        if (npc == null)
        {
            GD.PrintErr($"Active NPC '{ActiveNpcId}' not found");
            return "Error: NPC not found";
        }

        // Add player message to history
        AddToHistory(ActiveNpcId, "Player", playerMessage);

        // Build the prompt with character context
        string prompt = BuildPrompt(npc, playerMessage);

        // Call Ollama
        var payload = new CanonPayload
        {
            Model = "llama3.2:3b",
            Prompt = prompt,
            Stream = false,
        };

        try
        {
            string response = await Ollama.PostAsync(
                "http://localhost:11434/api/generate",
                payload
            );

            var obj = JsonSerializer.Deserialize<OllamaResponse>(response);

            if (obj != null && !string.IsNullOrWhiteSpace(obj.Response))
            {
                string npcResponse = obj.Response.Trim();

                // Add NPC response to history
                AddToHistory(ActiveNpcId, npc.Id, npcResponse);

                GD.Print($"{npc.Id}: {npcResponse}");
                EmitSignal(SignalName.ResponseReceived, npcResponse);

                return npcResponse;
            }
            else
            {
                GD.PrintErr("Empty response from Ollama");
                return "...";
            }
        }
        catch (Exception e)
        {
            GD.PrintErr($"Ollama error: {e.Message}");
            return "[AI generation failed]";
        }
    }

    private string BuildPrompt(Character npc, string playerMessage)
    {
        // Build character context
        var contextParts = new List<string>();

        contextParts.Add($"You are {npc.Id}, a {npc.Role} in Ashfall.");

        // Add key relationships (limit to most significant ones)
        var relationships = GetKeyRelationships(npc.Id, 3);
        if (relationships.Count > 0)
        {
            contextParts.Add("\nYour relationships:");
            foreach (var rel in relationships)
            {
                contextParts.Add($"- {rel}");
            }
        }

        // Add conversation history
        if (conversationHistory.ContainsKey(npc.Id) && conversationHistory[npc.Id].Count > 0)
        {
            contextParts.Add("\nRecent conversation:");
            var recentMessages = conversationHistory[npc.Id].TakeLast(6);
            foreach (var msg in recentMessages)
            {
                contextParts.Add($"{msg.Speaker}: {msg.Message}");
            }
        }

        // Add the current player message and instruction
        contextParts.Add($"\nPlayer: {playerMessage}");
        contextParts.Add($"\nRespond as {npc.Id} in 1-3 sentences. Stay in character:");

        return string.Join("\n", contextParts);
    }

    private List<string> GetKeyRelationships(string npcId, int maxCount)
    {
        var relationships = new List<string>();

        foreach (var otherNpc in NpcManager.Npcs)
        {
            if (otherNpc.Id == npcId)
                continue;

            var relationship = NpcManager.getRelationship(npcId, otherNpc.Id);

            if (!string.IsNullOrEmpty(relationship.AIGeneratedRelationshipDescription))
            {
                relationships.Add(
                    $"{otherNpc.Id}: {relationship.AIGeneratedRelationshipDescription}"
                );
            }

            if (relationships.Count >= maxCount)
                break;
        }

        return relationships;
    }

    private void AddToHistory(string npcId, string speaker, string message)
    {
        if (!conversationHistory.ContainsKey(npcId))
        {
            conversationHistory[npcId] = new List<DialogueMessage>();
        }

        conversationHistory[npcId].Add(new DialogueMessage
        {
            Speaker = speaker,
            Message = message,
            Timestamp = DateTime.Now
        });

        // Trim history if too long
        if (conversationHistory[npcId].Count > MaxHistorySize)
        {
            conversationHistory[npcId].RemoveAt(0);
        }
    }

    public List<DialogueMessage> GetHistory(string npcId)
    {
        if (conversationHistory.ContainsKey(npcId))
        {
            return new List<DialogueMessage>(conversationHistory[npcId]);
        }
        return new List<DialogueMessage>();
    }

    // GDScript-friendly version that returns Godot Array
    public Godot.Collections.Array GetHistoryArray(string npcId)
    {
        var array = new Godot.Collections.Array();
        if (conversationHistory.ContainsKey(npcId))
        {
            foreach (var message in conversationHistory[npcId])
            {
                var dict = new Godot.Collections.Dictionary();
                dict["Speaker"] = message.Speaker;
                dict["Message"] = message.Message;
                array.Add(dict);
            }
        }
        return array;
    }

    public void ClearHistory(string npcId)
    {
        if (conversationHistory.ContainsKey(npcId))
        {
            conversationHistory[npcId].Clear();
        }
    }
}

public class DialogueMessage
{
    public string Speaker { get; set; } = "";
    public string Message { get; set; } = "";
    public DateTime Timestamp { get; set; }
}
