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
        _initialized = true;
    }

    public static void LoadNpcs()
    {
        Npcs = JsonLoader.LoadFromPath<NpcData>("res://data/characters.json").Npcs;
    }
}
