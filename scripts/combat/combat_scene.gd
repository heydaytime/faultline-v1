extends Node2D

var combat_manager: Node
var custom_font: Font

# Sprites (needed for animations)
var player_sprite: Sprite2D
var monster_sprite: Sprite2D
var original_camera_pos: Vector2

# HP bars (main + ghost)
var player_hp_bar: ColorRect
var player_hp_ghost: ColorRect
var player_hp_bg: ColorRect
var monster_hp_bar: ColorRect
var monster_hp_ghost: ColorRect
var monster_hp_bg: ColorRect

# Charge bars (main + ghost)
var player_charge_fill: ColorRect
var player_charge_ghost: ColorRect
var player_charge_bg: ColorRect
var monster_charge_fill: ColorRect
var monster_charge_ghost: ColorRect
var monster_charge_bg: ColorRect

# Labels
var player_hp_label: Label
var monster_hp_label: Label
var player_charge_label: Label
var monster_charge_label: Label
var player_buff_label: Label
var turn_label: Label

# Combat log
var log_container: VBoxContainer
var log_scroll: ScrollContainer

# Buttons
var move_buttons: Array[Button] = []

# Move description label
var move_desc_label: Label

# Fade overlay
var fade_overlay: ColorRect

# Camera for screen shake
var camera: Camera2D

const SCREEN_W: float = 1600.0
const SCREEN_H: float = 900.0
const BAR_WIDTH: float = 260.0
const BAR_HEIGHT: float = 24.0
const CHARGE_BAR_WIDTH: float = 200.0
const CHARGE_BAR_HEIGHT: float = 18.0
const GHOST_DELAY: float = 0.3
const GHOST_DURATION: float = 0.5
const BAR_TWEEN_DURATION: float = 0.4

func _ready() -> void:
	custom_font = load("res://data/fonts/PressStart2P-Regular.ttf")
	combat_manager = Engine.get_singleton("CombatManager") if Engine.has_singleton("CombatManager") else get_node("/root/CombatManager")
	combat_manager.StartCombat()

	_build_ui()
	_connect_signals()
	_update_all_ui_instant()

	# Fade in from black
	fade_overlay.color = Color(0, 0, 0, 1)
	fade_overlay.visible = true
	var tween = create_tween()
	tween.tween_property(fade_overlay, "color:a", 0.0, 0.6).set_ease(Tween.EASE_OUT)
	tween.tween_callback(func(): fade_overlay.visible = false)

