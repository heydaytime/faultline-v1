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

		LoadHistory();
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
			SaveHistory();
			ActiveNpcId = "";
			EmitSignal(SignalName.DialogueEnded);
		}
	}

	public void SaveHistory()
	{
		var cfg = QuestManager.LoadSave();
		foreach (var kv in conversationHistory)
		{
			string section = "history_" + kv.Key;
			if (cfg.HasSection(section)) cfg.EraseSection(section);
			for (int i = 0; i < kv.Value.Count; i++)
			{
				var msg = kv.Value[i];
				cfg.SetValue(section, $"{i}_s", msg.Speaker);
				cfg.SetValue(section, $"{i}_m", msg.Message);
				cfg.SetValue(section, $"{i}_t", msg.Timestamp.ToString("o"));
			}
		}
		cfg.Save(QuestManager.SavePath);
	}

	private void LoadHistory()
	{
		var cfg = QuestManager.LoadSave();
		foreach (string section in cfg.GetSections())
		{
			if (!section.StartsWith("history_")) continue;
			string npcId = section.Substring(8);
			conversationHistory[npcId] = new List<DialogueMessage>();
			int i = 0;
			while (cfg.HasSectionKey(section, $"{i}_s"))
			{
				conversationHistory[npcId].Add(new DialogueMessage
				{
					Speaker = (string)cfg.GetValue(section, $"{i}_s"),
					Message = (string)cfg.GetValue(section, $"{i}_m"),
					Timestamp = DateTime.Parse((string)cfg.GetValue(section, $"{i}_t", DateTime.Now.ToString("o")))
				});
				i++;
			}
		}
		GD.Print($"[DialogueManager] Loaded history for {conversationHistory.Count} NPCs.");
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

		GD.Print($"Player: {playerMessage}");
		GD.Print($"Putting it through AI synthesizer...");
		playerMessage = await AISynthesizer.Synthesize(playerMessage);
		GD.Print($"Synthesized Player Message:{playerMessage}");


		AddToHistory(ActiveNpcId, "Player", playerMessage);

		var payload = new NpcDialoguePayload
		{
			Stream = false,
			PlayerInput = playerMessage,
			NpcName = npc.Id,
			NpcRole = npc.Role,
			ConversationHistory = GetHistory(ActiveNpcId),
		};

		try
		{
			var llamaRequest = new
			{
				prompt = payload.Prompt,
				max_tokens = 96,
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
			string? npcResponse = obj?.Choices?.FirstOrDefault()?.Text?.Trim();

			if (!string.IsNullOrWhiteSpace(npcResponse))
			{
				AddToHistory(ActiveNpcId, npc.Id, npcResponse);
				GD.Print($"{npc.Id}: {npcResponse}");
				QuestManager.Instance?.CheckDialogueForFlags(ActiveNpcId, playerMessage, npcResponse);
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

	public void ClearAllHistory()
	{
		conversationHistory.Clear();
		SaveHistory();
		GD.Print("[DialogueManager] All conversation history cleared.");
	}
}

public class DialogueMessage
{
	public string Speaker { get; set; } = "";
	public string Message { get; set; } = "";
	public DateTime Timestamp { get; set; }
}
