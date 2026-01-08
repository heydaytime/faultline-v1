using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

public partial class Town : Node2D
{
    private const string SavedRelationshipsPath = "user://generated_relationships.json";

    public override async void _Ready()
    {

        // THIS scene does not check the seed at all right now
        // It just uses whatever is in the saved relationships file if it exists
        // TODO we need to change this logic to account for when the seed changes and we need new relationships
        // It does save time rn cuz we dont care about seeds but later we will
        if (FileAccess.FileExists(SavedRelationshipsPath))
        {
            GD.Print("=== LOADING SAVED RELATIONSHIPS ===");
            NpcManager.Initialize(false).Wait();
            LoadSavedRelationships();
            PrintRelationships();
            return;
        }

        GD.Print("Seed initialized to: " + SeedManager.Instance.Seed);
        await NpcManager.Initialize();
        GD.Print("NPC Manager initialized with " + NpcManager.Npcs.Count + " NPCs.");

        SaveRelationships();
        PrintRelationships();
    }

    private void PrintRelationships()
    {
        foreach (var npc in NpcManager.Npcs)
        {
            GD.Print($"NPC {npc.Id} relationships:");

            foreach (var otherNpc in NpcManager.Npcs)
            {
                if (npc.Id == otherNpc.Id)
                    continue;

                var relationship = NpcManager.getRelationship(npc.Id, otherNpc.Id);

                GD.Print($"  → {otherNpc.Id}: {relationship.AIGeneratedRelationshipDescription}");
            }
        }
    }

    private void SaveRelationships()
    {
        try
        {
            var allRelationships = NpcManager.GetAllGeneratedRelationships();
            var json = JsonSerializer.Serialize(
                allRelationships,
                new JsonSerializerOptions { WriteIndented = true }
            );

            using var file = FileAccess.Open(SavedRelationshipsPath, FileAccess.ModeFlags.Write);
            file.StoreString(json);
            GD.Print(
                $"Relationships saved to: {ProjectSettings.GlobalizePath(SavedRelationshipsPath)}"
            );
        }
        catch (Exception e)
        {
            GD.PrintErr($"Failed to save relationships: {e.Message}");
        }
    }

    private void LoadSavedRelationships()
    {
        try
        {
            using var file = FileAccess.Open(SavedRelationshipsPath, FileAccess.ModeFlags.Read);
            string json = file.GetAsText();
            var relationships = JsonSerializer.Deserialize<List<Relationship>>(json);

            if (relationships != null)
            {
                NpcManager.LoadGeneratedRelationships(relationships);
                GD.Print($"Loaded {relationships.Count} relationships from file.");
            }
        }
        catch (Exception e)
        {
            GD.PrintErr($"Failed to load relationships: {e.Message}");
        }
    }

    public override void _Process(double delta) { }
}
