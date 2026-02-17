extends Area2D

var gem_center: Vector2 = Vector2(250, 450)
var half_size: float = 80.0
var move_speed: float = 120.0
var corners: Array[Vector2] = []
var current_corner: int = 0
var progress: float = 0.0

func _ready() -> void:
	body_entered.connect(_on_body_entered)
	corners = [
		gem_center + Vector2(-half_size, -half_size),
		gem_center + Vector2(half_size, -half_size),
		gem_center + Vector2(half_size, half_size),
		gem_center + Vector2(-half_size, half_size),
	]
	position = corners[0]

func _process(delta: float) -> void:
	var from = corners[current_corner]
	var to = corners[(current_corner + 1) % 4]
	var edge_length = from.distance_to(to)
	progress += move_speed * delta
	if progress >= edge_length:
		progress -= edge_length
		current_corner = (current_corner + 1) % 4
		from = corners[current_corner]
		to = corners[(current_corner + 1) % 4]
	position = from.lerp(to, progress / from.distance_to(to))

func _on_body_entered(body: Node2D) -> void:
	if body.name == "Player":
		print("Monster encountered! Starting combat...")
		get_tree().call_deferred("change_scene_to_file", "res://scenes/combat/combat.tscn")
