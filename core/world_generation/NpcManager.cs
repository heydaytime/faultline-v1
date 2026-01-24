using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;

public static class NpcManager
{
    public static List<Character> Npcs { get; set; } = new();
    private static Dictionary<(string, string), Relationship> relationships = new();
    private static List<Relationship> allNpcRelationships = new();

    private static bool _initialized = false;
    public static bool IsInitialized => _initialized;

    public static async Task Initialize(bool generateRelationships = true)
    {
        if (_initialized)
            return;

        LoadNpcs();
        LoadNpcRelationships();
        GenerateNpcRoles();

        if (generateRelationships)
            await GenerateNpcRelationships();

        _initialized = true;
    }

    public static void setRelationships(string from, string to, Relationship relationship)
    {
        relationship.fromNpc = from;
        relationship.toNpc = to;

        relationships[(from, to)] = relationship;
    }

    public static Relationship getRelationship(string from, string to)
    {
        if (relationships.TryGetValue((from, to), out var relationship))
        {
            return relationship;
        }
        return new Relationship();
    }

    public static async Task GenerateNpcRelationships()
    {
        var tasks = new List<Task>();

        foreach (var npc in Npcs)
        {
            foreach (var otherNpc in Npcs)
            {
                if (npc.Id != otherNpc.Id)
                {
                    var relationship = allNpcRelationships[
                        (SeedManager.Instance.NextSeed()) % allNpcRelationships.Count
                    ]
                        .Clone();

                    setRelationships(npc.Id, otherNpc.Id, relationship);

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

                    var task = GenerateRelationshipTextAsync(payload, relationship);
                    tasks.Add(task);
                }
            }
        }

        GD.Print("=== STARTING AI RELATIONSHIP GENERATION ===");
        await Task.WhenAll(tasks);
        GD.Print("=== ALL AI RELATIONSHIPS GENERATED ===");
    }

    private static async Task GenerateRelationshipTextAsync(
        CanonPayload payload,
        Relationship relationship
    )
    {
        try
        {
            var llamaRequest = new
            {
                model = payload.Model,
                prompt = payload.Prompt,
                max_tokens = 128,
                temperature = payload.Options.Temperature,
                top_p = payload.Options.TopP,
                seed = payload.Options.Seed,
                stream = false,
            };

            string response = await LlamaServer.PostCompletionAsync(
                new LlamaServerUrl { Endpoint = LlamaServerUrl.LlamaServerEndpoint.Completions },
                llamaRequest
            );

            var obj = JsonSerializer.Deserialize<LlamaCompletionResponse>(response);

            string? text = obj?.Choices?.FirstOrDefault()?.Text?.Trim();

            if (!string.IsNullOrWhiteSpace(text))
            {
                relationship.AIGeneratedRelationshipDescription = text;
            }
        }
        catch (Exception e)
        {
            GD.PrintErr($"llama-server error: {e.Message}");
            relationship.AIGeneratedRelationshipDescription = "[AI generation failed]";
        }
    }

    public static void GenerateNpcRoles()
    {
        foreach (var npc in Npcs)
        {
            if (npc.Roles.Count > 0)
            {
                npc.Role = npc.Roles[(SeedManager.Instance.NextSeed()) % npc.Roles.Count];
            }
        }
    }

    public static void LoadNpcs()
    {
        Npcs = JsonLoader.LoadFromPath<NpcData>("res://data/characters.json").Npcs;
    }

    public static void LoadNpcRelationships()
    {
        allNpcRelationships = JsonLoader
            .LoadFromPath<NpcRelationships>("res://data/relationships.json")
            .Relationships;
    }

    public static List<Relationship> GetAllGeneratedRelationships()
    {
        var allRelationships = new List<Relationship>();
        foreach (var kvp in relationships)
        {
            allRelationships.Add(kvp.Value);
        }
        return allRelationships;
    }

    public static void LoadGeneratedRelationships(List<Relationship> generatedRelationships)
    {
        relationships.Clear();
        foreach (var relationship in generatedRelationships)
        {
            relationships[(relationship.fromNpc, relationship.toNpc)] = relationship;
        }
    }
}
