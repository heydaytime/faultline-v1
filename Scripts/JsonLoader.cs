using System.Text.Json;
using Godot;

public static class JsonLoader
{
    public static T LoadFromPath<T>(string path)
    {
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        string json = file.GetAsText();
        return JsonSerializer.Deserialize<T>(json)!;
    }
}