# ===========================================
# UI BUILDING
# ===========================================
func _build_ui() -> void:
	# Camera for screen shake
	camera = Camera2D.new()
	camera.position = Vector2(SCREEN_W / 2, SCREEN_H / 2)
	original_camera_pos = camera.position
	add_child(camera)

	# Background
	var bg = Sprite2D.new()
	bg.texture = load("res://data/world/forest-fight.png")
	bg.position = Vector2(SCREEN_W / 2, SCREEN_H / 2)
	bg.z_index = -10
	var tex_size = bg.texture.get_size()
	bg.scale = Vector2(SCREEN_W / tex_size.x, SCREEN_H / tex_size.y)
	add_child(bg)

	# --- Monster display (top center) ---
	monster_sprite = Sprite2D.new()
	monster_sprite.texture = load("res://data/monster.png")
	monster_sprite.position = Vector2(800, 260)
	monster_sprite.scale = Vector2(0.5, 0.5)
	monster_sprite.flip_h = true
	add_child(monster_sprite)

	# Monster stat panel
	var monster_panel = _create_panel(Vector2(640, 310), Vector2(320, 120))
	add_child(monster_panel)

	var monster_name_label = _create_label(Vector2(670, 318), "Monster", 14, Color(1, 0.3, 0.3))

	# Monster HP bar
	monster_hp_bg = _create_bar(Vector2(670, 348), Vector2(BAR_WIDTH, BAR_HEIGHT), Color(0.15, 0.05, 0.05))
	monster_hp_ghost = _create_bar(Vector2(670, 348), Vector2(BAR_WIDTH, BAR_HEIGHT), Color(0.9, 0.5, 0.5, 0.7))
	monster_hp_bar = _create_bar(Vector2(670, 348), Vector2(BAR_WIDTH, BAR_HEIGHT), Color(0.9, 0.2, 0.2))
	monster_hp_label = _create_label(Vector2(670, 348), "", 10, Color.WHITE)
	monster_hp_label.size = Vector2(BAR_WIDTH, BAR_HEIGHT)
	monster_hp_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	monster_hp_label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER

	# Monster Charge bar
	monster_charge_bg = _create_battery_bg(Vector2(690, 382))
	monster_charge_ghost = _create_battery_ghost(Vector2(690, 382))
	monster_charge_fill = _create_battery_fill(Vector2(690, 382))
	monster_charge_label = _create_label(Vector2(690, 382), "", 9, Color.WHITE)
	monster_charge_label.size = Vector2(CHARGE_BAR_WIDTH, CHARGE_BAR_HEIGHT)
	monster_charge_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	monster_charge_label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER

	# --- Player display (bottom left) ---
	player_sprite = Sprite2D.new()
	player_sprite.texture = load("res://data/player.png")
	player_sprite.position = Vector2(250, 550)
	player_sprite.scale = Vector2(3.5, 3.5)
	add_child(player_sprite)

	# Player stat panel
	var player_panel = _create_panel(Vector2(70, 690), Vector2(330, 140))
	add_child(player_panel)

	var player_name_label = _create_label(Vector2(100, 698), "Player", 14, Color(0.3, 0.9, 0.4))

	# Player HP bar
	player_hp_bg = _create_bar(Vector2(100, 728), Vector2(BAR_WIDTH, BAR_HEIGHT), Color(0.05, 0.1, 0.05))
	player_hp_ghost = _create_bar(Vector2(100, 728), Vector2(BAR_WIDTH, BAR_HEIGHT), Color(0.5, 0.9, 0.5, 0.7))
	player_hp_bar = _create_bar(Vector2(100, 728), Vector2(BAR_WIDTH, BAR_HEIGHT), Color(0.2, 0.8, 0.3))
	player_hp_label = _create_label(Vector2(100, 728), "", 10, Color.WHITE)
	player_hp_label.size = Vector2(BAR_WIDTH, BAR_HEIGHT)
	player_hp_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	player_hp_label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER

	# Player Charge bar
	player_charge_bg = _create_battery_bg(Vector2(120, 762))
	player_charge_ghost = _create_battery_ghost(Vector2(120, 762))
	player_charge_fill = _create_battery_fill(Vector2(120, 762))
	player_charge_label = _create_label(Vector2(120, 762), "", 9, Color.WHITE)
	player_charge_label.size = Vector2(CHARGE_BAR_WIDTH, CHARGE_BAR_HEIGHT)
	player_charge_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	player_charge_label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER

	# Player buff indicator
	player_buff_label = _create_label(Vector2(100, 795), "", 10, Color(1.0, 0.85, 0.3))

	# --- Turn indicator (upper right) ---
	var turn_panel = _create_panel(Vector2(SCREEN_W - 340, 10), Vector2(320, 50))
	add_child(turn_panel)
	turn_label = _create_label(Vector2(SCREEN_W - 320, 22), "Your Turn", 16, Color(1, 1, 0.7))

	# --- Combat log (center, scrolling) ---
	var log_panel = _create_panel(Vector2(420, 460), Vector2(680, 120))
	add_child(log_panel)

	log_scroll = ScrollContainer.new()
	log_scroll.position = Vector2(435, 468)
	log_scroll.size = Vector2(650, 105)
	log_scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	add_child(log_scroll)

	log_container = VBoxContainer.new()
	log_container.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	log_container.add_theme_constant_override("separation", 4)
	log_scroll.add_child(log_container)

	_add_log_message("A wild Monster appears!", Color(0.9, 0.9, 0.8))

	# --- Move selection panel (bottom right, styled JRPG frame) ---
	var panel_x = SCREEN_W - 430
	var panel_y = SCREEN_H - 390
	var move_panel = _create_panel(Vector2(panel_x, panel_y), Vector2(400, 370))
	add_child(move_panel)

	var moves_title = _create_label(Vector2(panel_x + 145, panel_y + 12), "MOVES", 12, Color(0.7, 0.65, 0.8))

	var btn_x = panel_x + 30
	var btn_start_y = panel_y + 42
	var move_names = ["Slash (0 Charge)", "Lumos (15 Charge)", "Pyros (20 Charge)", "Osmos (10 Charge)"]
	var move_colors = [Color(0.8, 0.8, 0.8), Color(1.0, 0.95, 0.5), Color(1.0, 0.4, 0.2), Color(0.4, 0.7, 1.0)]
	var move_descriptions = [
		"Physical attack dealing 30 damage.",
		"Buff your attack 1.5x for 3 turns.",
		"Fire attack dealing 45 damage.",
		"Steal 25 Charge, deal 15 damage.",
		"50% chance to flee combat."
	]
	for i in range(4):
		var btn = Button.new()
		btn.text = move_names[i]
		btn.position = Vector2(btn_x, btn_start_y + i * 44)
		btn.size = Vector2(340, 40)
		btn.add_theme_font_size_override("font_size", 11)
		_style_move_button(btn, move_colors[i])
		btn.pressed.connect(_on_move_pressed.bind(i))
		btn.mouse_entered.connect(_on_move_hovered.bind(move_descriptions[i]))
		btn.mouse_exited.connect(_on_move_unhovered)
		add_child(btn)
		move_buttons.append(btn)

	# Escape button
	var escape_btn = Button.new()
	escape_btn.text = "Escape (50%)"
	escape_btn.position = Vector2(btn_x, btn_start_y + 4 * 44)
	escape_btn.size = Vector2(340, 40)
	escape_btn.add_theme_font_size_override("font_size", 11)
	_style_move_button(escape_btn, Color(0.9, 0.5, 0.5))
	var esc_normal = StyleBoxFlat.new()
	esc_normal.bg_color = Color(0.22, 0.13, 0.13, 0.9)
	esc_normal.border_color = Color(0.9, 0.5, 0.5)
	esc_normal.set_border_width_all(2)
	esc_normal.set_corner_radius_all(6)
	escape_btn.add_theme_stylebox_override("normal", esc_normal)
	var esc_hover = StyleBoxFlat.new()
	esc_hover.bg_color = Color(0.32, 0.18, 0.18, 0.9)
	esc_hover.border_color = Color(0.9, 0.5, 0.5)
	esc_hover.set_border_width_all(2)
	esc_hover.set_corner_radius_all(6)
	escape_btn.add_theme_stylebox_override("hover", esc_hover)
	escape_btn.pressed.connect(_on_escape_pressed)
	escape_btn.mouse_entered.connect(_on_move_hovered.bind(move_descriptions[4]))
	escape_btn.mouse_exited.connect(_on_move_unhovered)
	add_child(escape_btn)
	move_buttons.append(escape_btn)

	# Move description area
	var desc_sep = ColorRect.new()
	desc_sep.color = Color(0.45, 0.4, 0.65, 0.5)
	desc_sep.position = Vector2(panel_x + 20, btn_start_y + 5 * 44 + 8)
	desc_sep.size = Vector2(360, 1)
	add_child(desc_sep)

	move_desc_label = _create_label(
		Vector2(panel_x + 20, btn_start_y + 5 * 44 + 16),
		"Hover a move to see its description.",
		9, Color(0.5, 0.47, 0.65)
	)
	move_desc_label.size = Vector2(360, 60)
	move_desc_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART

	# Fade overlay (on top of everything)
	fade_overlay = ColorRect.new()
	fade_overlay.position = Vector2.ZERO
	fade_overlay.size = Vector2(SCREEN_W, SCREEN_H)
	fade_overlay.color = Color(0, 0, 0, 0)
	fade_overlay.z_index = 100
	fade_overlay.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(fade_overlay)

