extends CharacterBody2D

@export var speed: float = 500.0

func _ready():
	if get_tree().has_meta("spawn_position"):
		var spawn_pos = get_tree().get_meta("spawn_position")
		if spawn_pos != Vector2.ZERO:
			position = spawn_pos
		get_tree().remove_meta("spawn_position")

func _physics_process(delta: float) -> void:
	if InventoryManager.IsOpen:
		velocity = Vector2.ZERO
		move_and_slide()
		return

	# Get input direction
	var direction := Input.get_vector("ui_left", "ui_right", "ui_up", "ui_down")
	
	if direction != Vector2.ZERO:
		velocity.x = direction.x * speed
		velocity.y = direction.y * speed
	else:
		velocity.x = move_toward(velocity.x, 0, speed)
		velocity.y = move_toward(velocity.y, 0, speed)
	
	move_and_slide()
