extends Area2D

var gem_center: Vector2 = Vector2(250, 450)
var half_size: float = 80.0
var move_speed: float = 120.0
var corners: Array[Vector2] = []
var current_corner: int = 0
var progress: float = 0.0
var transitioning: bool = false
var time: float = 0.0

var sprite: Sprite2D
var particles: GPUParticles2D

# Bobbing
const BOB_AMPLITUDE: float = 6.0
const BOB_SPEED: float = 3.0

# Breathing scale
const BREATH_AMOUNT: float = 0.015
const BREATH_SPEED: float = 2.5
var base_scale: Vector2

func _ready() -> void:
	# If monster was already defeated, remove it without spawning
	if get_tree().has_meta("monster_defeated") and get_tree().get_meta("monster_defeated"):
		get_tree().remove_meta("monster_defeated")
		queue_free()
		return

	body_entered.connect(_on_body_entered)
	corners = [
		gem_center + Vector2(-half_size, -half_size),
		gem_center + Vector2(half_size, -half_size),
		gem_center + Vector2(half_size, half_size),
		gem_center + Vector2(-half_size, half_size),
	]
	position = corners[0]

	# Get the sprite child
	sprite = $Sprite2D
	base_scale = sprite.scale

	# Particle trail
	particles = GPUParticles2D.new()
	particles.amount = 12
	particles.lifetime = 0.8
	particles.preprocess = 0.2

	var mat = ParticleProcessMaterial.new()
	mat.direction = Vector3(0, -1, 0)
	mat.spread = 30.0
	mat.initial_velocity_min = 10.0
	mat.initial_velocity_max = 25.0
	mat.gravity = Vector3(0, 0, 0)
	mat.scale_min = 2.0
	mat.scale_max = 5.0
	mat.color = Color(0.4, 0.2, 0.6, 0.6)

	# Fade out over lifetime
	var color_ramp = GradientTexture1D.new()
	var gradient = Gradient.new()
	gradient.set_color(0, Color(0.5, 0.2, 0.7, 0.7))
	gradient.set_color(1, Color(0.3, 0.1, 0.5, 0.0))
	color_ramp.gradient = gradient
	mat.color_ramp = color_ramp

	particles.process_material = mat
	particles.position = Vector2(0, 10)
	add_child(particles)

func _process(delta: float) -> void:
	time += delta

	# Square patrol movement
	var from = corners[current_corner]
	var to = corners[(current_corner + 1) % 4]
	var edge_length = from.distance_to(to)
	progress += move_speed * delta
	if progress >= edge_length:
		progress -= edge_length
		current_corner = (current_corner + 1) % 4
		from = corners[current_corner]
		to = corners[(current_corner + 1) % 4]
	var base_pos = from.lerp(to, progress / from.distance_to(to))

	# Bobbing
	var bob_offset = sin(time * BOB_SPEED) * BOB_AMPLITUDE
	position = base_pos + Vector2(0, bob_offset)

	# Flip sprite based on movement direction
	var dir = to - from
	if dir.x > 0.1:
		sprite.flip_h = false
	elif dir.x < -0.1:
		sprite.flip_h = true

	# Breathing scale pulse
	var breath = sin(time * BREATH_SPEED) * BREATH_AMOUNT
	sprite.scale = base_scale * (1.0 + breath)

func _on_body_entered(body: Node2D) -> void:
	if body.name == "Player" and not transitioning:
		transitioning = true
		set_process(false)
		particles.emitting = false
		# Save player position so we can return them here after combat
		get_tree().set_meta("pre_combat_position", body.position)
		print("Monster encountered! Starting combat...")
		# Flash white then fade to black
		var overlay = ColorRect.new()
		overlay.z_index = 100
		overlay.position = Vector2(-2000, -2000)
		overlay.size = Vector2(6000, 6000)
		overlay.color = Color(1, 1, 1, 0)
		get_tree().current_scene.add_child(overlay)
		var tween = create_tween()
		tween.tween_property(overlay, "color:a", 0.8, 0.15)
		tween.tween_property(overlay, "color", Color(0, 0, 0, 0.8), 0.2)
		tween.tween_property(overlay, "color:a", 1.0, 0.3)
		tween.tween_callback(func():
			get_tree().change_scene_to_file("res://scenes/combat/combat.tscn")
		)
