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
	
	private void CreateInventoryUI()
	{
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
		var avatarStyle = new StyleBoxFlat();
		avatarStyle.BgColor = new Color(0.12f, 0.12f, 0.15f);
		avatarStyle.SetBorderWidthAll(2);
		avatarStyle.BorderColor = new Color(0.4f, 0.35f, 0.3f);
		avatarStyle.SetCornerRadiusAll(8);
		avatarPanel.AddThemeStyleboxOverride("panel", avatarStyle);
		mainHBox.AddChild(avatarPanel);

		var avatarVBox = new VBoxContainer();
		avatarVBox.AddThemeConstantOverride("separation", 15);
		avatarPanel.AddChild(avatarVBox);

		// Avatar margin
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
		characterLabel.AddThemeFontSizeOverride("font_size", 18);
		characterLabel.AddThemeColorOverride("font_color", new Color(0.7f, 0.65f, 0.6f));
		characterLabel.HorizontalAlignment = HorizontalAlignment.Center;
		avatarInnerVBox.AddChild(characterLabel);

		// Avatar image with border
		var avatarBorder = new PanelContainer();
		var avatarBorderStyle = new StyleBoxFlat();
		avatarBorderStyle.BgColor = new Color(0.08f, 0.08f, 0.1f);
		avatarBorderStyle.SetBorderWidthAll(3);
		avatarBorderStyle.BorderColor = new Color(0.5f, 0.45f, 0.4f);
		avatarBorderStyle.SetCornerRadiusAll(4);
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
		playerName.AddThemeFontSizeOverride("font_size", 22);
		playerName.AddThemeColorOverride("font_color", new Color(0.9f, 0.85f, 0.8f));
		playerName.HorizontalAlignment = HorizontalAlignment.Center;
		avatarInnerVBox.AddChild(playerName);

		// Right side - Inventory panel
		var inventoryPanel = new PanelContainer();
		var invStyle = new StyleBoxFlat();
		invStyle.BgColor = new Color(0.1f, 0.1f, 0.12f);
		invStyle.SetBorderWidthAll(2);
		invStyle.BorderColor = new Color(0.4f, 0.35f, 0.3f);
		invStyle.SetCornerRadiusAll(8);
		inventoryPanel.AddThemeStyleboxOverride("panel", invStyle);
		inventoryPanel.CustomMinimumSize = new Vector2(500, 400);
		mainHBox.AddChild(inventoryPanel);

		var invVBox = new VBoxContainer();
		invVBox.AddThemeConstantOverride("separation", 10);
		inventoryPanel.AddChild(invVBox);

		// Inventory margin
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
		title.AddThemeFontSizeOverride("font_size", 28);
		title.AddThemeColorOverride("font_color", new Color(0.9f, 0.85f, 0.8f));
		title.HorizontalAlignment = HorizontalAlignment.Center;
		invInnerVBox.AddChild(title);

		// Separator line
		var separator = new HSeparator();
		separator.AddThemeConstantOverride("separation", 10);
		invInnerVBox.AddChild(separator);

		// Item table
		_itemTable = new ItemTable(this);
		_itemTable.CustomMinimumSize = new Vector2(450, 280);
		invInnerVBox.AddChild(_itemTable);

		// Close button
		var closeButton = new Button();
		closeButton.Text = "Close [I]";
		closeButton.CustomMinimumSize = new Vector2(120, 40);
		closeButton.AddThemeFontSizeOverride("font_size", 16);
		closeButton.Pressed += ToggleInventory;
		invInnerVBox.AddChild(closeButton);

		// Center the close button
		closeButton.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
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

	public ItemTable(InventoryManager inventoryManager)
	{
		_inventoryManager = inventoryManager;
	}

	public override void _Draw()
	{
		var items = _inventoryManager.Items;
		int rowHeight = 36;
		int[] colWidths = { 300, 100 };
		int totalWidth = colWidths[0] + colWidths[1];
		int startX = 10;
		int startY = 10;

		// Colors
		var headerBg = new Color(0.18f, 0.16f, 0.14f);
		var headerText = new Color(0.8f, 0.75f, 0.7f);
		var rowEven = new Color(0.13f, 0.12f, 0.11f);
		var rowOdd = new Color(0.1f, 0.09f, 0.08f);
		var itemText = new Color(0.9f, 0.88f, 0.85f);
		var quantityText = new Color(0.7f, 0.8f, 0.7f);
		var borderColor = new Color(0.35f, 0.32f, 0.28f);
		var emptyText = new Color(0.5f, 0.48f, 0.45f);

		// Draw table header
		DrawRect(
			new Rect2(startX, startY, totalWidth, rowHeight),
			headerBg
		);

		DrawString(
			ThemeDB.FallbackFont,
			new Vector2(startX + 15, startY + 24),
			"ITEM",
			HorizontalAlignment.Left,
			-1,
			16,
			headerText
		);

		DrawString(
			ThemeDB.FallbackFont,
			new Vector2(startX + colWidths[0] + 15, startY + 24),
			"QTY",
			HorizontalAlignment.Left,
			-1,
			16,
			headerText
		);

		// Draw header bottom border
		DrawLine(
			new Vector2(startX, startY + rowHeight),
			new Vector2(startX + totalWidth, startY + rowHeight),
			borderColor,
			2.0f
		);

		// Draw table rows
		for (int i = 0; i < items.Count; i++)
		{
			int y = startY + (i + 1) * rowHeight;

			// Alternate row colors
			Color rowColor = (i % 2 == 0) ? rowEven : rowOdd;
			DrawRect(
				new Rect2(startX, y, totalWidth, rowHeight),
				rowColor
			);

			DrawString(
				ThemeDB.FallbackFont,
				new Vector2(startX + 15, y + 24),
				items[i].Name,
				HorizontalAlignment.Left,
				-1,
				16,
				itemText
			);

			DrawString(
				ThemeDB.FallbackFont,
				new Vector2(startX + colWidths[0] + 15, y + 24),
				"x" + items[i].Quantity.ToString(),
				HorizontalAlignment.Left,
				-1,
				16,
				quantityText
			);
		}

		// Calculate table height
		int tableHeight = (items.Count + 1) * rowHeight;
		if (items.Count == 0)
		{
			tableHeight = rowHeight + 80;
		}

		// Draw outer border
		DrawRect(
			new Rect2(startX, startY, totalWidth, tableHeight),
			borderColor,
			false,
			2.0f
		);

		// Draw column separator
		DrawLine(
			new Vector2(startX + colWidths[0], startY),
			new Vector2(startX + colWidths[0], startY + tableHeight),
			borderColor,
			1.0f
		);

		// Draw "Empty" message if no items
		if (items.Count == 0)
		{
			DrawString(
				ThemeDB.FallbackFont,
				new Vector2(startX + totalWidth / 2 - 60, startY + rowHeight + 45),
				"No items yet",
				HorizontalAlignment.Center,
				-1,
				18,
				emptyText
			);
		}
	}
}
