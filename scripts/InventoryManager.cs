using Godot;
using System;
using System.Collections.Generic;

public partial class InventoryManager : CanvasLayer
{
	private static InventoryManager _instance = null;

	public List<InventoryItem> Items { get; private set; } = new List<InventoryItem>();

	private Control _inventoryUI = null;
	private ItemTable _itemTable = null;
	private bool _isOpen = false;
	public bool IsOpen => _isOpen;

	private Control _inventoryContent;
	private Control _questsContent;
	private Control _settingsContent;
	private Button _activeTabButton;
	private int _tabIndex = 0;
	private List<(Control content, Button button)> _tabs;
	private Control _contentStack;

	private ProgressBar? _hpBar;
	private Label? _hpValueLabel;
	private ProgressBar? _mpBar;
	private Label? _mpValueLabel;

	private static readonly Color PurpleBorder = new Color(0.45f, 0.4f, 0.65f);
	private static readonly Color DarkBg = new Color(0.05f, 0.04f, 0.1f, 0.92f);
	private static readonly Color GoldText = new Color(1.0f, 0.9f, 0.5f);

	public override void _Ready()
	{
		if (_instance != null) { QueueFree(); return; }
		_instance = this;
		CreateInventoryUI();
		_inventoryUI.Visible = false;
		GD.Print("InventoryManager ready!");
	}

	public override void _Input(InputEvent @event)
	{
		if (@event is not InputEventKey keyEvent || !keyEvent.Pressed) return;

		if (keyEvent.Keycode == Key.I)
		{
			if (!string.IsNullOrEmpty(DialogueManager.Instance?.ActiveNpcId)) return;
			var sceneName = GetTree().CurrentScene?.Name;
			if (sceneName == "Menu" || sceneName == "Combat") return;
			ToggleInventory();
			GetTree().Root.SetInputAsHandled();
			return;
		}

		if (_isOpen && keyEvent.Keycode == Key.Escape)
		{
			ToggleInventory();
			GetTree().Root.SetInputAsHandled();
			return;
		}

		if (_isOpen && (keyEvent.Keycode == Key.Up || keyEvent.Keycode == Key.Down ||
						keyEvent.Keycode == Key.Left || keyEvent.Keycode == Key.Right))
		{
			int dir = (keyEvent.Keycode == Key.Down || keyEvent.Keycode == Key.Right) ? 1 : -1;
			_tabIndex = (_tabIndex + dir + _tabs.Count) % _tabs.Count;
			var (content, button) = _tabs[_tabIndex];
			SwitchTab(content, button);
			GetTree().Root.SetInputAsHandled();
		}
	}

	private void ToggleInventory()
	{
		_isOpen = !_isOpen;
		_inventoryUI.Visible = _isOpen;
		if (_isOpen)
		{
			GD.Print("Inventory opened");
			_itemTable?.QueueRedraw();

			int hp = QuestManager.Instance?.LoadPlayerHp(500) ?? 500;
			int charge = QuestManager.Instance?.LoadPlayerCharge(100) ?? 100;
			if (_hpBar != null) { _hpBar.Value = hp; if (_hpValueLabel != null) _hpValueLabel.Text = $"{hp} / 500"; }
			if (_mpBar != null) { _mpBar.Value = charge; if (_mpValueLabel != null) _mpValueLabel.Text = $"{charge} / 100"; }
		}
		else
		{
			GD.Print("Inventory closed");
			if (_clearConfirmLabel != null && GodotObject.IsInstanceValid(_clearConfirmLabel))
			{
				_clearConfirmLabel.QueueFree();
				_clearConfirmLabel = null;
			}
		}
	}

	private Control MakeStatBar(Font font, string statName, int current, int max, Color fillColor, Color bgColor, out ProgressBar barRef, out Label valueLabelRef)
	{
		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 4);

		var headerRow = new HBoxContainer();
		vbox.AddChild(headerRow);

		var nameLabel = new Label();
		nameLabel.Text = statName;
		nameLabel.AddThemeFontOverride("font", font);
		nameLabel.AddThemeFontSizeOverride("font_size", 9);
		nameLabel.AddThemeColorOverride("font_color", new Color(0.7f, 0.65f, 0.85f));
		nameLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		headerRow.AddChild(nameLabel);

