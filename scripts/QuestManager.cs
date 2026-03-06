using Godot;
using System.Collections.Generic;

public partial class QuestManager : Node
{
	private static QuestManager? _instance;
	public static QuestManager? Instance => _instance;

	public List<Quest> ActiveQuests { get; private set; } = new();
	private Dictionary<string, bool> _flags = new();

	public const string SavePath = "user://save.cfg";

	public override void _Ready()
	{
		if (_instance != null) { QueueFree(); return; }
		_instance = this;

		LoadFlags();
		RegisterGemstoneQuest();
		GD.Print("QuestManager ready!");
	}

	// --- Shared save file access ---

	public static ConfigFile LoadSave()
	{
		var cfg = new ConfigFile();
		cfg.Load(SavePath); // silently ignores missing file
		return cfg;
	}

	// --- Flag persistence ---

	private void SaveFlags()
	{
		var cfg = LoadSave();
		foreach (var kv in _flags)
			cfg.SetValue("flags", kv.Key, kv.Value);
		cfg.Save(SavePath);
	}

	private void LoadFlags()
	{
		var cfg = LoadSave();
		if (!cfg.HasSection("flags")) return;
		foreach (string key in cfg.GetSectionKeys("flags"))
			_flags[key] = (bool)cfg.GetValue("flags", key);
		GD.Print($"[QuestManager] Loaded {_flags.Count} flags.");
	}

	// --- Player HP persistence ---

	public void SavePlayerHp(int hp)
	{
		var cfg = LoadSave();
		cfg.SetValue("player", "hp", hp);
		cfg.Save(SavePath);
	}

	public int LoadPlayerHp(int defaultHp) =>
		(int)LoadSave().GetValue("player", "hp", defaultHp);

	public void SavePlayerCharge(int charge)
	{
		var cfg = LoadSave();
		cfg.SetValue("player", "charge", charge);
		cfg.Save(SavePath);
	}

	public int LoadPlayerCharge(int defaultCharge) =>
		(int)LoadSave().GetValue("player", "charge", defaultCharge);

	// --- World reset ---

	public void ResetWorld()
	{
		// Clear all flags and reset quest states
		_flags.Clear();
		foreach (var quest in ActiveQuests)
		{
			quest.Status = QuestStatus.NotStarted;
			quest.CurrentStageId = "not_started";
		}

		// Wipe save file and write clean player stats
		var cfg = new ConfigFile();
		cfg.SetValue("player", "hp", 500);
		cfg.SetValue("player", "charge", 100);
		cfg.Save(SavePath);

		// Clear inventory and dialogue history
		InventoryManager.GetInstance()?.ClearAllItems();
		DialogueManager.Instance?.ClearAllHistory();

		GD.Print("[QuestManager] World reset.");
	}

	// --- Built-in quests ---

	private void RegisterGemstoneQuest()
	{
		var quest = new Quest
		{
			Id = "red_gemstone",
			Name = "Obtain the Red Gemstone",
			Description = "Somewhere in the forest lies a mysterious red gemstone.",
			Stages = new Dictionary<string, QuestStage>
			{
				["not_started"] = new QuestStage
				{
					Id = "not_started",
					Description = "You haven't heard about the gemstone yet.",
					Transitions = new List<QuestTransition>
					{
						new QuestTransition { RequiredFlag = "gemstone_mentioned", NextStageId = "investigating" }
					}
				},
				["investigating"] = new QuestStage
				{
					Id = "investigating",
					Description = "Search the forest for the red gemstone.",
					Transitions = new List<QuestTransition>
					{
						new QuestTransition { RequiredFlag = "gemstone_picked_up", NextStageId = "complete" }
					}
				}
			}
		};

		// Restore state from saved flags
		if (GetFlag("gemstone_picked_up"))
		{
			quest.Status = QuestStatus.Complete;
			quest.CurrentStageId = "complete";
		}
		else if (GetFlag("gemstone_mentioned"))
		{
			quest.Status = QuestStatus.InProgress;
			quest.CurrentStageId = "investigating";
		}

		ActiveQuests.Add(quest);
		RegisterDialogueFlag("gemstone", "gemstone_mentioned");
	}

	// --- Flag system ---

	public void SetFlag(string flag)
	{
		_flags[flag] = true;
		GD.Print($"[QuestManager] Flag set: {flag}");
		SaveFlags();
		EvaluateAllQuests();
	}

	public bool GetFlag(string flag) => _flags.GetValueOrDefault(flag, false);

	// --- Quest management ---

	public void AddQuest(Quest quest)
	{
		ActiveQuests.Add(quest);
		GD.Print($"[QuestManager] Quest added: {quest.Name}");
		EvaluateAllQuests();
	}

	private void EvaluateAllQuests()
	{
		foreach (var quest in ActiveQuests)
		{
			if (quest.Status == QuestStatus.Complete || quest.Status == QuestStatus.Failed)
				continue;

			if (!quest.Stages.TryGetValue(quest.CurrentStageId, out var stage))
				continue;

			foreach (var transition in stage.Transitions)
			{
				if (_flags.GetValueOrDefault(transition.RequiredFlag, false))
				{
					GD.Print($"[QuestManager] '{quest.Name}' advanced: {quest.CurrentStageId} → {transition.NextStageId}");
					quest.CurrentStageId = transition.NextStageId;

					if (transition.NextStageId == "complete")
					{
						quest.Status = QuestStatus.Complete;
					}
					else if (transition.NextStageId == "failed")
					{
						quest.Status = QuestStatus.Failed;
					}
					else
					{
						quest.Status = QuestStatus.InProgress;
					}
					break;
				}
			}
		}
	}

