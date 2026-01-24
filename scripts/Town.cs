using Godot;

public partial class Town : Node2D
{
    private bool npcManagerReady = false;

    public override async void _Ready()
    {
        LlamaManager.StartServer();
        GD.Print("\n\n=== TOWN SCENE _Ready() CALLED ===\n");
        GD.Print("=== TOWN SCENE READY - STARTING INITIALIZATION ===");

        // Disable NPC interactions until initialization is complete
        SetNpcInteractionsEnabled(false);

        GD.Print("=== STARTING NPC INITIALIZATION ===");

        if (WorldManager.DoesSavedRelationshipsExist(SeedManager.Instance.Seed))
        {
            GD.Print("=== LOADING SAVED RELATIONSHIPS ===");
            await NpcManager.Initialize(false);
            WorldManager.LoadSavedRelationships(SeedManager.Instance.Seed);
            WorldManager.PrintRelationships();
        }
        else
        {
            GD.Print("Seed initialized to: " + SeedManager.Instance.Seed);
            await NpcManager.Initialize();
            GD.Print("NPC Manager initialized with " + NpcManager.Npcs.Count + " NPCs.");

            WorldManager.SaveRelationships(SeedManager.Instance.Seed);
            WorldManager.PrintRelationships();
        }

        // Enable NPC interactions after initialization is complete
        npcManagerReady = true;
        SetNpcInteractionsEnabled(true);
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

    public override void _Process(double delta) { }
}
