extends Area2D

@export var item_name: String = ""
@export var quantity: int = 1

var player_in_range: bool = false
var interaction_label: Label
var e_key_was_pressed: bool = false


func _ready() -> void:
	if item_name == "Red Gemstone" and QuestManager.GetFlag("gemstone_picked_up"):
		queue_free()
		return

	body_entered.connect(_on_body_entered)
	body_exited.connect(_on_body_exited)

	interaction_label = Label.new()
	interaction_label.text = "[E] Pick up %s" % item_name
	interaction_label.position = Vector2(-60, -100)
	interaction_label.visible = false
	interaction_label.add_theme_font_size_override("font_size", 40)
	interaction_label.z_index = 100
	add_child(interaction_label)


func _on_body_entered(body: Node2D) -> void:
	if body.name == "Player":
		player_in_range = true
		interaction_label.visible = true


func _on_body_exited(body: Node2D) -> void:
	if body.name == "Player":
		player_in_range = false
		interaction_label.visible = false


func _process(delta: float) -> void:
	var e_key_pressed = Input.is_physical_key_pressed(KEY_E)

	if player_in_range and e_key_pressed and not e_key_was_pressed:
		pickup()

	e_key_was_pressed = e_key_pressed


func pickup() -> void:
	var inventory = InventoryManager
	if inventory:
		inventory.AddItem(item_name, quantity)

	if item_name == "Red Gemstone":
		QuestManager.SetFlag("gemstone_picked_up")
		QuestManager.CompleteQuest("Obtain the Red Gemstone")
		QuestManager.ShowCompleteBanner("Obtain the Red Gemstone")

	queue_free()
