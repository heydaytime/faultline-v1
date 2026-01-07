using Godot;

public static class GenerateWorld
{
    public static readonly int WorldSeed = SeedManager.Instance.Seed;

    public static void Initialize()
    {
        GD.Print("World generation starting...");
        GD.Print($"World seed: {WorldSeed}");
        NpcManager.LoadNpcs();
        GD.Print($"Loaded {NpcManager.Npcs.Count} NPCs.");
        GD.Print("Generating Npc relationships...");
    }
}
