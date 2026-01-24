using System.Text.Json;

public static class JsonLoader
{
    public static T LoadFromPath<T>(string path)
    {
        using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
        string json = file.GetAsText();
        return JsonSerializer.Deserialize<T>(json)!;
    }
}
