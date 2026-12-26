extends VBoxContainer

signal picked(index: int)
@export var items: PackedStringArray = ["渡鸦瘟医", "JK制服", "兔女郎"]
@export var selected := 0

func _ready() -> void:
	%Current.toggled.connect(_open)
	%Current.focus_exited.connect(_close_if_outside)
	visibility_changed.connect(func():
		if not is_visible_in_tree():
			%Current.button_pressed = false
	)
	for i in items.size():
		var button: Button = %Option.duplicate()
		%Choices.add_child(button)
		button.text = items[i]
		button.tooltip_text = items[i]
		button.pressed.connect(_choose.bind(i))
		button.focus_exited.connect(_close_if_outside)
	select_index(selected)
	_open(false)

func select_index(index: int) -> void:
	selected = index
	if not is_inside_tree():
		return
	%Current.text = items[index] if index >= 0 and index < items.size() else "—"
	%Current.tooltip_text = %Current.text
	for i in items.size():
		%Choices.get_child(i + 1).visible = i != index

func _open(open: bool) -> void:
	%Choices.visible = open
	%Arrow.flip_v = open

func _choose(index: int) -> void:
	%Current.grab_focus()
	%Current.button_pressed = false
	select_index(index)
	picked.emit(index)

func _close_if_outside() -> void:
	call_deferred("_check_focus")

func _check_focus() -> void:
	if not is_inside_tree():
		return
	var owner_control := get_viewport().gui_get_focus_owner()
	if not owner_control or not is_ancestor_of(owner_control):
		%Current.button_pressed = false

func _input(event: InputEvent) -> void:
	if not is_visible_in_tree() or not %Current.button_pressed:
		return
	if event is InputEventMouseButton and event.pressed and not Rect2(Vector2.ZERO, size).has_point(get_local_mouse_position()):
		%Current.button_pressed = false
	elif event.is_action_pressed("ui_cancel"):
		%Current.button_pressed = false
		%Current.grab_focus()
		get_viewport().set_input_as_handled()
