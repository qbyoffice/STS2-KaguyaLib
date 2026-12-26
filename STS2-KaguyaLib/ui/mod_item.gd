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