# ===========================================
# STYLED PANEL (JRPG window frame)
# ===========================================
func _create_panel(pos: Vector2, panel_size: Vector2) -> PanelContainer:
	var panel = PanelContainer.new()
	panel.position = pos
	panel.size = panel_size
	var style = StyleBoxFlat.new()
	style.bg_color = Color(0.05, 0.04, 0.1, 0.85)
	style.border_color = Color(0.45, 0.4, 0.65)
	style.set_border_width_all(3)
	style.set_corner_radius_all(10)
	style.shadow_color = Color(0, 0, 0, 0.5)
	style.shadow_size = 6
	style.shadow_offset = Vector2(2, 2)
	# Inner border highlight
	style.set_expand_margin_all(1)
	panel.add_theme_stylebox_override("panel", style)
	return panel

# ===========================================
# HELPERS
# ===========================================
func _style_move_button(btn: Button, color: Color) -> void:
	btn.add_theme_font_override("font", custom_font)
	var style_normal = StyleBoxFlat.new()
	style_normal.bg_color = Color(0.1, 0.08, 0.18, 0.9)
	style_normal.border_color = color
	style_normal.set_border_width_all(2)
	style_normal.set_corner_radius_all(8)
	btn.add_theme_stylebox_override("normal", style_normal)

	var style_hover = StyleBoxFlat.new()
	style_hover.bg_color = Color(0.2, 0.16, 0.3, 0.95)
	style_hover.border_color = color
	style_hover.set_border_width_all(3)
	style_hover.set_corner_radius_all(8)
	btn.add_theme_stylebox_override("hover", style_hover)

	var style_pressed = StyleBoxFlat.new()
	style_pressed.bg_color = Color(0.28, 0.22, 0.38, 0.95)
	style_pressed.border_color = color
	style_pressed.set_border_width_all(3)
	style_pressed.set_corner_radius_all(8)
	btn.add_theme_stylebox_override("pressed", style_pressed)

	var style_disabled = StyleBoxFlat.new()
	style_disabled.bg_color = Color(0.06, 0.06, 0.08, 0.7)
	style_disabled.border_color = Color(0.25, 0.25, 0.25)
	style_disabled.set_border_width_all(1)
	style_disabled.set_corner_radius_all(8)
	btn.add_theme_stylebox_override("disabled", style_disabled)
	btn.add_theme_color_override("font_disabled_color", Color(0.35, 0.35, 0.35))

