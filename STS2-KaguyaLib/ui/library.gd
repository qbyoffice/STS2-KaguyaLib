extends Control

# Coordinates in the original 2560 × 1440 drawing.
@onready var canvas: Control = $Canvas
@onready var title_origin: Vector2 = %ModTitle.position
@onready var version_origin: Vector2 = %ModVersion.position
@onready var details_top: float = %Details.offset_top

func layout_details(has_cover: bool) -> void:
	var shift: float = 0.0 if has_cover else title_origin.y - %Cover.position.y
	%ModTitle.position = title_origin - Vector2(0, shift)
	%ModVersion.position = version_origin - Vector2(0, shift)
	%Details.offset_top = details_top - shift

func _ready() -> void:
	resized.connect(_fit)
	_fit()
	%ExpandMods.toggled.connect(_show_grid)
	%ExpandMods.mouse_entered.connect(%Glow.show)
	%ExpandMods.mouse_exited.connect(%Glow.hide)
	%ExpandMods.focus_entered.connect(%Glow.show)
	%ExpandMods.focus_exited.connect(%Glow.hide)
	if not has_meta("live"):
		_preview()

func _fit() -> void:
	var factor := minf(size.x / canvas.size.x, size.y / canvas.size.y)
	canvas.scale = Vector2.ONE * factor
	canvas.position = (size - canvas.size * factor) * 0.5

func _show_grid(open: bool) -> void:
	%Overview.visible = open
	%GridBar.visible = open
	%SettingsBar.visible = not open
	%Content.visible = not open
	%HandleArt.scale.x = -1.0 if open else 1.0

# F6 preview only. In game the mod list comes from KaguyaConfig.
var _projects: Array[Dictionary]
var _selected := -1

func _preview() -> void:
	%ModTab.button_pressed = true
	%ThirdTab.pressed.connect(func(): _preview_tab(true))
	%ModTab.pressed.connect(func(): _preview_tab(false))
	_projects = %Cover.discover()
	%Examples.free()
	%PreviewIcon.free()
	for i in _projects.size():
		var project := _projects[i]
		var image: Texture2D = %Cover.load_cover(project)
		project["image"] = image
		var title := str(project.config.get("displayNameZh", project.id))
		for grid in [false, true]:
			var item: Button = (preload("res://STS2-KaguyaLib/ui/mod_card.tscn") if grid else preload("res://STS2-KaguyaLib/ui/mod_icon.tscn")).instantiate()
			item.get_node("Icon").texture = image if image else %Watermark.texture
			item.tooltip_text = title
			if grid:
				item.get_node("Title").text = title
			item.pressed.connect(_preview_select.bind(i, grid))
			var host: Container = %Grid if grid else %Icons
			host.add_child(item)
	%ExpandMods.disabled = _projects.is_empty()
	_preview_select(0 if not _projects.is_empty() else -1, true)

func _preview_select(index: int, grid: bool) -> void:
	_selected = -1 if not grid and index == _selected else index
	%ExpandMods.button_pressed = false
	for i in _projects.size():
		%Icons.get_child(i).button_pressed = i == _selected
		%Grid.get_child(i).button_pressed = i == _selected
	var active := _selected >= 0
	var project: Dictionary = _projects[_selected] if active else {}
	var config: Dictionary = project.get("config", {})
	%Cover.texture = project.get("image")
	%Cover.visible = %Cover.texture != null
	layout_details(%Cover.visible)
	%ModTitle.text = config.get("displayNameZh", project.get("id", "模组设置"))
	%ModVersion.text = project.get("manifest", {}).get("version", "")
	%Workshop.visible = config.has("workshopId")
	%Summary.text = config.get("summaryZh", config.get("summary", "从左侧列表选择模组。" if not _projects.is_empty() else "当前没有找到项目。"))
	_preview_options(config)
	%Watermark.visible = not active
	%Settings.visible = active
	%Settings.scroll_vertical = 0
	%Details.scroll_vertical = 0
	if active and grid:
		%RailScroll.ensure_control_visible.call_deferred(%Icons.get_child(_selected))

func _preview_tab(third: bool) -> void:
	%ModTab.set_pressed_no_signal(not third)
	%ThirdTab.set_pressed_no_signal(third)
	%Body.visible = not third
	%ThirdParty.visible = third

func _preview_options(config: Dictionary) -> void:
	for child in %Options.get_children():
		child.free()
	var page := VBoxContainer.new()
	page.add_theme_constant_override("separation", 42)
	%Options.add_child(page)
	var switches: Dictionary = config.get("switches", {}).duplicate()
	if config.has("portraits") and not switches.has("holidayIcons"):
		switches["holidayIcons"] = {"labelZh": "节日头像"}
	if config.has("modes"):
		var mode := preload("res://STS2-KaguyaLib/ui/mode_row.tscn").instantiate()
		mode.get_node("AppearanceMode").set("items", PackedStringArray(config.modes))
		page.add_child(mode)
		if not switches.is_empty():
			var divider := TextureRect.new()
			divider.texture = preload("res://STS2-KaguyaLib/ui/art/divider.png")
			divider.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
			divider.custom_minimum_size.y = 55
			page.add_child(divider)
	for key in switches:
		var row := preload("res://STS2-KaguyaLib/ui/switch_row.tscn").instantiate()
		var option: Dictionary = switches[key]
		row.get_node("Caption").text = option.get("labelZh", option.get("label", key))
		row.get_node("Toggle").button_pressed = option.get("default", true)
		page.add_child(row)
	if page.get_child_count() == 0 and not config.is_empty():
		var hint := Label.new()
		hint.text = "此模组的联动选项位于第三方设置。" if config.has("supports") else "此模组没有独立设置。"
		page.add_child(hint)
