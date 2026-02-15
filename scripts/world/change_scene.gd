extends Area2D

# 1. We export a variable so you can select the scene in the Editor sidebar
# instead of hard-coding it in the script.
@export_file("*.tscn") var target_scene_path: String
@export var spawn_position: Vector2 = Vector2.ZERO


func _on_body_entered(body):
	# 2. Safety Check: We check if the body that entered is actually the Player.
	# We assume your player node is named "Player".
	if body.name == "Player":
		print("Player entered the portal!")
		change_level()


func change_level():
	# 3. Store spawn position if set, then swap scenes.
	if spawn_position != Vector2.ZERO:
		get_tree().set_meta("spawn_position", spawn_position)
	get_tree().call_deferred("change_scene_to_file", target_scene_path)