func _create_bar(pos: Vector2, bar_size: Vector2, color: Color) -> ColorRect:
	var bar = ColorRect.new()
	bar.color = color
	bar.position = pos
	bar.size = bar_size
	add_child(bar)
	return bar

func _create_battery_bg(pos: Vector2) -> ColorRect:
	var bg = ColorRect.new()
	bg.color = Color(0.12, 0.08, 0.2)
	bg.position = pos
	bg.size = Vector2(CHARGE_BAR_WIDTH, CHARGE_BAR_HEIGHT)
	add_child(bg)
	var cap = ColorRect.new()
	cap.color = Color(0.35, 0.25, 0.5)
	cap.position = Vector2(pos.x + CHARGE_BAR_WIDTH, pos.y + 4)
	cap.size = Vector2(6, CHARGE_BAR_HEIGHT - 8)
	add_child(cap)
	return bg

func _create_battery_ghost(pos: Vector2) -> ColorRect:
	var ghost = ColorRect.new()
	ghost.color = Color(0.6, 0.4, 0.9, 0.5)
	ghost.position = pos + Vector2(2, 2)
	ghost.size = Vector2(CHARGE_BAR_WIDTH - 4, CHARGE_BAR_HEIGHT - 4)
	add_child(ghost)
	return ghost

func _create_battery_fill(pos: Vector2) -> ColorRect:
	var fill = ColorRect.new()
	fill.color = Color(0.545, 0.361, 0.965)
	fill.position = pos + Vector2(2, 2)
	fill.size = Vector2(CHARGE_BAR_WIDTH - 4, CHARGE_BAR_HEIGHT - 4)
	add_child(fill)
	return fill

func _create_label(pos: Vector2, text: String, font_size: int, color: Color) -> Label:
	var label = Label.new()
	label.text = text
	label.position = pos
	label.add_theme_font_override("font", custom_font)
	label.add_theme_font_size_override("font_size", font_size)
	label.add_theme_color_override("font_color", color)
	label.z_index = 5
	add_child(label)
	return label

# ===========================================
# COMBAT LOG (scrolling + typewriter)
# ===========================================
func _add_log_message(text: String, color: Color = Color(0.9, 0.9, 0.8)) -> void:
	var label = Label.new()
	label.add_theme_font_override("font", custom_font)
	label.add_theme_font_size_override("font_size", 10)
	label.add_theme_color_override("font_color", color)
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.custom_minimum_size = Vector2(640, 0)
	label.text = ""
	log_container.add_child(label)

	# Typewriter effect
	_typewrite(label, text)

	# Auto-scroll to bottom after a frame
	await get_tree().process_frame
	log_scroll.scroll_vertical = int(log_scroll.get_v_scroll_bar().max_value)

