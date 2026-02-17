extends Node2D

var combat_manager: Node
var player_hp_bar: ColorRect
var player_hp_bg: ColorRect
var player_charge_fill: ColorRect
var player_charge_bg: ColorRect
var monster_hp_bar: ColorRect
var monster_hp_bg: ColorRect
var monster_charge_fill: ColorRect
var monster_charge_bg: ColorRect
var combat_log: Label
var turn_label: Label
var move_buttons: Array[Button] = []
var player_hp_label: Label
var monster_hp_label: Label
var player_charge_label: Label
var monster_charge_label: Label
var player_buff_label: Label

const SCREEN_W: float = 1600.0
const SCREEN_H: float = 900.0
const BAR_WIDTH: float = 260.0
const BAR_HEIGHT: float = 24.0
const CHARGE_BAR_WIDTH: float = 200.0
const CHARGE_BAR_HEIGHT: float = 18.0

func _ready() -> void:
	combat_manager = Engine.get_singleton("CombatManager") if Engine.has_singleton("CombatManager") else get_node("/root/CombatManager")
	combat_manager.StartCombat()

	_build_ui()
	_connect_signals()
	_update_all_ui()

func _build_ui() -> void:
	# Background
	var bg = ColorRect.new()
	bg.color = Color(0.08, 0.06, 0.12)
	bg.position = Vector2.ZERO
	bg.size = Vector2(SCREEN_W, SCREEN_H)
	bg.z_index = -10
	add_child(bg)

	# --- Monster display (top center) ---
	var monster_sprite = Sprite2D.new()
	monster_sprite.texture = load("res://data/monster.png")
	monster_sprite.position = Vector2(800, 200)
	monster_sprite.scale = Vector2(0.5, 0.5)
	add_child(monster_sprite)

	var monster_name_label = Label.new()
	monster_name_label.text = "Monster"
	monster_name_label.position = Vector2(730, 320)
	monster_name_label.add_theme_font_size_override("font_size", 24)
	monster_name_label.add_theme_color_override("font_color", Color(1, 0.3, 0.3))
	add_child(monster_name_label)

	# Monster HP bar
	monster_hp_bg = _create_bar(Vector2(670, 355), Vector2(BAR_WIDTH, BAR_HEIGHT), Color(0.3, 0.1, 0.1))
	monster_hp_bar = _create_bar(Vector2(670, 355), Vector2(BAR_WIDTH, BAR_HEIGHT), Color(0.9, 0.2, 0.2))
	monster_hp_label = _create_label(Vector2(670, 355), "", 16, Color.WHITE)
	monster_hp_label.size = Vector2(BAR_WIDTH, BAR_HEIGHT)
	monster_hp_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	monster_hp_label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER

	# Monster Charge bar (battery style)
	monster_charge_bg = _create_battery_bg(Vector2(700, 390))
	monster_charge_fill = _create_battery_fill(Vector2(700, 390))
	monster_charge_label = _create_label(Vector2(700, 390), "", 14, Color.WHITE)
	monster_charge_label.size = Vector2(CHARGE_BAR_WIDTH, CHARGE_BAR_HEIGHT)
	monster_charge_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	monster_charge_label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER

	# --- Player display (bottom left) ---
	var player_sprite = Sprite2D.new()
	player_sprite.texture = load("res://data/player.png")
	player_sprite.position = Vector2(250, 550)
	player_sprite.scale = Vector2(3.5, 3.5)
	add_child(player_sprite)

	var player_name_label = Label.new()
	player_name_label.text = "Player"
	player_name_label.position = Vector2(150, 700)
	player_name_label.add_theme_font_size_override("font_size", 24)
	player_name_label.add_theme_color_override("font_color", Color(0.3, 0.9, 0.4))
	add_child(player_name_label)

	# Player HP bar
	player_hp_bg = _create_bar(Vector2(100, 735), Vector2(BAR_WIDTH, BAR_HEIGHT), Color(0.1, 0.2, 0.1))
	player_hp_bar = _create_bar(Vector2(100, 735), Vector2(BAR_WIDTH, BAR_HEIGHT), Color(0.2, 0.8, 0.3))
	player_hp_label = _create_label(Vector2(100, 735), "", 16, Color.WHITE)
	player_hp_label.size = Vector2(BAR_WIDTH, BAR_HEIGHT)
	player_hp_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	player_hp_label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER

	# Player Charge bar (battery style)
	player_charge_bg = _create_battery_bg(Vector2(130, 770))
	player_charge_fill = _create_battery_fill(Vector2(130, 770))
	player_charge_label = _create_label(Vector2(130, 770), "", 14, Color.WHITE)
	player_charge_label.size = Vector2(CHARGE_BAR_WIDTH, CHARGE_BAR_HEIGHT)
	player_charge_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	player_charge_label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER

	# Player buff indicator
	player_buff_label = _create_label(Vector2(100, 800), "", 16, Color(1.0, 0.85, 0.3))

	# --- Turn indicator (upper right) ---
	turn_label = Label.new()
	turn_label.text = "Your Turn"
	turn_label.position = Vector2(SCREEN_W - 250, 25)
	turn_label.add_theme_font_size_override("font_size", 30)
	turn_label.add_theme_color_override("font_color", Color(1, 1, 0.7))
	add_child(turn_label)

	# --- Combat log (center) ---
	combat_log = Label.new()
	combat_log.text = "A wild Monster appears!"
	combat_log.position = Vector2(500, 480)
	combat_log.size = Vector2(600, 80)
	combat_log.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	combat_log.add_theme_font_size_override("font_size", 22)
	combat_log.add_theme_color_override("font_color", Color(0.9, 0.9, 0.8))
	combat_log.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	add_child(combat_log)

	# --- Move selection panel (bottom right) ---
	var panel_x = SCREEN_W - 420
	var panel_y = SCREEN_H - 310
	var panel_bg = ColorRect.new()
	panel_bg.color = Color(0.12, 0.1, 0.18, 0.9)
	panel_bg.position = Vector2(panel_x, panel_y)
	panel_bg.size = Vector2(390, 290)
	add_child(panel_bg)

	var moves_title = Label.new()
	moves_title.text = "MOVES"
	moves_title.position = Vector2(panel_x + 155, panel_y + 8)
	moves_title.add_theme_font_size_override("font_size", 18)
	moves_title.add_theme_color_override("font_color", Color(0.7, 0.65, 0.8))
	add_child(moves_title)

	var btn_x = panel_x + 25
	var btn_start_y = panel_y + 38
	var move_names = ["Slash (0 Charge)", "Lumos (15 Charge)", "Pyros (20 Charge)", "Osmos (10 Charge)"]
	var move_colors = [Color(0.8, 0.8, 0.8), Color(1.0, 0.95, 0.5), Color(1.0, 0.4, 0.2), Color(0.4, 0.7, 1.0)]
	for i in range(4):
		var btn = Button.new()
		btn.text = move_names[i]
		btn.position = Vector2(btn_x, btn_start_y + i * 42)
		btn.size = Vector2(340, 38)
		btn.add_theme_font_size_override("font_size", 16)
		_style_move_button(btn, move_colors[i])
		btn.pressed.connect(_on_move_pressed.bind(i))
		add_child(btn)
		move_buttons.append(btn)

	# Escape button
	var escape_btn = Button.new()
	escape_btn.text = "Escape (50%)"
	escape_btn.position = Vector2(btn_x, btn_start_y + 4 * 42)
	escape_btn.size = Vector2(340, 38)
	escape_btn.add_theme_font_size_override("font_size", 16)
	_style_move_button(escape_btn, Color(0.9, 0.5, 0.5))

	var esc_normal = StyleBoxFlat.new()
	esc_normal.bg_color = Color(0.22, 0.13, 0.13)
	esc_normal.border_color = Color(0.9, 0.5, 0.5)
	esc_normal.set_border_width_all(2)
	esc_normal.set_corner_radius_all(6)
	escape_btn.add_theme_stylebox_override("normal", esc_normal)

	var esc_hover = StyleBoxFlat.new()
	esc_hover.bg_color = Color(0.32, 0.18, 0.18)
	esc_hover.border_color = Color(0.9, 0.5, 0.5)
	esc_hover.set_border_width_all(2)
	esc_hover.set_corner_radius_all(6)
	escape_btn.add_theme_stylebox_override("hover", esc_hover)

	escape_btn.pressed.connect(_on_escape_pressed)
	add_child(escape_btn)
	move_buttons.append(escape_btn)

