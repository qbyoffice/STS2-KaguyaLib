extends Control

@export var target: ScrollContainer
var bar: VScrollBar
var grab_offset := 0.0

func _ready() -> void:
	bar = target.get_v_scroll_bar()
	bar.changed.connect(_sync)
	bar.value_changed.connect(func(_value): _sync())
	resized.connect(_sync)
	_sync()

func _sync() -> void:
	var span := bar.max_value - bar.page
	$Thumb.position.y = (size.y - $Thumb.size.y) * bar.value / span if span > 0 else 0.0
	mouse_default_cursor_shape = CURSOR_POINTING_HAND if span > 0 else CURSOR_ARROW

func _gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT and event.pressed:
		grab_offset = event.position.y - $Thumb.position.y if $Thumb.get_rect().has_point(event.position) else $Thumb.size.y * 0.5
		_scroll(event.position.y)
	elif event is InputEventMouseMotion and event.button_mask & MOUSE_BUTTON_MASK_LEFT:
		_scroll(event.position.y)

func _scroll(y: float) -> void:
	bar.value = (bar.max_value - bar.page) * clampf((y - grab_offset) / (size.y - $Thumb.size.y), 0, 1)