func _typewrite(label: Label, full_text: String) -> void:
	for i in range(full_text.length()):
		label.text = full_text.substr(0, i + 1)
		await get_tree().create_timer(0.02).timeout

# ===========================================
# ANIMATIONS
# ===========================================
func _screen_shake(intensity: float = 8.0, duration: float = 0.3) -> void:
	var shake_tween = create_tween()
	var shakes = 6
	for i in range(shakes):
		var offset = Vector2(randf_range(-intensity, intensity), randf_range(-intensity, intensity))
		shake_tween.tween_property(camera, "offset", offset, duration / shakes)
	shake_tween.tween_property(camera, "offset", Vector2.ZERO, 0.05)

func _flash_sprite(sprite: Sprite2D) -> void:
	var mat = ShaderMaterial.new()
	var shader = Shader.new()
	shader.code = """
		shader_type canvas_item;
		uniform float flash_amount : hint_range(0.0, 1.0) = 0.0;
		void fragment() {
			vec4 tex = texture(TEXTURE, UV);
			COLOR = mix(tex, vec4(1.0, 1.0, 1.0, tex.a), flash_amount);
		}
	"""
	mat.shader = shader
	sprite.material = mat
	mat.set_shader_parameter("flash_amount", 1.0)
	var tween = create_tween()
	tween.tween_method(func(val): mat.set_shader_parameter("flash_amount", val), 1.0, 0.0, 0.3)
	tween.tween_callback(func(): sprite.material = null)

func _attacker_punch(sprite: Sprite2D) -> void:
	var orig_scale = sprite.scale
	var punch_scale = orig_scale * 1.15
	var tween = create_tween()
	tween.tween_property(sprite, "scale", punch_scale, 0.1).set_ease(Tween.EASE_OUT)
	tween.tween_property(sprite, "scale", orig_scale, 0.15).set_ease(Tween.EASE_IN)

func _tween_bar(bar: ColorRect, ghost: ColorRect, target_width: float) -> void:
	# Immediately tween main bar
	var tween = create_tween()
	tween.tween_property(bar, "size:x", target_width, BAR_TWEEN_DURATION).set_ease(Tween.EASE_OUT).set_trans(Tween.TRANS_QUAD)
	# Ghost bar follows after delay
	var ghost_tween = create_tween()
	ghost_tween.tween_interval(GHOST_DELAY)
	ghost_tween.tween_property(ghost, "size:x", target_width, GHOST_DURATION).set_ease(Tween.EASE_IN_OUT).set_trans(Tween.TRANS_QUAD)

func _fade_to_scene(scene_path: String) -> void:
	fade_overlay.visible = true
	fade_overlay.mouse_filter = Control.MOUSE_FILTER_STOP
	var tween = create_tween()
	tween.tween_property(fade_overlay, "color:a", 1.0, 0.5).set_ease(Tween.EASE_IN)
	tween.tween_callback(func(): get_tree().change_scene_to_file(scene_path))

func _fade_to_scene_with_meta(scene_path: String, meta_key: String, meta_val: Variant) -> void:
	fade_overlay.visible = true
	fade_overlay.mouse_filter = Control.MOUSE_FILTER_STOP
	var tween = create_tween()
	tween.tween_property(fade_overlay, "color:a", 1.0, 0.5).set_ease(Tween.EASE_IN)
	tween.tween_callback(func():
		get_tree().set_meta(meta_key, meta_val)
		get_tree().change_scene_to_file(scene_path)
	)

# ===========================================
# SIGNALS
# ===========================================
func _connect_signals() -> void:
	combat_manager.connect("DamageDealt", _on_damage_dealt)
	combat_manager.connect("HealApplied", _on_heal_applied)
	combat_manager.connect("BuffApplied", _on_buff_applied)
	combat_manager.connect("ChargeStolen", _on_charge_stolen)
	combat_manager.connect("CombatEnded", _on_combat_ended)
	combat_manager.connect("TurnCompleted", _on_turn_completed)
	combat_manager.connect("EscapeAttempted", _on_escape_attempted)

