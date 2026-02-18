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

	private static readonly Color PurpleBorder = new Color(0.45f, 0.4f, 0.65f);
	private static readonly Color DarkBg = new Color(0.05f, 0.04f, 0.1f, 0.92f);
	private static readonly Color GoldText = new Color(1.0f, 0.9f, 0.5f);

	public override void _Ready()
	{
		// Singleton pattern
		if (_instance != null)
		{
			QueueFree();
			return;
		}
		_instance = this;

		CreateInventoryUI();
		_inventoryUI.Visible = false;
		GD.Print("InventoryManager ready!");
	}

	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventKey keyEvent && keyEvent.Pressed && keyEvent.Keycode == Key.I)
		{
			// Don't open inventory during dialogue
			if (!string.IsNullOrEmpty(DialogueManager.Instance?.ActiveNpcId))
				return;

			// Don't open inventory on menu screen
			var sceneName = GetTree().CurrentScene?.Name;
			if (sceneName == "Menu" || sceneName == "Combat")
				return;

			ToggleInventory();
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
		}
		else
		{
			GD.Print("Inventory closed");
		}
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

	private void CreateInventoryUI()
	{
		var customFont = GD.Load<Font>("res://data/fonts/PressStart2P-Regular.ttf");

		_inventoryUI = new Control();
		_inventoryUI.AnchorsPreset = (int)Control.LayoutPreset.FullRect;
		_inventoryUI.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		AddChild(_inventoryUI);

		// Dark semi-transparent fullscreen background
		var background = new ColorRect();
		background.Color = new Color(0, 0, 0, 0.85f);
		background.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		_inventoryUI.AddChild(background);

		// Main centered container
		var centerContainer = new CenterContainer();
		centerContainer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		_inventoryUI.AddChild(centerContainer);

		// Horizontal layout for avatar + inventory panel
		var mainHBox = new HBoxContainer();
		mainHBox.AddThemeConstantOverride("separation", 30);
		centerContainer.AddChild(mainHBox);

		// Left side - Character avatar panel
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

		// Character label
		var characterLabel = new Label();
		characterLabel.Text = "CHARACTER";
		characterLabel.AddThemeFontOverride("font", customFont);
		characterLabel.AddThemeFontSizeOverride("font_size", 13);
		characterLabel.AddThemeColorOverride("font_color", new Color(0.7f, 0.65f, 0.85f));
		characterLabel.HorizontalAlignment = HorizontalAlignment.Center;
		avatarInnerVBox.AddChild(characterLabel);

		// Avatar image with border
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

		// Player name
		var playerName = new Label();
		playerName.Text = "Player";
		playerName.AddThemeFontOverride("font", customFont);
		playerName.AddThemeFontSizeOverride("font_size", 14);
		playerName.AddThemeColorOverride("font_color", GoldText);
		playerName.HorizontalAlignment = HorizontalAlignment.Center;
		avatarInnerVBox.AddChild(playerName);

		// Right side - Inventory panel
		var inventoryPanel = new PanelContainer();
		inventoryPanel.AddThemeStyleboxOverride("panel", MakePanel());
		inventoryPanel.CustomMinimumSize = new Vector2(500, 400);
		mainHBox.AddChild(inventoryPanel);

		var invVBox = new VBoxContainer();
		invVBox.AddThemeConstantOverride("separation", 10);
		inventoryPanel.AddChild(invVBox);

		var invMargin = new MarginContainer();
		invMargin.AddThemeConstantOverride("margin_left", 25);
		invMargin.AddThemeConstantOverride("margin_right", 25);
		invMargin.AddThemeConstantOverride("margin_top", 20);
		invMargin.AddThemeConstantOverride("margin_bottom", 20);
		invVBox.AddChild(invMargin);

		var invInnerVBox = new VBoxContainer();
		invInnerVBox.AddThemeConstantOverride("separation", 15);
		invMargin.AddChild(invInnerVBox);

		// Title
		var title = new Label();
		title.Text = "INVENTORY";
		title.AddThemeFontOverride("font", customFont);
		title.AddThemeFontSizeOverride("font_size", 20);
		title.AddThemeColorOverride("font_color", GoldText);
		title.HorizontalAlignment = HorizontalAlignment.Center;
		invInnerVBox.AddChild(title);

		// Separator line
		var separator = new HSeparator();
		var sepStyle = new StyleBoxFlat();
		sepStyle.BgColor = PurpleBorder;
		sepStyle.ContentMarginTop = 1;
		separator.AddThemeStyleboxOverride("separator", sepStyle);
		invInnerVBox.AddChild(separator);

		// Item table
		_itemTable = new ItemTable(this, customFont);
		_itemTable.CustomMinimumSize = new Vector2(450, 280);
		invInnerVBox.AddChild(_itemTable);

		// Close button — styled like combat buttons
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
		invInnerVBox.AddChild(closeButton);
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
			{
				Items.RemoveAt(existingIndex);
			}
			else
			{
				Items[existingIndex] = item;
			}
			GD.Print($"Removed {quantity} x {itemName}");
			RefreshUI();
		}
	}

	private void RefreshUI()
	{
		if (_itemTable != null && _inventoryUI != null && _inventoryUI.Visible)
		{
			_itemTable.QueueRedraw();
		}
	}

	public static InventoryManager GetInstance()
	{
		return _instance;
	}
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
		int[] colWidths = { 300, 100 };
		int totalWidth = colWidths[0] + colWidths[1];
		int startX = 10;
		int startY = 10;
		int fontSize = 11;

		// Colors — purple JRPG theme
		var headerBg    = new Color(0.1f,  0.08f, 0.18f);
		var headerText  = new Color(0.7f,  0.65f, 0.85f);
		var rowEven     = new Color(0.07f, 0.06f, 0.13f);
		var rowOdd      = new Color(0.05f, 0.04f, 0.10f);
		var itemText    = new Color(0.9f,  0.88f, 1.0f);
		var quantityText = new Color(1.0f, 0.9f,  0.5f);
		var borderColor = new Color(0.45f, 0.4f,  0.65f);
		var emptyText   = new Color(0.4f,  0.37f, 0.55f);

		// Header row
		DrawRect(new Rect2(startX, startY, totalWidth, rowHeight), headerBg);

		DrawString(_font, new Vector2(startX + 15, startY + 26),
			"ITEM", HorizontalAlignment.Left, -1, fontSize, headerText);
		DrawString(_font, new Vector2(startX + colWidths[0] + 10, startY + 26),
			"QTY", HorizontalAlignment.Left, -1, fontSize, headerText);

		// Header bottom border
		DrawLine(
			new Vector2(startX, startY + rowHeight),
			new Vector2(startX + totalWidth, startY + rowHeight),
			borderColor, 2.0f);

		// Item rows
		for (int i = 0; i < items.Count; i++)
		{
			int y = startY + (i + 1) * rowHeight;
			DrawRect(new Rect2(startX, y, totalWidth, rowHeight), i % 2 == 0 ? rowEven : rowOdd);

			DrawString(_font, new Vector2(startX + 15, y + 26),
				items[i].Name, HorizontalAlignment.Left, -1, fontSize, itemText);
			DrawString(_font, new Vector2(startX + colWidths[0] + 10, y + 26),
				"x" + items[i].Quantity.ToString(), HorizontalAlignment.Left, -1, fontSize, quantityText);
		}

		// Table height
		int tableHeight = (items.Count + 1) * rowHeight;
		if (items.Count == 0)
			tableHeight = rowHeight + 80;

		// Outer border
		DrawRect(new Rect2(startX, startY, totalWidth, tableHeight), borderColor, false, 2.0f);

		// Column separator
		DrawLine(
			new Vector2(startX + colWidths[0], startY),
			new Vector2(startX + colWidths[0], startY + tableHeight),
			borderColor, 1.0f);

		// Empty state
		if (items.Count == 0)
		{
			DrawString(_font,
				new Vector2(startX + totalWidth / 2, startY + rowHeight + 45),
				"No items yet", HorizontalAlignment.Center, -1, fontSize, emptyText);
		}
	}
}
