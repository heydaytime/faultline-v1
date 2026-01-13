using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

public static class WorldManager
{
    private const string SavedRelationshipsPath = "user://generated_relationships_{seed}.json";

    public static void PrintRelationships()
    {
        try
        {
            GD.Print("=== PRINTING RELATIONSHIPS ===");
            foreach (var npc in NpcManager.Npcs)
            {
                GD.Print($"NPC {npc.Id} relationships:");

                foreach (var otherNpc in NpcManager.Npcs)
                {
                    if (npc.Id == otherNpc.Id)
                        continue;

                    var relationship = NpcManager.getRelationship(npc.Id, otherNpc.Id);

                    GD.Print(
                        $"  → {otherNpc.Id}: {relationship.AIGeneratedRelationshipDescription}"
                    );
                }
            }
        }
        catch (Exception e)
        {
            GD.PrintErr($"Failed to print relationships: {e.Message}");
            return;
        }
    }

    private static string ConstructSavedRelationshipsPath(int seed)
    {
        return SavedRelationshipsPath.Replace("{seed}", seed.ToString());
    }

    public static bool DoesSavedRelationshipsExist(int seed)
    {
        return FileAccess.FileExists(ConstructSavedRelationshipsPath(seed));
    }

    public static void SaveRelationships(int seed)
    {
        try
        {
            var allRelationships = NpcManager.GetAllGeneratedRelationships();
            var json = JsonSerializer.Serialize(
                allRelationships,
                new JsonSerializerOptions { WriteIndented = true }
            );

            using var file = FileAccess.Open(
                ConstructSavedRelationshipsPath(seed),
                FileAccess.ModeFlags.Write
            );
            file.StoreString(json);
            GD.Print(
                $"Relationships saved to: {ProjectSettings.GlobalizePath(ConstructSavedRelationshipsPath(seed))}"
            );
        }
        catch (Exception e)
        {
            GD.PrintErr($"Failed to save relationships: {e.Message}");
        }
    }

    public static void LoadSavedRelationships(int seed)
    {
        try
        {
            using var file = FileAccess.Open(
                ConstructSavedRelationshipsPath(seed),
                FileAccess.ModeFlags.Read
            );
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
}
