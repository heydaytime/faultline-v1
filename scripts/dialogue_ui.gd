extends CanvasLayer

@onready var dialogue_panel: Panel = $DialoguePanel
@onready var npc_name_label: Label = $DialoguePanel/MarginContainer/VBoxContainer/NPCNameLabel
@onready
var history_container: VBoxContainer = $DialoguePanel/MarginContainer/VBoxContainer/ScrollContainer/HistoryContainer
@onready
var input_field: LineEdit = $DialoguePanel/MarginContainer/VBoxContainer/InputContainer/InputField
@onready
var send_button: Button = $DialoguePanel/MarginContainer/VBoxContainer/InputContainer/SendButton
@onready
var scroll_container: ScrollContainer = $DialoguePanel/MarginContainer/VBoxContainer/ScrollContainer

var dialogue_manager: Node = null
var is_waiting_for_response: bool = false
var custom_font: Font


func _ready() -> void:
	dialogue_panel.visible = false
	custom_font = load("res://data/fonts/PressStart2P-Regular.ttf")

	_style_panel()
	_style_npc_name_label()
	_style_send_button()
	_style_input_field()

	dialogue_manager = DialogueManager
	if dialogue_manager:
		dialogue_manager.DialogueStarted.connect(_on_dialogue_started)
		dialogue_manager.DialogueEnded.connect(_on_dialogue_ended)
		dialogue_manager.ResponseReceived.connect(_on_response_received)
	else:
		printerr("DialogueUI: Could not find DialogueManager")

	send_button.pressed.connect(_on_send_button_pressed)
	input_field.text_submitted.connect(_on_input_submitted)


func _style_panel() -> void:
	var style = StyleBoxFlat.new()
	style.bg_color = Color(0.05, 0.04, 0.1, 0.92)
	style.border_color = Color(0.45, 0.4, 0.65)
	style.set_border_width_all(3)
	style.set_corner_radius_all(10)
	style.shadow_color = Color(0, 0, 0, 0.5)
	style.shadow_size = 6
	style.shadow_offset = Vector2(2, 2)
	dialogue_panel.add_theme_stylebox_override("panel", style)


func _style_npc_name_label() -> void:
	npc_name_label.add_theme_font_override("font", custom_font)
	npc_name_label.add_theme_font_size_override("font_size", 22)
	npc_name_label.add_theme_color_override("font_color", Color(1.0, 0.9, 0.5))


func _style_send_button() -> void:
	send_button.add_theme_font_override("font", custom_font)
	send_button.add_theme_font_size_override("font_size", 18)

	var btn_normal = StyleBoxFlat.new()
	btn_normal.bg_color = Color(0.1, 0.08, 0.18, 0.9)
	btn_normal.border_color = Color(0.45, 0.4, 0.65)
	btn_normal.set_border_width_all(2)
	btn_normal.set_corner_radius_all(8)
	send_button.add_theme_stylebox_override("normal", btn_normal)

	var btn_hover = StyleBoxFlat.new()
	btn_hover.bg_color = Color(0.2, 0.16, 0.3, 0.95)
	btn_hover.border_color = Color(0.45, 0.4, 0.65)
	btn_hover.set_border_width_all(3)
	btn_hover.set_corner_radius_all(8)
	send_button.add_theme_stylebox_override("hover", btn_hover)

	var btn_pressed = StyleBoxFlat.new()
	btn_pressed.bg_color = Color(0.28, 0.22, 0.38, 0.95)
	btn_pressed.border_color = Color(0.45, 0.4, 0.65)
	btn_pressed.set_border_width_all(3)
	btn_pressed.set_corner_radius_all(8)
	send_button.add_theme_stylebox_override("pressed", btn_pressed)

	var btn_disabled = StyleBoxFlat.new()
	btn_disabled.bg_color = Color(0.06, 0.06, 0.08, 0.7)
	btn_disabled.border_color = Color(0.25, 0.25, 0.25)
	btn_disabled.set_border_width_all(1)
	btn_disabled.set_corner_radius_all(8)
	send_button.add_theme_stylebox_override("disabled", btn_disabled)
	send_button.add_theme_color_override("font_disabled_color", Color(0.35, 0.35, 0.35))


