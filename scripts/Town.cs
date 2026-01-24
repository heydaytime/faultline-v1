using Godot;

public partial class Town : Node2D
{
    public override async void _Ready()
    {
        LlamaManager.StartServer();

        if (WorldManager.DoesSavedRelationshipsExist(SeedManager.Instance.Seed))
        {
            GD.Print("=== LOADING SAVED RELATIONSHIPS ===");
            NpcManager.Initialize(false).Wait();
            WorldManager.LoadSavedRelationships(SeedManager.Instance.Seed);
            WorldManager.PrintRelationships();
            return;
        }

        GD.Print("Seed initialized to: " + SeedManager.Instance.Seed);
        await NpcManager.Initialize();
        GD.Print("NPC Manager initialized with " + NpcManager.Npcs.Count + " NPCs.");

        WorldManager.SaveRelationships(SeedManager.Instance.Seed);
        WorldManager.PrintRelationships();
    }

    public override void _Process(double delta) { }
}