func _on_move_pressed(move_index: int) -> void:
	if not combat_manager.GetIsPlayerTurn() or not combat_manager.GetCombatActive():
		return
	if not combat_manager.CanPlayerUseMove(move_index):
		return

	# Attacker punch on player sprite
	_attacker_punch(player_sprite)

	combat_manager.ExecutePlayerMove(move_index)
	_update_all_ui()
	_set_buttons_disabled(true)

	if combat_manager.GetCombatActive():
		await get_tree().create_timer(1.0).timeout
		# Monster attacks — punch animation
		_attacker_punch(monster_sprite)
		combat_manager.ExecuteMonsterMove()
		_update_all_ui()

func _on_damage_dealt(attacker_name: String, target_name: String, damage: int, move_name: String) -> void:
	var color = Color(1.0, 0.6, 0.6) if target_name == "Player" else Color(0.6, 1.0, 0.6)
	_add_log_message("%s used %s! %d damage!" % [attacker_name, move_name, damage], color)
	# Flash the target and shake screen
	if target_name == "Player":
		_flash_sprite(player_sprite)
	else:
		_flash_sprite(monster_sprite)
	_screen_shake(6.0 + damage * 0.05, 0.25)

func _on_heal_applied(combatant_name: String, amount: int) -> void:
	_add_log_message("%s healed %d HP!" % [combatant_name, amount], Color(0.5, 1.0, 0.5))

func _on_buff_applied(combatant_name: String, buff_name: String) -> void:
	_add_log_message("%s used %s! ATK UP!" % [combatant_name, buff_name], Color(1.0, 0.9, 0.4))

func _on_charge_stolen(attacker_name: String, target_name: String, amount: int) -> void:
	_add_log_message("%s stole %d Charge!" % [attacker_name, amount], Color(0.6, 0.5, 1.0))

func _on_escape_attempted(_succeeded: bool) -> void:
	pass

func _on_escape_pressed() -> void:
	if not combat_manager.GetIsPlayerTurn() or not combat_manager.GetCombatActive():
		return
	_set_buttons_disabled(true)
	var succeeded = combat_manager.TryEscape()
	if succeeded:
		_add_log_message("Escaped successfully!", Color(0.8, 1.0, 0.8))
		await get_tree().create_timer(0.8).timeout
		_fade_to_scene("res://scenes/forest/forest.tscn")
	else:
		_add_log_message("Escape failed!", Color(1.0, 0.5, 0.5))
		_update_all_ui()
		if combat_manager.GetCombatActive():
			await get_tree().create_timer(0.8).timeout
			_attacker_punch(monster_sprite)
			combat_manager.ExecuteMonsterMove()
			_update_all_ui()

func _on_turn_completed(_combatant_name: String) -> void:
	_update_all_ui()

func _on_combat_ended(player_won: bool) -> void:
	_set_buttons_disabled(true)
	if player_won:
		QuestManager.SetFlag("monster_defeated")
		turn_label.text = "VICTORY!"
		turn_label.add_theme_color_override("font_color", Color(1, 0.85, 0.2))
		_add_log_message("Monster defeated!", Color(1.0, 0.9, 0.3))
	else:
		turn_label.text = "DEFEATED"
		turn_label.add_theme_color_override("font_color", Color(1, 0.2, 0.2))
		_add_log_message("You were defeated...", Color(1.0, 0.3, 0.3))

	await get_tree().create_timer(2.0).timeout

	if player_won:
		var return_pos = get_tree().get_meta("pre_combat_position", Vector2(800, 500))
		_fade_to_scene_with_meta("res://scenes/forest/forest.tscn", "spawn_position", return_pos)
	else:
		_fade_to_scene_with_meta("res://scenes/town/town.tscn", "spawn_position", Vector2(500, 500))

