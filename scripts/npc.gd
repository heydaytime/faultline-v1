extends Area2D

@export var npc_id: String = ""

var player_in_range: bool = false
var interaction_label: Label
var e_key_was_pressed: bool = false

func _ready() -> void:
	# Connect signals
	body_entered.connect(_on_body_entered)
	body_exited.connect(_on_body_exited)
	
	# Create interaction prompt label
	interaction_label = Label.new()
	interaction_label.text = "[E] Talk to %s" % npc_id.capitalize()
	interaction_label.position = Vector2(-60, -100)
	interaction_label.visible = false
	interaction_label.add_theme_font_size_override("font_size", 40)
	interaction_label.z_index = 100
	add_child(interaction_label)
	
	print("NPC '%s' ready for interaction" % npc_id)

func _on_body_entered(body: Node2D) -> void:
	if body.name == "Player":
		player_in_range = true
		interaction_label.visible = true
		print("Player entered range of %s" % npc_id)

func _on_body_exited(body: Node2D) -> void:
	if body.name == "Player":
		player_in_range = false
		interaction_label.visible = false
		print("Player exited range of %s" % npc_id)
		
		# End dialogue if player walks away
		var dialogue_manager = DialogueManager
		if dialogue_manager and dialogue_manager.ActiveNpcId == npc_id:
			dialogue_manager.EndDialogue()

func _process(delta: float) -> void:
	# Check for interaction input (E key)
	var e_key_pressed = Input.is_physical_key_pressed(KEY_E)
	
	if player_in_range and e_key_pressed and not e_key_was_pressed:
		var dialogue_manager = DialogueManager
		if dialogue_manager:
			# Check if NpcManager is initialized before allowing interaction
			if not dialogue_manager.IsReady():
				print("NPCs are still loading, please wait...")
				e_key_was_pressed = e_key_pressed
				return
			
			# Only toggle dialogue if not already in conversation
			if dialogue_manager.ActiveNpcId == "":
				dialogue_manager.StartDialogue(npc_id)
			# Removed the EndDialogue on E press - let walking away handle it
	
	e_key_was_pressed = e_key_pressed
