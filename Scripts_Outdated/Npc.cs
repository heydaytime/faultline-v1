using Godot;

public partial class Npc : Area2D
{
	[Export]
	public string NpcId { get; set; } = "";

	private bool playerInRange = false;
	private Label interactionLabel;

	public override void _Ready()
	{
		// Connect signals
		BodyEntered += OnBodyEntered;
		BodyExited += OnBodyExited;

		// Create interaction prompt label (optional, for UI feedback)
		interactionLabel = new Label();
		interactionLabel.Text = "[E] Talk";
		interactionLabel.Position = new Vector2(-30, -60);
		interactionLabel.Visible = false;
		AddChild(interactionLabel);

		GD.Print($"NPC '{NpcId}' ready for interaction");
	}

	private void OnBodyEntered(Node2D body)
	{
		if (body is Player)
		{
			playerInRange = true;
			interactionLabel.Visible = true;
			GD.Print($"Player entered range of {NpcId}");
		}
	}

	private void OnBodyExited(Node2D body)
	{
		if (body is Player)
		{
			playerInRange = false;
			interactionLabel.Visible = false;
			GD.Print($"Player exited range of {NpcId}");

			// End dialogue if player walks away
			if (DialogueManager.Instance != null && DialogueManager.Instance.ActiveNpcId == NpcId)
			{
				DialogueManager.Instance.EndDialogue();
			}
		}
	}

	public override void _Process(double delta)
	{
		// Check for interaction input
		if (playerInRange && Input.IsActionJustPressed("ui_accept")) // E key or Enter
		{
			if (DialogueManager.Instance != null)
			{
				if (string.IsNullOrEmpty(DialogueManager.Instance.ActiveNpcId))
				{
					DialogueManager.Instance.StartDialogue(NpcId);
				}
				else if (DialogueManager.Instance.ActiveNpcId == NpcId)
				{
					DialogueManager.Instance.EndDialogue();
				}
			}
			else
			{
				GD.PrintErr("DialogueManager instance not found");
			}
		}
	}
}
