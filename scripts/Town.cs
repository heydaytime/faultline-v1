using Godot;

public partial class Town : Node2D
{
    public override void _Ready()
    {
        GD.Print("Town is ready!");
        //
        // using var file = FileAccess.Open("res://data/characters.json", FileAccess.ModeFlags.Read);
        // var jsonString = file.GetAsText();
        //
        // var db = JsonSerializer.Deserialize<Npcs>(jsonString);
        //
        // foreach (var npc in db.npcs)
        //     GD.Print($"NPC ID: {npc.id}, Display Name: {npc.displayName}");
        //
        // string reply = await Ollama.GenerateNpcBackstory(db);
        // GD.Print(reply);
    }

    public override void _Process(double delta) { }
}
