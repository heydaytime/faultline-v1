extends Area2D

@export_file("*.tscn") var target_scene_path: String
@export var spawn_position: Vector2 = Vector2.ZERO
@export var show_glow: bool = true
@export var glow_offset: Vector2 = Vector2.ZERO
@export_enum("auto", "left", "right", "top", "bottom") var glow_edge: String = "auto"

const GLOW_COLOR := Color(0.45, 0.4, 0.75, 0.28)
const GLOW_DEPTH := 110.0

func _ready() -> void:
	if not body_entered.is_connected(_on_body_entered):
		body_entered.connect(_on_body_entered)
	if show_glow:
		call_deferred("_create_edge_glow")

func _create_edge_glow() -> void:
	var vp := get_viewport().get_visible_rect().size

	# Compute the true world-space center and size of the collision shape,
	# including any local offset the CollisionShape2D has within the Area2D.
	var center := global_position + glow_offset
	var sz     := Vector2(40.0, 120.0)

	for child in get_children():
		if child is CollisionShape2D:
			var cs := child as CollisionShape2D
			center = global_position + cs.position + glow_offset
			if cs.shape is RectangleShape2D:
				sz = (cs.shape as RectangleShape2D).size
			elif cs.shape is CircleShape2D:
				var r: float = (cs.shape as CircleShape2D).radius
				sz = Vector2(r * 2.0, r * 2.0)
			break
		if child is CollisionPolygon2D:
			var cp      := child as CollisionPolygon2D
			var col_poly := cp.polygon
			if col_poly.size() > 0:
				var lo := Vector2(col_poly[0])
				var hi := Vector2(col_poly[0])
				for v: Vector2 in col_poly:
					lo = lo.min(v)
					hi = hi.max(v)
				sz     = hi - lo
				center = global_position + cp.position + (lo + hi) * 0.5 + glow_offset
			break

	var edge: String
	if glow_edge != "auto":
		edge = glow_edge
	else:
		var dists := [
			["right",  vp.x - center.x],
			["left",   center.x],
			["bottom", vp.y - center.y],
			["top",    center.y],
		]
		dists.sort_custom(func(a, b): return a[1] < b[1])
		edge = dists[0][0]

	var c_on  := GLOW_COLOR
	var c_off := Color(GLOW_COLOR.r, GLOW_COLOR.g, GLOW_COLOR.b, 0.0)
	var hd    := GLOW_DEPTH * 0.5
	var hw    := sz.x * 0.5
	var hh    := sz.y * 0.5

	var poly := Polygon2D.new()
	poly.z_index = 1

	match edge:
		"right":
			poly.position = Vector2(center.x - hd, center.y)
			poly.polygon = PackedVector2Array([
				Vector2(-hd, -hh), Vector2(hd, -hh),
				Vector2(hd,  hh),  Vector2(-hd,  hh)])
			poly.vertex_colors = PackedColorArray([c_off, c_on, c_on, c_off])
		"left":
			poly.position = Vector2(center.x + hd, center.y)
			poly.polygon = PackedVector2Array([
				Vector2(-hd, -hh), Vector2(hd, -hh),
				Vector2(hd,  hh),  Vector2(-hd,  hh)])
			poly.vertex_colors = PackedColorArray([c_on, c_off, c_off, c_on])
		"bottom":
			poly.position = Vector2(center.x, center.y - hd)
			poly.polygon = PackedVector2Array([
				Vector2(-hw, -hd), Vector2(hw, -hd),
				Vector2(hw,   hd), Vector2(-hw,  hd)])
			poly.vertex_colors = PackedColorArray([c_off, c_off, c_on, c_on])
		"top":
			poly.position = Vector2(center.x, center.y + hd)
			poly.polygon = PackedVector2Array([
				Vector2(-hw, -hd), Vector2(hw, -hd),
				Vector2(hw,   hd), Vector2(-hw,  hd)])
			poly.vertex_colors = PackedColorArray([c_on, c_on, c_off, c_off])

	get_parent().call_deferred("add_child", poly)

func _on_body_entered(body: Node2D) -> void:
	if body.name == "Player":
		if spawn_position != Vector2.ZERO:
			get_tree().set_meta("spawn_position", spawn_position)
		get_tree().call_deferred("change_scene_to_file", target_scene_path)
