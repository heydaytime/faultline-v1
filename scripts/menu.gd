extends Control

@onready var play_button: Button = $VBoxContainer/GenerateButton

func _ready() -> void:
	play_button.pressed.connect(_on_play_button_pressed)

func _on_play_button_pressed() -> void:
	print("=== MENU: Play button pressed ===")
	print("=== MENU: Changing to town scene ===")
	get_tree().change_scene_to_file("res://scenes/town/town.tscn")