	// --- Dialogue integration ---

	public void CheckDialogueForFlags(string npcId, string playerMessage, string npcResponse)
	{
		// Override this pattern per-quest or expand here as quests are added.
		// Example: flag when certain topics come up in conversation.
		var combined = (playerMessage + " " + npcResponse).ToLower();

		// Placeholder: future quests register their own keyword → flag mappings
		foreach (var mapping in _dialogueFlagMappings)
		{
			if ((mapping.NpcId == null || mapping.NpcId == npcId)
				&& combined.Contains(mapping.Keyword)
				&& !GetFlag(mapping.Flag))
			{
				SetFlag(mapping.Flag);
			}
		}
	}

	private List<DialogueFlagMapping> _dialogueFlagMappings = new();

	public void RegisterDialogueFlag(string keyword, string flag, string? npcId = null)
	{
		_dialogueFlagMappings.Add(new DialogueFlagMapping { Keyword = keyword, Flag = flag, NpcId = npcId });
	}

	// --- Legacy compat ---

	public void CompleteQuest(string questName)
	{
		var quest = ActiveQuests.Find(q => q.Name == questName);
		if (quest != null)
		{
			quest.Status = QuestStatus.Complete;
			quest.CurrentStageId = "complete";
		}
	}

	public void ShowCompleteBanner(string questName)
	{
		var font = GD.Load<Font>("res://data/fonts/PressStart2P-Regular.ttf");

		var layer = new CanvasLayer();
		layer.Layer = 20;
		GetTree().Root.AddChild(layer);

		// Outer anchor container
		var anchor = new Control();
		anchor.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		layer.AddChild(anchor);

		// Panel centered horizontally near the top
		var panel = new PanelContainer();
		var style = new StyleBoxFlat();
		style.BgColor = new Color(0.04f, 0.03f, 0.09f, 0.95f);
		style.BorderColor = new Color(1.0f, 0.85f, 0.3f);
		style.SetBorderWidthAll(3);
		style.SetCornerRadiusAll(10);
		style.ShadowColor = new Color(0, 0, 0, 0.6f);
		style.ShadowSize = 8;
		style.ShadowOffset = new Vector2(0, 3);
		panel.AddThemeStyleboxOverride("panel", style);
		panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
		panel.Position = new Vector2(panel.Position.X, 80);
		panel.Modulate = new Color(1, 1, 1, 0);
		anchor.AddChild(panel);

		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 8);
		panel.AddChild(vbox);

		var margin = new MarginContainer();
		margin.AddThemeConstantOverride("margin_left", 40);
		margin.AddThemeConstantOverride("margin_right", 40);
		margin.AddThemeConstantOverride("margin_top", 18);
		margin.AddThemeConstantOverride("margin_bottom", 18);
		vbox.AddChild(margin);

		var inner = new VBoxContainer();
		inner.AddThemeConstantOverride("separation", 10);
		margin.AddChild(inner);

		var titleLabel = new Label();
		titleLabel.Text = "QUEST COMPLETE!";
		titleLabel.AddThemeFontOverride("font", font);
		titleLabel.AddThemeFontSizeOverride("font_size", 18);
		titleLabel.AddThemeColorOverride("font_color", new Color(1.0f, 0.85f, 0.3f));
		titleLabel.HorizontalAlignment = HorizontalAlignment.Center;
		inner.AddChild(titleLabel);

		var nameLabel = new Label();
		nameLabel.Text = questName;
		nameLabel.AddThemeFontOverride("font", font);
		nameLabel.AddThemeFontSizeOverride("font_size", 10);
		nameLabel.AddThemeColorOverride("font_color", new Color(0.85f, 0.82f, 1.0f));
		nameLabel.HorizontalAlignment = HorizontalAlignment.Center;
		inner.AddChild(nameLabel);

		// Animate: fade in → hold → fade out → free
		var tween = layer.CreateTween();
		tween.TweenProperty(panel, "modulate:a", 1.0f, 0.4f).SetEase(Tween.EaseType.Out);
		tween.TweenInterval(2.5f);
		tween.TweenProperty(panel, "modulate:a", 0.0f, 0.6f).SetEase(Tween.EaseType.In);
		tween.TweenCallback(Callable.From(() => layer.QueueFree()));
	}
}

public enum QuestStatus { NotStarted, InProgress, Complete, Failed }

public class QuestStage
{
	public string Id = "";
	public string Description = "";
	public List<QuestTransition> Transitions = new();
}

public class QuestTransition
{
	public string RequiredFlag = "";
	public string NextStageId = "";
}

public class Quest
{
	public string Id = "";
	public string Name = "";
	public string Description = "";
	public QuestStatus Status = QuestStatus.NotStarted;
	public string CurrentStageId = "not_started";
	public Dictionary<string, QuestStage> Stages = new();
}

public class DialogueFlagMapping
{
	public string Keyword = "";
	public string Flag = "";
	public string? NpcId = null;
}