func _style_input_field() -> void:
	var input_style = StyleBoxFlat.new()
	input_style.bg_color = Color(0.08, 0.06, 0.14)
	input_style.border_color = Color(0.35, 0.3, 0.5)
	input_style.set_border_width_all(2)
	input_style.set_corner_radius_all(6)
	input_field.add_theme_stylebox_override("normal", input_style)
	input_field.add_theme_stylebox_override("focus", input_style)
	input_field.add_theme_font_override("font", custom_font)
	input_field.add_theme_font_size_override("font_size", 16)
	input_field.custom_minimum_size = Vector2(0, 48)
	input_field.add_theme_color_override("font_color", Color(0.9, 0.9, 0.9))
	input_field.add_theme_color_override("caret_color", Color(0.7, 0.6, 1.0))


func _on_dialogue_started(npc_id: String, npc_name: String, npc_role: String) -> void:
	dialogue_panel.visible = true
	npc_name_label.text = "%s (%s)" % [npc_name.capitalize(), npc_role]

	for child in history_container.get_children():
		child.queue_free()

	if dialogue_manager:
		var history = dialogue_manager.GetHistoryArray(npc_id)
		for message in history:
			_add_message_to_history(message["Speaker"], message["Message"], false)

	input_field.grab_focus()


func _on_dialogue_ended() -> void:
	dialogue_panel.visible = false
	input_field.text = ""
	is_waiting_for_response = false
	input_field.editable = true
	send_button.disabled = false

	var tree = get_tree()
	if tree:
		await tree.process_frame
	scroll_container.scroll_vertical = int(scroll_container.get_v_scroll_bar().max_value)


func _input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and event.keycode == KEY_ESCAPE:
		if dialogue_panel.visible:
			dialogue_manager.EndDialogue()
			get_viewport().set_input_as_handled()


func _on_send_button_pressed() -> void:
	_send_message()


func _on_input_submitted(_text: String) -> void:
	_send_message()


func _send_message() -> void:
	var message = input_field.text.strip_edges()
	if message.is_empty() or is_waiting_for_response:
		return
	if not dialogue_manager:
		printerr("DialogueManager not found")
		return

	_add_message_to_history("You", message, false)
	input_field.text = ""

	is_waiting_for_response = true
	input_field.editable = false
	send_button.disabled = true

	var thinking_label = Label.new()
	thinking_label.text = "%s is thinking..." % dialogue_manager.ActiveNpcId.capitalize()
	thinking_label.add_theme_font_override("font", custom_font)
	thinking_label.add_theme_font_size_override("font_size", 9)
	thinking_label.add_theme_color_override("font_color", Color(0.5, 0.45, 0.65))
	thinking_label.name = "ThinkingIndicator"
	history_container.add_child(thinking_label)

	var tree = get_tree()
	if tree:
		await tree.process_frame
	scroll_container.scroll_vertical = int(scroll_container.get_v_scroll_bar().max_value)

	dialogue_manager.SendMessageAsync(message)


func _on_response_received(response: String) -> void:
	var thinking_node = history_container.get_node_or_null("ThinkingIndicator")
	if thinking_node:
		thinking_node.queue_free()

	var clean_response = response.strip_edges()
	if clean_response.begins_with('"') and clean_response.ends_with('"'):
		clean_response = clean_response.substr(1, clean_response.length() - 2)

	_add_message_to_history(dialogue_manager.ActiveNpcId.capitalize(), clean_response, true)

	is_waiting_for_response = false
	input_field.editable = true
	send_button.disabled = false

	var tree = get_tree()
	if tree:
		await tree.process_frame
	scroll_container.scroll_vertical = int(scroll_container.get_v_scroll_bar().max_value)


func _add_message_to_history(speaker: String, message: String, typewrite: bool = false) -> void:
	var message_label = Label.new()
	message_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	message_label.add_theme_font_override("font", custom_font)
	message_label.add_theme_font_size_override("font_size", 17)

	if speaker == "You":
		message_label.add_theme_color_override("font_color", Color(0.4, 0.8, 1.0))
	else:
		message_label.add_theme_color_override("font_color", Color(1.0, 0.9, 0.6))

	history_container.add_child(message_label)

	var full_text = "[%s]: %s" % [speaker.capitalize(), message]

	if typewrite:
		await _typewrite(message_label, full_text)
	else:
		message_label.text = full_text

	var tree = get_tree()
	if tree:
		await tree.process_frame
	scroll_container.scroll_vertical = int(scroll_container.get_v_scroll_bar().max_value)


func _typewrite(label: Label, full_text: String) -> void:
	for i in range(full_text.length()):
		label.text = full_text.substr(0, i + 1)
		await get_tree().create_timer(0.02).timeout