		valueLabelRef = new Label();
		valueLabelRef.Text = $"{current} / {max}";
		valueLabelRef.AddThemeFontOverride("font", font);
		valueLabelRef.AddThemeFontSizeOverride("font_size", 9);
		valueLabelRef.AddThemeColorOverride("font_color", fillColor);
		headerRow.AddChild(valueLabelRef);

		barRef = new ProgressBar();
		barRef.MinValue = 0;
		barRef.MaxValue = max;
		barRef.Value = current;
		barRef.ShowPercentage = false;
		barRef.CustomMinimumSize = new Vector2(0, 12);

		var fillStyle = new StyleBoxFlat();
		fillStyle.BgColor = fillColor;
		fillStyle.SetCornerRadiusAll(4);
		barRef.AddThemeStyleboxOverride("fill", fillStyle);

		var bgStyle = new StyleBoxFlat();
		bgStyle.BgColor = bgColor;
		bgStyle.SetCornerRadiusAll(4);
		barRef.AddThemeStyleboxOverride("background", bgStyle);

		vbox.AddChild(barRef);

		return vbox;
	}

	private StyleBoxFlat MakePanel(bool shadow = true)
	{
		var style = new StyleBoxFlat();
		style.BgColor = DarkBg;
		style.SetBorderWidthAll(3);
		style.BorderColor = PurpleBorder;
		style.SetCornerRadiusAll(10);
		if (shadow)
		{
			style.ShadowColor = new Color(0, 0, 0, 0.5f);
			style.ShadowSize = 6;
			style.ShadowOffset = new Vector2(2, 2);
		}
		return style;
	}

	private StyleBoxFlat MakeTabStyle(bool active)
	{
		var style = new StyleBoxFlat();
		style.BgColor = active ? new Color(0.2f, 0.16f, 0.3f) : new Color(0.08f, 0.06f, 0.14f);
		style.BorderColor = active ? PurpleBorder : new Color(0.3f, 0.27f, 0.45f);
		style.SetBorderWidthAll(active ? 2 : 1);
		style.SetCornerRadiusAll(6);
		return style;
	}

	private Button MakeTabButton(string text, Font font)
	{
		var btn = new Button();
		btn.Text = text;
		btn.CustomMinimumSize = new Vector2(120, 44);
		btn.AddThemeFontOverride("font", font);
		btn.AddThemeFontSizeOverride("font_size", 9);
		btn.AddThemeStyleboxOverride("normal", MakeTabStyle(false));
		btn.AddThemeStyleboxOverride("hover", MakeTabStyle(true));
		btn.AddThemeStyleboxOverride("pressed", MakeTabStyle(true));
		btn.AddThemeColorOverride("font_color", new Color(0.7f, 0.65f, 0.85f));
		return btn;
	}

	private void SetTabActive(Button btn, bool active)
	{
		btn.AddThemeStyleboxOverride("normal", MakeTabStyle(active));
		btn.AddThemeColorOverride("font_color", active ? GoldText : new Color(0.7f, 0.65f, 0.85f));
	}

	private void SwitchTab(Control content, Button tabBtn)
	{
		// Rebuild quest panel fresh so completed quests are removed
		if (content == _questsContent)
		{
			var font = GD.Load<Font>("res://data/fonts/PressStart2P-Regular.ttf");
			_questsContent.QueueFree();
			_questsContent = BuildQuestsContent(font);
			_questsContent.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
			_questsContent.Visible = false;
			_contentStack.AddChild(_questsContent);
			content = _questsContent;
			_tabs[1] = (_questsContent, tabBtn);
		}

		_inventoryContent.Visible = false;
		_questsContent.Visible = false;
		_settingsContent.Visible = false;
		content.Visible = true;

		if (_activeTabButton != null) SetTabActive(_activeTabButton, false);
		_activeTabButton = tabBtn;
		SetTabActive(tabBtn, true);

		if (content == _inventoryContent)
			_itemTable?.QueueRedraw();
	}

	private void CreateInventoryUI()
	{
		var customFont = GD.Load<Font>("res://data/fonts/PressStart2P-Regular.ttf");

		_inventoryUI = new Control();
		_inventoryUI.AnchorsPreset = (int)Control.LayoutPreset.FullRect;
		_inventoryUI.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		AddChild(_inventoryUI);

		var background = new ColorRect();
		background.Color = new Color(0, 0, 0, 0.85f);
		background.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		_inventoryUI.AddChild(background);

		var centerContainer = new CenterContainer();
		centerContainer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		_inventoryUI.AddChild(centerContainer);

		var mainHBox = new HBoxContainer();
		mainHBox.AddThemeConstantOverride("separation", 30);
		centerContainer.AddChild(mainHBox);

		// === LEFT: Character avatar panel (unchanged) ===
		var avatarPanel = new PanelContainer();
		avatarPanel.AddThemeStyleboxOverride("panel", MakePanel());
		mainHBox.AddChild(avatarPanel);

		var avatarVBox = new VBoxContainer();
		avatarVBox.AddThemeConstantOverride("separation", 15);
		avatarPanel.AddChild(avatarVBox);

		var avatarMargin = new MarginContainer();
		avatarMargin.AddThemeConstantOverride("margin_left", 20);
		avatarMargin.AddThemeConstantOverride("margin_right", 20);
		avatarMargin.AddThemeConstantOverride("margin_top", 20);
		avatarMargin.AddThemeConstantOverride("margin_bottom", 20);
		avatarVBox.AddChild(avatarMargin);

		var avatarInnerVBox = new VBoxContainer();
		avatarInnerVBox.AddThemeConstantOverride("separation", 15);
		avatarMargin.AddChild(avatarInnerVBox);

		var characterLabel = new Label();
		characterLabel.Text = "CHARACTER";
		characterLabel.AddThemeFontOverride("font", customFont);
		characterLabel.AddThemeFontSizeOverride("font_size", 13);
		characterLabel.AddThemeColorOverride("font_color", new Color(0.7f, 0.65f, 0.85f));
		characterLabel.HorizontalAlignment = HorizontalAlignment.Center;
		avatarInnerVBox.AddChild(characterLabel);

		var avatarBorder = new PanelContainer();
		var avatarBorderStyle = new StyleBoxFlat();
		avatarBorderStyle.BgColor = new Color(0.03f, 0.02f, 0.08f);
		avatarBorderStyle.SetBorderWidthAll(3);
		avatarBorderStyle.BorderColor = PurpleBorder;
		avatarBorderStyle.SetCornerRadiusAll(6);
		avatarBorder.AddThemeStyleboxOverride("panel", avatarBorderStyle);
		avatarInnerVBox.AddChild(avatarBorder);

		var avatarImage = new TextureRect();
		avatarImage.Texture = GD.Load<Texture2D>("res://data/player.png");
		avatarImage.CustomMinimumSize = new Vector2(120, 120);
		avatarImage.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
		avatarImage.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
		avatarBorder.AddChild(avatarImage);

		var playerName = new Label();
		playerName.Text = "Player";
		playerName.AddThemeFontOverride("font", customFont);
		playerName.AddThemeFontSizeOverride("font_size", 14);
		playerName.AddThemeColorOverride("font_color", GoldText);
		playerName.HorizontalAlignment = HorizontalAlignment.Center;
		avatarInnerVBox.AddChild(playerName);

		// HP and MP bars
		int currentHp = QuestManager.Instance?.LoadPlayerHp(500) ?? 500;
		int currentCharge = QuestManager.Instance?.LoadPlayerCharge(100) ?? 100;
		avatarInnerVBox.AddChild(MakeStatBar(customFont, "HP", currentHp, 500, new Color(0.2f, 0.75f, 0.3f), new Color(0.05f, 0.12f, 0.05f), out _hpBar, out _hpValueLabel));
		avatarInnerVBox.AddChild(MakeStatBar(customFont, "MP", currentCharge, 100, new Color(0.5f, 0.35f, 0.95f), new Color(0.08f, 0.05f, 0.15f), out _mpBar, out _mpValueLabel));

		// === RIGHT: Tab side panel + Content panel ===
		var rightHBox = new HBoxContainer();
		rightHBox.AddThemeConstantOverride("separation", 0);
		mainHBox.AddChild(rightHBox);

		// Tab buttons side panel
		var tabPanel = new PanelContainer();
		tabPanel.AddThemeStyleboxOverride("panel", MakePanel());
		rightHBox.AddChild(tabPanel);

		var tabOuterMargin = new MarginContainer();
		tabOuterMargin.AddThemeConstantOverride("margin_left", 8);
		tabOuterMargin.AddThemeConstantOverride("margin_right", 8);
		tabOuterMargin.AddThemeConstantOverride("margin_top", 15);
		tabOuterMargin.AddThemeConstantOverride("margin_bottom", 15);
		tabPanel.AddChild(tabOuterMargin);

		var tabButtonsVBox = new VBoxContainer();
		tabButtonsVBox.AddThemeConstantOverride("separation", 8);
		tabOuterMargin.AddChild(tabButtonsVBox);

		var inventoryTabBtn = MakeTabButton("INVENTORY", customFont);
		var questsTabBtn = MakeTabButton("QUESTS", customFont);
		var settingsTabBtn = MakeTabButton("SETTINGS", customFont);
		tabButtonsVBox.AddChild(inventoryTabBtn);
		tabButtonsVBox.AddChild(questsTabBtn);
		tabButtonsVBox.AddChild(settingsTabBtn);

		// Content panel
		var contentPanel = new PanelContainer();
		contentPanel.AddThemeStyleboxOverride("panel", MakePanel());
		contentPanel.CustomMinimumSize = new Vector2(950, 700);
		rightHBox.AddChild(contentPanel);

		var contentOuterVBox = new VBoxContainer();
		contentOuterVBox.AddThemeConstantOverride("separation", 0);
		contentPanel.AddChild(contentOuterVBox);

		var contentMargin = new MarginContainer();
		contentMargin.AddThemeConstantOverride("margin_left", 25);
		contentMargin.AddThemeConstantOverride("margin_right", 25);
		contentMargin.AddThemeConstantOverride("margin_top", 20);
		contentMargin.AddThemeConstantOverride("margin_bottom", 10);
		contentMargin.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
		contentOuterVBox.AddChild(contentMargin);

		// Stack container — holds all content panes, only one visible at a time
		_contentStack = new Control();
		var contentStack = _contentStack;
		contentStack.CustomMinimumSize = new Vector2(900, 580);
		contentStack.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		contentStack.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
		contentMargin.AddChild(contentStack);

		_inventoryContent = BuildInventoryContent(customFont);
		_inventoryContent.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		contentStack.AddChild(_inventoryContent);

		_questsContent = BuildQuestsContent(customFont);
		_questsContent.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		_questsContent.Visible = false;
		contentStack.AddChild(_questsContent);

		_settingsContent = BuildSettingsContent(customFont);
		_settingsContent.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		_settingsContent.Visible = false;
		contentStack.AddChild(_settingsContent);

		// Close button — always visible at the bottom
		var closeMargin = new MarginContainer();
		closeMargin.AddThemeConstantOverride("margin_left", 25);
		closeMargin.AddThemeConstantOverride("margin_right", 25);
		closeMargin.AddThemeConstantOverride("margin_bottom", 15);
		contentOuterVBox.AddChild(closeMargin);

		var closeButton = new Button();
		closeButton.Text = "Close [I]";
		closeButton.CustomMinimumSize = new Vector2(140, 44);
		closeButton.AddThemeFontOverride("font", customFont);
		closeButton.AddThemeFontSizeOverride("font_size", 12);

		var btnNormal = new StyleBoxFlat();
		btnNormal.BgColor = new Color(0.1f, 0.08f, 0.18f, 0.9f);
		btnNormal.BorderColor = PurpleBorder;
		btnNormal.SetBorderWidthAll(2);
		btnNormal.SetCornerRadiusAll(8);
		closeButton.AddThemeStyleboxOverride("normal", btnNormal);

		var btnHover = new StyleBoxFlat();
		btnHover.BgColor = new Color(0.2f, 0.16f, 0.3f, 0.95f);
		btnHover.BorderColor = PurpleBorder;
		btnHover.SetBorderWidthAll(3);
		btnHover.SetCornerRadiusAll(8);
		closeButton.AddThemeStyleboxOverride("hover", btnHover);

		var btnPressed = new StyleBoxFlat();
		btnPressed.BgColor = new Color(0.28f, 0.22f, 0.38f, 0.95f);
		btnPressed.BorderColor = PurpleBorder;
		btnPressed.SetBorderWidthAll(3);
		btnPressed.SetCornerRadiusAll(8);
		closeButton.AddThemeStyleboxOverride("pressed", btnPressed);

		closeButton.AddThemeColorOverride("font_color", new Color(0.9f, 0.88f, 1.0f));
		closeButton.Pressed += ToggleInventory;
		closeButton.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
		closeMargin.AddChild(closeButton);

		// Build tab list for arrow key cycling
		_tabs = new List<(Control, Button)>
		{
			(_inventoryContent, inventoryTabBtn),
			(_questsContent, questsTabBtn),
			(_settingsContent, settingsTabBtn),
		};

		// Wire up tab buttons
		inventoryTabBtn.Pressed += () => { _tabIndex = 0; SwitchTab(_inventoryContent, inventoryTabBtn); };
		questsTabBtn.Pressed += () => { _tabIndex = 1; SwitchTab(_questsContent, questsTabBtn); };
		settingsTabBtn.Pressed += () => { _tabIndex = 2; SwitchTab(_settingsContent, settingsTabBtn); };

		// Set initial active tab
		_activeTabButton = inventoryTabBtn;
		SetTabActive(inventoryTabBtn, true);
	}

	private Control BuildInventoryContent(Font customFont)
	{
		var container = new VBoxContainer();
		container.AddThemeConstantOverride("separation", 15);

		var title = new Label();
		title.Text = "INVENTORY";
		title.AddThemeFontOverride("font", customFont);
		title.AddThemeFontSizeOverride("font_size", 20);
		title.AddThemeColorOverride("font_color", GoldText);
		title.HorizontalAlignment = HorizontalAlignment.Center;
		container.AddChild(title);

		var separator = new HSeparator();
		var sepStyle = new StyleBoxFlat();
		sepStyle.BgColor = PurpleBorder;
		sepStyle.ContentMarginTop = 1;
		separator.AddThemeStyleboxOverride("separator", sepStyle);
		container.AddChild(separator);

		_itemTable = new ItemTable(this, customFont);
		_itemTable.CustomMinimumSize = new Vector2(900, 520);
		container.AddChild(_itemTable);

		return container;
	}

	private Control BuildQuestsContent(Font customFont)
	{
		var container = new VBoxContainer();
		container.AddThemeConstantOverride("separation", 15);

		var title = new Label();
		title.Text = "QUESTS";
		title.AddThemeFontOverride("font", customFont);
		title.AddThemeFontSizeOverride("font_size", 20);
		title.AddThemeColorOverride("font_color", GoldText);
		title.HorizontalAlignment = HorizontalAlignment.Center;
		container.AddChild(title);

		var separator = new HSeparator();
		var sepStyle = new StyleBoxFlat();
		sepStyle.BgColor = PurpleBorder;
		sepStyle.ContentMarginTop = 1;
		separator.AddThemeStyleboxOverride("separator", sepStyle);
		container.AddChild(separator);

		var allQuests = QuestManager.Instance?.ActiveQuests ?? new List<Quest>();
		var quests = allQuests.FindAll(q => q.Status != QuestStatus.Complete && q.Status != QuestStatus.Failed);

		if (quests.Count == 0)
		{
			var emptyLabel = new Label();
			emptyLabel.Text = "No active quests.";
			emptyLabel.AddThemeFontOverride("font", customFont);
			emptyLabel.AddThemeFontSizeOverride("font_size", 11);
			emptyLabel.AddThemeColorOverride("font_color", new Color(0.4f, 0.37f, 0.55f));
			emptyLabel.HorizontalAlignment = HorizontalAlignment.Center;
			container.AddChild(emptyLabel);
		}
		else
		{
			foreach (var quest in quests)
			{
				var questBox = new VBoxContainer();
				questBox.AddThemeConstantOverride("separation", 6);
				container.AddChild(questBox);

				var questName = new Label();
				bool isDone = quest.Status == QuestStatus.Complete;
				questName.Text = (isDone ? "[DONE] " : ">> ") + quest.Name;
				questName.AddThemeFontOverride("font", customFont);
				questName.AddThemeFontSizeOverride("font_size", 11);
				questName.AddThemeColorOverride("font_color", isDone ? new Color(0.5f, 0.8f, 0.5f) : GoldText);
				questName.AutowrapMode = TextServer.AutowrapMode.WordSmart;
				questBox.AddChild(questName);

				var questDesc = new Label();
				questDesc.Text = quest.Stages.TryGetValue(quest.CurrentStageId, out var currentStage)
					? currentStage.Description
					: quest.Description;
				questDesc.AddThemeFontOverride("font", customFont);
				questDesc.AddThemeFontSizeOverride("font_size", 8);
				questDesc.AddThemeColorOverride("font_color", new Color(0.75f, 0.72f, 0.9f));
				questDesc.AutowrapMode = TextServer.AutowrapMode.WordSmart;
				questBox.AddChild(questDesc);

				var questSep = new HSeparator();
				var qSepStyle = new StyleBoxFlat();
				qSepStyle.BgColor = new Color(0.3f, 0.27f, 0.45f, 0.5f);
				qSepStyle.ContentMarginTop = 1;
				questSep.AddThemeStyleboxOverride("separator", qSepStyle);
				container.AddChild(questSep);
			}
		}

		return container;
	}

	private Control BuildSettingsContent(Font customFont)
	{
		var container = new VBoxContainer();
		container.AddThemeConstantOverride("separation", 15);

		var title = new Label();
		title.Text = "SETTINGS";
		title.AddThemeFontOverride("font", customFont);
		title.AddThemeFontSizeOverride("font_size", 20);
		title.AddThemeColorOverride("font_color", GoldText);
		title.HorizontalAlignment = HorizontalAlignment.Center;
		container.AddChild(title);

		var separator = new HSeparator();
		var sepStyle = new StyleBoxFlat();
		sepStyle.BgColor = PurpleBorder;
		sepStyle.ContentMarginTop = 1;
		separator.AddThemeStyleboxOverride("separator", sepStyle);
		container.AddChild(separator);

		// Reset world row
		var rowBox = new HBoxContainer();
		rowBox.AddThemeConstantOverride("separation", 20);
		container.AddChild(rowBox);

		var rowLabel = new Label();
		rowLabel.Text = "Reset World";
		rowLabel.AddThemeFontOverride("font", customFont);
		rowLabel.AddThemeFontSizeOverride("font_size", 10);
		rowLabel.AddThemeColorOverride("font_color", new Color(0.75f, 0.72f, 0.9f));
		rowLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		rowLabel.VerticalAlignment = VerticalAlignment.Center;
		rowLabel.AutowrapMode = TextServer.AutowrapMode.Off;
		rowBox.AddChild(rowLabel);

		var resetBtn = new Button();
		resetBtn.Text = "Reset World";
		resetBtn.CustomMinimumSize = new Vector2(160, 40);
		resetBtn.AddThemeFontOverride("font", customFont);
		resetBtn.AddThemeFontSizeOverride("font_size", 10);

		var btnNormal = new StyleBoxFlat();
		btnNormal.BgColor = new Color(0.18f, 0.08f, 0.08f, 0.9f);
		btnNormal.BorderColor = new Color(0.7f, 0.3f, 0.3f);
		btnNormal.SetBorderWidthAll(2);
		btnNormal.SetCornerRadiusAll(6);
		resetBtn.AddThemeStyleboxOverride("normal", btnNormal);

		var btnHover = new StyleBoxFlat();
		btnHover.BgColor = new Color(0.3f, 0.12f, 0.12f, 0.95f);
		btnHover.BorderColor = new Color(0.9f, 0.4f, 0.4f);
		btnHover.SetBorderWidthAll(2);
		btnHover.SetCornerRadiusAll(6);
		resetBtn.AddThemeStyleboxOverride("hover", btnHover);

		resetBtn.AddThemeColorOverride("font_color", new Color(1.0f, 0.6f, 0.6f));
		resetBtn.Pressed += OnResetWorldPressed;
		rowBox.AddChild(resetBtn);

		return container;
	}

	private Label? _clearConfirmLabel;

	private async void OnResetWorldPressed()
	{
		QuestManager.Instance?.ResetWorld();

		if (_clearConfirmLabel == null || !GodotObject.IsInstanceValid(_clearConfirmLabel))
		{
			var font = GD.Load<Font>("res://data/fonts/PressStart2P-Regular.ttf");
			_clearConfirmLabel = new Label();
			_clearConfirmLabel.AddThemeFontOverride("font", font);
			_clearConfirmLabel.AddThemeFontSizeOverride("font_size", 9);
			_clearConfirmLabel.AddThemeColorOverride("font_color", new Color(0.5f, 0.9f, 0.5f));
			_settingsContent?.AddChild(_clearConfirmLabel);
		}

		_clearConfirmLabel.Text = "World reset.";

		await ToSignal(GetTree().CreateTimer(1.0f), SceneTreeTimer.SignalName.Timeout);
		_isOpen = false;
		_inventoryUI.Visible = false;
		GetTree().ChangeSceneToFile("res://scenes/town/town.tscn");
	}

	public void AddItem(string itemName, int quantity = 1)
	{
		int existingIndex = Items.FindIndex(item => item.Name == itemName);
		if (existingIndex != -1)
		{
			var item = Items[existingIndex];
			item.Quantity += quantity;
			Items[existingIndex] = item;
		}
		else
		{
			Items.Add(new InventoryItem(itemName, quantity));
		}
		GD.Print($"Added {quantity} x {itemName}");
		RefreshUI();
	}

	public void RemoveItem(string itemName, int quantity = 1)
	{
		int existingIndex = Items.FindIndex(i => i.Name == itemName);
		if (existingIndex != -1)
		{
			var item = Items[existingIndex];
			item.Quantity -= quantity;
			if (item.Quantity <= 0)
				Items.RemoveAt(existingIndex);
			else
				Items[existingIndex] = item;
			GD.Print($"Removed {quantity} x {itemName}");
			RefreshUI();
		}
	}

	public void ClearAllItems()
	{
		Items.Clear();
		RefreshUI();
	}

	private void RefreshUI()
	{
		if (_itemTable != null && _inventoryUI != null && _inventoryUI.Visible)
			_itemTable.QueueRedraw();
	}

	public static InventoryManager GetInstance() => _instance;
}

