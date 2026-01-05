extends CanvasLayer

@onready var dialogue_panel: Panel = $DialoguePanel
@onready var npc_name_label: Label = $DialoguePanel/MarginContainer/VBoxContainer/NPCNameLabel
@onready var history_container: VBoxContainer = $DialoguePanel/MarginContainer/VBoxContainer/ScrollContainer/HistoryContainer
@onready var input_field: LineEdit = $DialoguePanel/MarginContainer/VBoxContainer/InputContainer/InputField
@onready var send_button: Button = $DialoguePanel/MarginContainer/VBoxContainer/InputContainer/SendButton
@onready var scroll_container: ScrollContainer = $DialoguePanel/MarginContainer/VBoxContainer/ScrollContainer

var dialogue_manager: Node = null
var is_waiting_for_response: bool = false

func _ready() -> void:
	# Hide UI initially
	dialogue_panel.visible = false
	
	# Connect to DialogueManager signals
	var tree = get_tree()
	if tree:
		await tree.process_frame  # Wait for scene to be ready
	dialogue_manager = get_node("/root/Town/DialogueManager")
	
	if dialogue_manager:
		dialogue_manager.DialogueStarted.connect(_on_dialogue_started)
		dialogue_manager.DialogueEnded.connect(_on_dialogue_ended)
		dialogue_manager.ResponseReceived.connect(_on_response_received)
		print("DialogueUI connected to DialogueManager")
	else:
		printerr("DialogueUI: Could not find DialogueManager")
	
	# Connect UI signals
	send_button.pressed.connect(_on_send_button_pressed)
	input_field.text_submitted.connect(_on_input_submitted)

func _on_dialogue_started(npc_id: String, npc_name: String, npc_role: String) -> void:
	print("Dialogue started with %s" % npc_id)
	dialogue_panel.visible = true
	npc_name_label.text = "%s (%s)" % [npc_name.capitalize(), npc_role]
	
	# Clear history display
	for child in history_container.get_children():
		child.queue_free()
	
	# Load and display previous conversation history if any
	if dialogue_manager:
		var history = dialogue_manager.GetHistoryArray(npc_id)
		for message in history:
			_add_message_to_history(message["Speaker"], message["Message"])
	
	# Focus input field
	input_field.grab_focus()

func _on_dialogue_ended() -> void:
	print("Dialogue ended")
	dialogue_panel.visible = false
	input_field.text = ""
	is_waiting_for_response = false
	input_field.editable = true
	send_button.disabled = false
	
	# Scroll to bottom
	var tree = get_tree()
	if tree:
		await tree.process_frame
	scroll_container.scroll_vertical = int(scroll_container.get_v_scroll_bar().max_value)

func _on_send_button_pressed() -> void:
	_send_message()

func _on_input_submitted(text: String) -> void:
	_send_message()

func _send_message() -> void:
	var message = input_field.text.strip_edges()
	
	if message.is_empty() or is_waiting_for_response:
		return
	
	if not dialogue_manager:
		printerr("DialogueManager not found")
		return
	
	# Add player message to history display
	_add_message_to_history("You", message)
	
	# Clear input
	input_field.text = ""
	
	# Disable input while waiting
	is_waiting_for_response = true
	input_field.editable = false
	send_button.disabled = true
	
	# Add "thinking" indicator
	var thinking_label = Label.new()
	thinking_label.text = "%s is thinking..." % dialogue_manager.ActiveNpcId.capitalize()
	thinking_label.add_theme_color_override("font_color", Color(0.7, 0.7, 0.7))
	thinking_label.name = "ThinkingIndicator"
	history_container.add_child(thinking_label)
	
	# Scroll to bottom
	var tree = get_tree()
	if tree:
		await tree.process_frame
	scroll_container.scroll_vertical = int(scroll_container.get_v_scroll_bar().max_value)
	
	# Send message to DialogueManager (will emit ResponseReceived signal when done)
	dialogue_manager.SendMessageAsync(message)

func _on_response_received(response: String) -> void:
	# Remove thinking indicator
	var thinking_node = history_container.get_node_or_null("ThinkingIndicator")
	if thinking_node:
		thinking_node.queue_free()
	
	# Strip quotes from response if present
	var clean_response = response.strip_edges()
	if clean_response.begins_with('"') and clean_response.ends_with('"'):
		clean_response = clean_response.substr(1, clean_response.length() - 2)
	
	# Add NPC response to history display
	_add_message_to_history(dialogue_manager.ActiveNpcId.capitalize(), clean_response)
	
	is_waiting_for_response = false
	input_field.editable = true
	send_button.disabled = false
	
	# Scroll to bottom
	var tree = get_tree()
	if tree:
		await tree.process_frame
	scroll_container.scroll_vertical = int(scroll_container.get_v_scroll_bar().max_value)

func _add_message_to_history(speaker: String, message: String) -> void:
	var message_label = Label.new()
	message_label.text = "[%s]: %s" % [speaker.capitalize(), message]
	message_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	message_label.add_theme_font_size_override("font_size", 25)
	
	# Color code messages
	if speaker == "You":
		message_label.add_theme_color_override("font_color", Color(0.4, 0.8, 1.0))
	else:
		message_label.add_theme_color_override("font_color", Color(1.0, 0.9, 0.6))
	
	history_container.add_child(message_label)
	
	# Scroll to bottom
	var tree = get_tree()
	if tree:
		await tree.process_frame
	scroll_container.scroll_vertical = int(scroll_container.get_v_scroll_bar().max_value)