# ===========================================
# UI UPDATE (with tweened bars)
# ===========================================
func _update_all_ui() -> void:
	var p_hp = combat_manager.GetPlayerHp()
	var p_max_hp = combat_manager.GetPlayerMaxHp()
	var p_charge = combat_manager.GetPlayerCharge()
	var p_max_charge = combat_manager.GetPlayerMaxCharge()
	var p_buff_turns = combat_manager.GetPlayerBuffTurns()
	var m_hp = combat_manager.GetMonsterHp()
	var m_max_hp = combat_manager.GetMonsterMaxHp()
	var m_charge = combat_manager.GetMonsterCharge()
	var m_max_charge = combat_manager.GetMonsterMaxCharge()

	# Player HP (tweened)
	var p_hp_target = BAR_WIDTH * (float(p_hp) / float(p_max_hp))
	_tween_bar(player_hp_bar, player_hp_ghost, p_hp_target)
	player_hp_label.text = "%d / %d" % [p_hp, p_max_hp]

	# Player Charge (tweened)
	var p_ch_target = (CHARGE_BAR_WIDTH - 4) * (float(p_charge) / float(p_max_charge))
	_tween_bar(player_charge_fill, player_charge_ghost, p_ch_target)
	player_charge_label.text = "%d / %d" % [p_charge, p_max_charge]

	# Monster HP (tweened)
	var m_hp_target = BAR_WIDTH * (float(m_hp) / float(m_max_hp))
	_tween_bar(monster_hp_bar, monster_hp_ghost, m_hp_target)
	monster_hp_label.text = "%d / %d" % [m_hp, m_max_hp]

	# Monster Charge (tweened)
	var m_ch_target = (CHARGE_BAR_WIDTH - 4) * (float(m_charge) / float(m_max_charge))
	_tween_bar(monster_charge_fill, monster_charge_ghost, m_ch_target)
	monster_charge_label.text = "%d / %d" % [m_charge, m_max_charge]

	# Buff indicator
	if p_buff_turns > 0:
		player_buff_label.text = "ATK 1.5x (%d)" % p_buff_turns
	else:
		player_buff_label.text = ""

	# Turn indicator and buttons
	if combat_manager.GetCombatActive():
		if combat_manager.GetIsPlayerTurn():
			turn_label.text = "Your Turn"
			turn_label.add_theme_color_override("font_color", Color(1, 1, 0.7))
			_set_buttons_disabled(false)
			for i in range(move_buttons.size()):
				if not combat_manager.CanPlayerUseMove(i):
					move_buttons[i].disabled = true
		else:
			turn_label.text = "Monster's Turn"
			turn_label.add_theme_color_override("font_color", Color(1, 0.5, 0.5))
			_set_buttons_disabled(true)

# Instant version for initial setup (no tweens)
func _update_all_ui_instant() -> void:
	var p_hp = combat_manager.GetPlayerHp()
	var p_max_hp = combat_manager.GetPlayerMaxHp()
	var p_charge = combat_manager.GetPlayerCharge()
	var p_max_charge = combat_manager.GetPlayerMaxCharge()
	var m_hp = combat_manager.GetMonsterHp()
	var m_max_hp = combat_manager.GetMonsterMaxHp()
	var m_charge = combat_manager.GetMonsterCharge()
	var m_max_charge = combat_manager.GetMonsterMaxCharge()

	player_hp_bar.size.x = BAR_WIDTH * (float(p_hp) / float(p_max_hp))
	player_hp_ghost.size.x = player_hp_bar.size.x
	player_hp_label.text = "%d / %d" % [p_hp, p_max_hp]

	player_charge_fill.size.x = (CHARGE_BAR_WIDTH - 4) * (float(p_charge) / float(p_max_charge))
	player_charge_ghost.size.x = player_charge_fill.size.x
	player_charge_label.text = "%d / %d" % [p_charge, p_max_charge]

	monster_hp_bar.size.x = BAR_WIDTH * (float(m_hp) / float(m_max_hp))
	monster_hp_ghost.size.x = monster_hp_bar.size.x
	monster_hp_label.text = "%d / %d" % [m_hp, m_max_hp]

	monster_charge_fill.size.x = (CHARGE_BAR_WIDTH - 4) * (float(m_charge) / float(m_max_charge))
	monster_charge_ghost.size.x = monster_charge_fill.size.x
	monster_charge_label.text = "%d / %d" % [m_charge, m_max_charge]

func _set_buttons_disabled(disabled: bool) -> void:
	for btn in move_buttons:
		btn.disabled = disabled

func _on_move_hovered(description: String) -> void:
	if move_desc_label:
		move_desc_label.text = description
		move_desc_label.add_theme_color_override("font_color", Color(0.85, 0.82, 1.0))

func _on_move_unhovered() -> void:
	if move_desc_label:
		move_desc_label.text = "Hover a move to see its description."
		move_desc_label.add_theme_color_override("font_color", Color(0.5, 0.47, 0.65))
