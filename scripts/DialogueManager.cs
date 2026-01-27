using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;

public partial class DialogueManager : Node
{
    public static DialogueManager Instance { get; private set; }

    private Dictionary<string, List<DialogueMessage>> conversationHistory = new();
    public string ActiveNpcId { get; private set; } = "";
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
            Instance = this;
        else
            QueueFree();
    }

    // Check if NPC system is ready for interactions
    public bool IsReady()
    {
        return NpcManager.IsInitialized && NpcManager.Npcs != null && NpcManager.Npcs.Count > 0;
    }

    public void StartDialogue(string npcId)
    {
        if (string.IsNullOrEmpty(npcId))
        {
            GD.PrintErr("Cannot start dialogue with null/empty NPC ID");
            return;
        }

        // Check if NpcManager is initialized
        if (NpcManager.Npcs == null || NpcManager.Npcs.Count == 0)
        {
            GD.PrintErr("NpcManager not yet initialized. Please wait...");
            return;
        }

        var npc = NpcManager.Npcs.FirstOrDefault(n => n.Id == npcId);
        if (npc == null)
        {
            GD.PrintErr($"NPC with ID '{npcId}' not found");
            return;
        }

        ActiveNpcId = npc.Id; // <-- set active NPC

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

        AddToHistory(ActiveNpcId, "Player", playerMessage);

        var payload = new NpcDialoguePayload
        {
            Model = "Llama-3.2-3B-Instruct-Q4_K_M",
            Stream = false,
            PlayerInput = playerMessage,
            NpcName = npc.Id,
            NpcRole = npc.Role,
            NpcRelationships = GetKeyRelationships(npc.Id, 5),
            ConversationHistory = GetHistory(ActiveNpcId),
        };

        try
        {
            var llamaRequest = new
            {
                model = payload.Model,
                prompt = payload.Prompt,
                max_tokens = 256,
                temperature = payload.Options.Temperature,
                top_p = payload.Options.TopP,
                seed = payload.Options.Seed,
                stream = false,
                stop = new[] { "\n---", "----", "\nPlayer:", "\nNPC:", "(Player)", "(NPC)" },
            };
            string response = await LlamaServer.PostCompletionAsync(
                new LlamaServerUrl { Endpoint = LlamaServerUrl.LlamaServerEndpoint.Completions },
                llamaRequest
            );

            var obj = JsonSerializer.Deserialize<LlamaCompletionResponse>(response);
            string? npcResponse = obj?.Choices?.FirstOrDefault()?.Text?.Trim();

            if (!string.IsNullOrWhiteSpace(npcResponse))
            {
                AddToHistory(ActiveNpcId, npc.Id, npcResponse);
                GD.Print($"{npc.Id}: {npcResponse}");
                EmitSignal(SignalName.ResponseReceived, npcResponse);
                return npcResponse;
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

    private List<string> GetKeyRelationships(string npcId, int maxCount)
    {
        var relationships = new List<string>();

        foreach (var otherNpc in NpcManager.Npcs)
        {
            if (otherNpc.Id == npcId)
                continue;

            var relationship = NpcManager.getRelationship(npcId, otherNpc.Id);
            if (!string.IsNullOrEmpty(relationship.AIGeneratedRelationshipDescription))
                relationships.Add(
                    $"{otherNpc.Id}: {relationship.AIGeneratedRelationshipDescription}"
                );

            if (relationships.Count >= maxCount)
                break;
        }

        return relationships;
    }

    private void AddToHistory(string npcId, string speaker, string message)
    {
        if (!conversationHistory.ContainsKey(npcId))
            conversationHistory[npcId] = new List<DialogueMessage>();

        conversationHistory[npcId]
            .Add(
                new DialogueMessage
                {
                    Speaker = speaker,
                    Message = message,
                    Timestamp = DateTime.Now,
                }
            );

        if (conversationHistory[npcId].Count > MaxHistorySize)
            conversationHistory[npcId] = conversationHistory[npcId]
                .Skip(conversationHistory[npcId].Count - MaxHistorySize)
                .ToList();
    }

    private List<DialogueMessage> GetHistory(string npcId)
    {
        if (!conversationHistory.ContainsKey(npcId))
            return new List<DialogueMessage>();
        return conversationHistory[npcId];
    }

    public Godot.Collections.Array GetHistoryArray(string npcId)
    {
        var array = new Godot.Collections.Array();
        if (conversationHistory.ContainsKey(npcId))
        {
            foreach (var message in conversationHistory[npcId])
            {
                var dict = new Godot.Collections.Dictionary
                {
                    ["Speaker"] = message.Speaker,
                    ["Message"] = message.Message,
                    ["Timestamp"] = message.Timestamp.ToString("o"),
                };
                array.Add(dict);
            }
        }
        return array;
    }

    public void ClearHistory(string npcId)
    {
        if (conversationHistory.ContainsKey(npcId))
            conversationHistory[npcId].Clear();
    }
}

public class DialogueMessage
{
    public string Speaker { get; set; } = "";
    public string Message { get; set; } = "";
    public DateTime Timestamp { get; set; }
}
