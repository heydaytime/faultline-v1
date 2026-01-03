using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

public partial class Town : Node2D
{
    private const string SavedRelationshipsPath = "user://generated_relationships.json";

    public override async void _Ready()
    {
        SeedManager.Initialize(10);
        GD.Print("Seed initialized to: " + SeedManager.Seed);
        NpcManager.Initialize();
        GD.Print("NPC Manager initialized with " + NpcManager.Npcs.Count + " NPCs.");

        // Check if saved relationships exist
        if (FileAccess.FileExists(SavedRelationshipsPath))
        {
            GD.Print("=== LOADING SAVED RELATIONSHIPS ===");
            LoadSavedRelationships();
            PrintRelationships();
            return;
        }

        GD.Print("=== STARTING AI RELATIONSHIP GENERATION ===");

        var tasks = new List<System.Threading.Tasks.Task>();

        foreach (var npc in NpcManager.Npcs)
        {
            foreach (var otherNpc in NpcManager.Npcs)
            {
                if (npc.Id == otherNpc.Id)
                    continue;

                var relationship = NpcManager.getRelationship(npc.Id, otherNpc.Id);

                string prompt =
                    $@"You are a text processor for a game.

STRICT TASK:
You will be given a relationship description.
Your ONLY job is to replace text inside parentheses () with a believable detail.

ABSOLUTE RULES:
- Do NOT change names
- Do NOT change who feels what toward whom
- Do NOT add or remove sentences
- Do NOT reword anything outside parentheses
- Do NOT add labels, prefixes, or quotes
- Do NOT explain anything
- Output ONLY the final sentence(s)

INPUT (DO NOT MODIFY EXCEPT PARENTHESES):
{relationship.RelationshipSummary}

OUTPUT:";

                var payload = new CanonPayload
                {
                    Model = "llama3.2:3b",
                    Prompt = prompt,
                    Stream = false,
                };

                // Create task and store it
                var task = GenerateRelationshipTextAsync(payload, relationship);
                tasks.Add(task);
            }
        }

        // 🔴 WAIT HERE until ALL Ollama calls are done
        await System.Threading.Tasks.Task.WhenAll(tasks);

        GD.Print("=== ALL AI RELATIONSHIPS GENERATED ===");

        // Save the generated relationships
        SaveRelationships();

        // ✅ Now safely print everything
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
            var json = JsonSerializer.Serialize(allRelationships, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            using var file = FileAccess.Open(SavedRelationshipsPath, FileAccess.ModeFlags.Write);
            file.StoreString(json);
            GD.Print($"Relationships saved to: {ProjectSettings.GlobalizePath(SavedRelationshipsPath)}");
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

    private async System.Threading.Tasks.Task GenerateRelationshipTextAsync(
        CanonPayload payload,
        Relationship relationship
    )
    {
        try
        {
            string response = await Ollama.PostAsync(
                "http://localhost:11434/api/generate",
                payload
            );

            var obj = JsonSerializer.Deserialize<OllamaResponse>(response);

            if (obj != null && !string.IsNullOrWhiteSpace(obj.Response))
            {
                relationship.AIGeneratedRelationshipDescription = obj.Response.Trim();
            }
        }
        catch (Exception e)
        {
            GD.PrintErr($"Ollama error: {e.Message}");
            relationship.AIGeneratedRelationshipDescription = "[AI generation failed]";
        }
    }

    public override void _Process(double delta) { }
}
