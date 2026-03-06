extends CharacterBody2D

@export var speed: float = 500.0

func _ready():
	if get_tree().has_meta("spawn_position"):
		var spawn_pos = get_tree().get_meta("spawn_position")
		if spawn_pos != Vector2.ZERO:
			position = spawn_pos
		get_tree().remove_meta("spawn_position")
	call_deferred("_setup_camera_limits")

func _setup_camera_limits() -> void:
	var camera := $Camera2D
	var bounds := _get_world_bounds()
	if bounds == Rect2():
		return
	var vp := get_viewport().get_visible_rect().size
	# Only apply each axis limit when the world is larger than the viewport,
	# otherwise conflicting limits clip the map on smaller worlds (e.g. forest).
	if bounds.size.x > vp.x:
		camera.limit_left  = int(bounds.position.x)
		camera.limit_right = int(bounds.end.x)
	if bounds.size.y > vp.y:
		camera.limit_top    = int(bounds.position.y)
		camera.limit_bottom = int(bounds.end.y)

func _get_world_bounds() -> Rect2:
	var boundary := get_parent().find_child("WorldBoundary", true, false)
	if boundary == null:
		boundary = get_parent().find_child("WorldBoundry", true, false)
	if boundary == null:
		return Rect2()
	for child in boundary.get_children():
		if child is CollisionPolygon2D:
			var poly: PackedVector2Array = child.polygon
			if poly.size() == 0:
				continue
			var lo := Vector2(poly[0])
			var hi := Vector2(poly[0])
			for v: Vector2 in poly:
				lo = lo.min(v)
				hi = hi.max(v)
			return Rect2(lo + child.position + boundary.position, hi - lo)
	return Rect2()

func _input(event: InputEvent) -> void:
	if event is InputEventMouseButton and not InventoryManager.IsOpen:
		if event.button_index == MOUSE_BUTTON_WHEEL_UP:
			$Camera2D.zoom = ($Camera2D.zoom + Vector2(0.1, 0.1)).clamp(Vector2(0.5, 0.5), Vector2(3.0, 3.0))
		elif event.button_index == MOUSE_BUTTON_WHEEL_DOWN:
			$Camera2D.zoom = ($Camera2D.zoom - Vector2(0.1, 0.1)).clamp(Vector2(0.5, 0.5), Vector2(3.0, 3.0))

func _physics_process(_delta: float) -> void:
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