func _style_move_button(btn: Button, color: Color) -> void:
	var style_normal = StyleBoxFlat.new()
	style_normal.bg_color = Color(0.15, 0.13, 0.22)
	style_normal.border_color = color
	style_normal.set_border_width_all(2)
	style_normal.set_corner_radius_all(6)
	btn.add_theme_stylebox_override("normal", style_normal)

	var style_hover = StyleBoxFlat.new()
	style_hover.bg_color = Color(0.22, 0.18, 0.32)
	style_hover.border_color = color
	style_hover.set_border_width_all(2)
	style_hover.set_corner_radius_all(6)
	btn.add_theme_stylebox_override("hover", style_hover)

	var style_pressed = StyleBoxFlat.new()
	style_pressed.bg_color = Color(0.28, 0.22, 0.38)
	style_pressed.border_color = color
	style_pressed.set_border_width_all(2)
	style_pressed.set_corner_radius_all(6)
	btn.add_theme_stylebox_override("pressed", style_pressed)

	var style_disabled = StyleBoxFlat.new()
	style_disabled.bg_color = Color(0.1, 0.1, 0.12)
	style_disabled.border_color = Color(0.3, 0.3, 0.3)
	style_disabled.set_border_width_all(1)
	style_disabled.set_corner_radius_all(6)
	btn.add_theme_stylebox_override("disabled", style_disabled)

