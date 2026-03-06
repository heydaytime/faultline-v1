using Godot;
using System.Collections.Generic;

public partial class QuestManager : Node
{
	private static QuestManager? _instance;
	public static QuestManager? Instance => _instance;

	public List<Quest> ActiveQuests { get; private set; } = new List<Quest>();

	public override void _Ready()
	{
		if (_instance != null) { QueueFree(); return; }
		_instance = this;

		ActiveQuests.Add(new Quest(
			"Obtain the Red Gemstone",
			"Find and obtain the mysterious red gemstone."
		));

		GD.Print("QuestManager ready!");
	}

	public void CompleteQuest(string questName)
	{
		var quest = ActiveQuests.Find(q => q.Name == questName);
		if (quest != null)
			quest.IsComplete = true;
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

public class Quest
{
	public string Name;
	public string Description;
	public bool IsComplete;

	public Quest(string name, string description)
	{
		Name = name;
		Description = description;
		IsComplete = false;
	}
}
