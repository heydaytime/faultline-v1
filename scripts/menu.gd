extends Control

@onready var seed_input: LineEdit = $VBoxContainer/SeedInput
@onready var generate_button: Button = $VBoxContainer/GenerateButton

func _ready() -> void:
	generate_button.pressed.connect(_on_generate_button_pressed)

func _on_generate_button_pressed() -> void:
	var seed_value = seed_input.text.strip_edges()

	if(seed_value.is_empty() || !seed_value.is_valid_int()):
		return
	
	SeedManager.Initialize(int(seed_value))
	print("Generate button pressed with seed: %s" % SeedManager.Seed)
	get_tree().change_scene_to_file("res://scenes/town/town.tscn")
