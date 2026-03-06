using Godot;

public partial class Town : Node2D
{
	private bool npcManagerReady = false;

	public override async void _Ready()
	{
		GD.Print("\n\n=== TOWN SCENE _Ready() CALLED ===\n");

		var loadingOverlay = CreateLoadingOverlay();
		AddChild(loadingOverlay);

		SetNpcInteractionsEnabled(false);
		await LlamaManager.StartServerAsync();
		NpcManager.Initialize();
		GD.Print("NPC Manager initialized with " + NpcManager.Npcs.Count + " NPCs.");

		npcManagerReady = true;
		SetNpcInteractionsEnabled(true);
		loadingOverlay.QueueFree();
	}

	private CanvasLayer CreateLoadingOverlay()
	{
		var font = GD.Load<Font>("res://data/fonts/PressStart2P-Regular.ttf");
		var layer = new CanvasLayer();
		layer.Layer = 10;

		var anchor = new Control();
		anchor.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		layer.AddChild(anchor);

		var panel = new PanelContainer();
		var style = new StyleBoxFlat();
		style.BgColor = new Color(0.04f, 0.03f, 0.09f, 0.92f);
		style.BorderColor = new Color(0.45f, 0.4f, 0.65f);
		style.SetBorderWidthAll(3);
		style.SetCornerRadiusAll(10);
		panel.AddThemeStyleboxOverride("panel", style);
		panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
		panel.Position = new Vector2(panel.Position.X, -80);
		anchor.AddChild(panel);

		var margin = new MarginContainer();
		margin.AddThemeConstantOverride("margin_left", 28);
		margin.AddThemeConstantOverride("margin_right", 28);
		margin.AddThemeConstantOverride("margin_top", 14);
		margin.AddThemeConstantOverride("margin_bottom", 14);
		panel.AddChild(margin);

		var label = new Label();
		label.Text = "Initializing NPCs...";
		label.AddThemeFontOverride("font", font);
		label.AddThemeFontSizeOverride("font_size", 12);
		label.AddThemeColorOverride("font_color", new Color(0.7f, 0.65f, 0.85f));
		margin.AddChild(label);

		return layer;
	}

	private void SetNpcInteractionsEnabled(bool enabled)
	{
		// Disable/enable all NPC Area2D nodes
		var npcs = GetTree().GetNodesInGroup("npcs");
		foreach (var npc in npcs)
		{
			if (npc is Area2D area)
			{
				area.Monitorable = enabled;
				area.Monitoring = enabled;
			}
		}
	}

	public override void _Process(double _delta) { }
}