func _create_bar(pos: Vector2, bar_size: Vector2, color: Color) -> ColorRect:
	var bar = ColorRect.new()
	bar.color = color
	bar.position = pos
	bar.size = bar_size
	add_child(bar)
	return bar

func _create_battery_bg(pos: Vector2) -> ColorRect:
	var bg = ColorRect.new()
	bg.color = Color(0.2, 0.15, 0.3)
	bg.position = pos
	bg.size = Vector2(CHARGE_BAR_WIDTH, CHARGE_BAR_HEIGHT)
	add_child(bg)
	# Battery cap
	var cap = ColorRect.new()
	cap.color = Color(0.35, 0.25, 0.5)
	cap.position = Vector2(pos.x + CHARGE_BAR_WIDTH, pos.y + 4)
	cap.size = Vector2(6, CHARGE_BAR_HEIGHT - 8)
	add_child(cap)
	return bg

func _create_battery_fill(pos: Vector2) -> ColorRect:
	var fill = ColorRect.new()
	fill.color = Color(0.545, 0.361, 0.965) # #8B5CF6
	fill.position = pos + Vector2(2, 2)
	fill.size = Vector2(CHARGE_BAR_WIDTH - 4, CHARGE_BAR_HEIGHT - 4)
	add_child(fill)
	return fill

func _create_label(pos: Vector2, text: String, font_size: int, color: Color) -> Label:
	var label = Label.new()
	label.text = text
	label.position = pos
	label.add_theme_font_size_override("font_size", font_size)
	label.add_theme_color_override("font_color", color)
	label.z_index = 5
	add_child(label)
	return label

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

	combat_manager.ExecutePlayerMove(move_index)
	_update_all_ui()
	_set_buttons_disabled(true)

	# Delay then monster turn
	if combat_manager.GetCombatActive():
		await get_tree().create_timer(0.8).timeout
		combat_manager.ExecuteMonsterMove()
		_update_all_ui()

func _on_damage_dealt(attacker_name: String, target_name: String, damage: int, move_name: String) -> void:
	combat_log.text = "%s used %s! %d damage to %s!" % [attacker_name, move_name, damage, target_name]

