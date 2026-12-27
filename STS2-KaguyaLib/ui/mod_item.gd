extends Button

func _ready() -> void:
	toggled.connect(_select)
	mouse_entered.connect(_highlight.bind(true))
	mouse_exited.connect(_highlight.bind(false))
	focus_entered.connect(_highlight.bind(true))
	focus_exited.connect(_highlight.bind(false))
	_select(button_pressed)

func _select(active: bool) -> void:
	$Selection.visible = active
	_highlight(is_hovered() or has_focus())

func _highlight(active: bool) -> void:
	$Frame.modulate = Color.WHITE if active or button_pressed else Color(1, 1, 1, 0.73)
	$Icon.modulate = Color(1.2, 1.2, 1.2) if active else Color.WHITE

# Cards share selection and click handlers in both layouts.
func set_list_mode(compact: bool) -> void:
	custom_minimum_size = Vector2(1200, 140) if compact else Vector2(291, 374)
	$Icon.position = Vector2(12, 10) if compact else Vector2(8, 42)
	$Icon.size = Vector2(120, 120) if compact else Vector2(275, 275)
	$Frame.visible = not compact
	$Selection.position = Vector2(2, 0) if compact else Vector2(0, 34)
	$Selection.size = Vector2(140, 140) if compact else Vector2(291, 291)
	$Title.position = Vector2(176, 44) if compact else Vector2(30, 325)
	$Title.size = Vector2(820, 52) if compact else Vector2(231, 44)
	$Title.horizontal_alignment = HORIZONTAL_ALIGNMENT_LEFT if compact else HORIZONTAL_ALIGNMENT_CENTER
	$On.position = Vector2(1030, 36) if compact else Vector2(70, 0)
	$Off.position = Vector2(1062, 43) if compact else Vector2(102, 4)
	$On.visible = get_meta("enabled", true)
	$Off.visible = not $On.visible
