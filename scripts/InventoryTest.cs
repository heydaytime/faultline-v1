using Godot;

public partial class InventoryTest : Node
{
	public override void _Ready()
	{
		// Create and add inventory manager to the scene
		var inventoryManager = new InventoryManager();
		GetTree().Root.AddChild(inventoryManager);
		
		// Add some test items
		inventoryManager.AddItem("Health Potion", 5);
		inventoryManager.AddItem("Mana Potion", 3);
		inventoryManager.AddItem("Iron Sword", 1);
		inventoryManager.AddItem("Gold Coins", 42);
	}
}