public struct InventoryItem
{
	public string Name;
	public int Quantity;

	public InventoryItem(string name, int quantity = 1)
	{
		Name = name;
		Quantity = quantity;
	}
}

public partial class ItemTable : Control
{
	private InventoryManager _inventoryManager;
	private Font _font;

	public ItemTable(InventoryManager inventoryManager, Font font)
	{
		_inventoryManager = inventoryManager;
		_font = font;
	}

	public override void _Draw()
	{
		var items = _inventoryManager.Items;
		int rowHeight = 40;
		int[] colWidths = { 700, 150 };
		int totalWidth = colWidths[0] + colWidths[1];
		int startX = 10;
		int startY = 10;
		int fontSize = 11;

		var headerBg    = new Color(0.1f,  0.08f, 0.18f);
		var headerText  = new Color(0.7f,  0.65f, 0.85f);
		var rowEven     = new Color(0.07f, 0.06f, 0.13f);
		var rowOdd      = new Color(0.05f, 0.04f, 0.10f);
		var itemText    = new Color(0.9f,  0.88f, 1.0f);
		var quantityText = new Color(1.0f, 0.9f,  0.5f);
		var borderColor = new Color(0.45f, 0.4f,  0.65f);
		var emptyText   = new Color(0.4f,  0.37f, 0.55f);

		DrawRect(new Rect2(startX, startY, totalWidth, rowHeight), headerBg);
		DrawString(_font, new Vector2(startX + 15, startY + 26),
			"ITEM", HorizontalAlignment.Left, -1, fontSize, headerText);
		DrawString(_font, new Vector2(startX + colWidths[0] + 10, startY + 26),
			"QTY", HorizontalAlignment.Left, -1, fontSize, headerText);
		DrawLine(
			new Vector2(startX, startY + rowHeight),
			new Vector2(startX + totalWidth, startY + rowHeight),
			borderColor, 2.0f);

		for (int i = 0; i < items.Count; i++)
		{
			int y = startY + (i + 1) * rowHeight;
			DrawRect(new Rect2(startX, y, totalWidth, rowHeight), i % 2 == 0 ? rowEven : rowOdd);
			DrawString(_font, new Vector2(startX + 15, y + 26),
				items[i].Name, HorizontalAlignment.Left, -1, fontSize, itemText);
			DrawString(_font, new Vector2(startX + colWidths[0] + 10, y + 26),
				"x" + items[i].Quantity.ToString(), HorizontalAlignment.Left, -1, fontSize, quantityText);
		}

		int tableHeight = (items.Count + 1) * rowHeight;
		if (items.Count == 0) tableHeight = rowHeight + 80;

		DrawRect(new Rect2(startX, startY, totalWidth, tableHeight), borderColor, false, 2.0f);
		DrawLine(
			new Vector2(startX + colWidths[0], startY),
			new Vector2(startX + colWidths[0], startY + tableHeight),
			borderColor, 1.0f);

		if (items.Count == 0)
		{
			DrawString(_font,
				new Vector2(startX + totalWidth / 2, startY + rowHeight + 45),
				"No items yet", HorizontalAlignment.Center, -1, fontSize, emptyText);
		}
	}
}
