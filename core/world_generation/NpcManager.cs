using System.Collections.Generic;
using Godot;

public static class NpcManager
{
    public static List<Character> Npcs { get; set; } = new();

    private static bool _initialized = false;
    public static bool IsInitialized => _initialized;

    public static void Initialize()
    {
        if (_initialized)
            return;

        LoadNpcs();
        GenerateNpcRoles();

        _initialized = true;
    }

    public static void GenerateNpcRoles()
    {
        foreach (var npc in Npcs)
        {
            if (npc.Roles.Count > 0)
            {
                npc.Role = npc.Roles[0];
            }
        }
    }

    public static void LoadNpcs()
    {
        Npcs = JsonLoader.LoadFromPath<NpcData>("res://data/characters.json").Npcs;
    }
}