func _on_heal_applied(combatant_name: String, amount: int) -> void:
	combat_log.text = "%s healed %d HP!" % [combatant_name, amount]

func _on_buff_applied(combatant_name: String, buff_name: String) -> void:
	combat_log.text = "%s used %s! Attack power increased!" % [combatant_name, buff_name]

func _on_charge_stolen(attacker_name: String, target_name: String, amount: int) -> void:
	combat_log.text = "%s stole %d Charge from %s!" % [attacker_name, amount, target_name]

func _on_escape_attempted(_succeeded: bool) -> void:
	pass

func _on_escape_pressed() -> void:
	if not combat_manager.GetIsPlayerTurn() or not combat_manager.GetCombatActive():
		return
	_set_buttons_disabled(true)
	var succeeded = combat_manager.TryEscape()
	if succeeded:
		combat_log.text = "You escaped successfully!"
		await get_tree().create_timer(1.0).timeout
		get_tree().change_scene_to_file("res://scenes/forest/forest.tscn")
	else:
		combat_log.text = "Escape failed!"
		_update_all_ui()
		if combat_manager.GetCombatActive():
			await get_tree().create_timer(0.8).timeout
			combat_manager.ExecuteMonsterMove()
			_update_all_ui()

func _on_turn_completed(combatant_name: String) -> void:
	_update_all_ui()

func _on_combat_ended(player_won: bool) -> void:
	_set_buttons_disabled(true)
	if player_won:
		turn_label.text = "VICTORY!"
		turn_label.add_theme_color_override("font_color", Color(1, 0.85, 0.2))
		combat_log.text = "You defeated the Monster! Obtained Ferosyl Shard!"
	else:
		turn_label.text = "DEFEATED"
		turn_label.add_theme_color_override("font_color", Color(1, 0.2, 0.2))
		combat_log.text = "You were defeated... Returning to town."

	await get_tree().create_timer(2.0).timeout

	if player_won:
		get_tree().change_scene_to_file("res://scenes/forest/forest.tscn")
	else:
		get_tree().set_meta("spawn_position", Vector2(500, 500))
		get_tree().change_scene_to_file("res://scenes/town/town.tscn")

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

	# Player HP
	var player_hp_ratio = float(p_hp) / float(p_max_hp)
	player_hp_bar.size.x = BAR_WIDTH * player_hp_ratio
	player_hp_label.text = "%d / %d" % [p_hp, p_max_hp]

	# Player Charge
	var player_charge_ratio = float(p_charge) / float(p_max_charge)
	player_charge_fill.size.x = (CHARGE_BAR_WIDTH - 4) * player_charge_ratio
	player_charge_label.text = "%d / %d" % [p_charge, p_max_charge]

	# Monster HP
	var monster_hp_ratio = float(m_hp) / float(m_max_hp)
	monster_hp_bar.size.x = BAR_WIDTH * monster_hp_ratio
	monster_hp_label.text = "%d / %d" % [m_hp, m_max_hp]

	# Monster Charge
	var monster_charge_ratio = float(m_charge) / float(m_max_charge)
	monster_charge_fill.size.x = (CHARGE_BAR_WIDTH - 4) * monster_charge_ratio
	monster_charge_label.text = "%d / %d" % [m_charge, m_max_charge]

	# Buff indicator
	if p_buff_turns > 0:
		player_buff_label.text = "ATK Buff: 1.5x (%d turns)" % p_buff_turns
	else:
		player_buff_label.text = ""

	# Turn indicator and buttons
	if combat_manager.GetCombatActive():
		if combat_manager.GetIsPlayerTurn():
			turn_label.text = "Your Turn"
			_set_buttons_disabled(false)
			# Disable buttons with insufficient charge
			for i in range(move_buttons.size()):
				if not combat_manager.CanPlayerUseMove(i):
					move_buttons[i].disabled = true
		else:
			turn_label.text = "Monster's Turn"
			_set_buttons_disabled(true)

func _set_buttons_disabled(disabled: bool) -> void:
	for btn in move_buttons:
		btn.disabled = disabled
