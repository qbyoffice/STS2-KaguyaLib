extends TextureButton

func _ready() -> void:
	toggled.connect(_sync)
	_sync(button_pressed)

func _sync(enabled: bool) -> void:
	$Handle.position.x = size.x - $Handle.size.x if enabled else 0.0
	self_modulate = Color.WHITE if enabled else Color(0.72, 0.72, 0.74)
