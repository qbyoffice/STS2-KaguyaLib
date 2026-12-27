extends Control

const Pinyin := preload("res://STS2-KaguyaLib/ui/pinyin.gd")
const ART := "res://STS2-KaguyaLib/ui/art/overview/"
const DEFAULTS := {"View":"grid", "Sort":"alphabet", "Order":"ascending", "Group":"none", "Filter":"all"}
const CHOICES := {
	"Sort":["author", "alphabet", "added", "updated"],
	"Group":["none", "author", "alphabet"],
	"Filter":["all", "enabled", "disabled"]
}
const LABELS := {
	"list":["横列表", "List"], "grid":["大图标", "Grid"],
	"Sort":["排序", "Sort"], "Group":["分组", "Group"], "Filter":["筛选", "Filter"],
	"ascending":["升序", "Ascending"], "descending":["降序", "Descending"],
	"author":["作者", "Author"], "alphabet":["首字母", "Name"],
	"added":["本地添加日期", "Date added locally"], "updated":["本地更新日期", "Last updated locally"],
	"none":["不分组", "No grouping"], "all":["全部显示", "All"],
	"enabled":["仅已启用", "Enabled"], "disabled":["仅已关闭", "Disabled"]
}

var prefs := DEFAULTS.duplicate()
var cards: Array[Node]
var ui: Control
var live: bool
var zh: bool
var _picker_key := ""

func setup(menu: Control) -> void:
	ui = menu
	live = ui.has_meta("live")
	zh = not live or TranslationServer.get_locale().begins_with("zh")
	cards = ui.get_node("%Grid").get_children()
	var icons := ui.get_node("%Icons").get_children()
	for i in cards.size():
		var card := cards[i]
		if i < icons.size():
			card.set_meta("rail_icon", icons[i])
		card.set_meta("sort_name", Pinyin.key(card.tooltip_text))
		card.set_meta("sort_author", Pinyin.key(card.get_meta("author", "")))
	if live:
		var saved: Dictionary = ui.get_meta("overview_preferences", {})
		for key in prefs:
			var options = CHOICES.get(key, ["list","grid"] if key == "View" else ["ascending","descending"])
			if saved.get(key) in options:
				prefs[key] = saved[key]
	for button in [$View/List, $View/Grid, $Order/Ascending, $Order/Descending]:
		var key := str(button.name).to_lower()
		button.tooltip_text = _label(key)
		button.pressed.connect(_set_choice.bind(str(button.get_parent().name), key))
	for key in CHOICES:
		get_node(key + "/Pick").pressed.connect(_pick.bind(key))
	$Save.text = "保存" if zh else "Save"
	$Reset.text = "重置" if zh else "Reset"
	$Save.tooltip_text = "保存总览偏好" if zh else "Save overview preferences"
	$Reset.tooltip_text = "恢复默认视图" if zh else "Reset overview"
	$Reset.mouse_entered.connect($Reset/Outline.show)
	$Reset.mouse_exited.connect($Reset/Outline.hide)
	$Save.pressed.connect(_save)
	$Reset.pressed.connect(_reset)
	_refresh()

func _label(key: String) -> String:
	return LABELS[key][0 if zh else 1]

func _save() -> void:
	var message: Label = ui.get_node("%Message")
	if live:
		ui.emit_signal("save_overview", JSON.stringify(prefs))
	else:
		message.text = "预览模式，未写入游戏设置"

func _reset() -> void:
	prefs = DEFAULTS.duplicate()
	_refresh()

func _set_choice(key: String, value: String) -> void:
	prefs[key] = value
	_refresh()

func _pick(key: String) -> void:
	if $Picker.visible and _picker_key == key:
		$Picker.hide()
		return
	_picker_key = key
	for child in $Picker.get_children():
		child.free()
	for value in CHOICES[key]:
		var button := Button.new()
		button.custom_minimum_size = Vector2(92, 92)
		button.icon = load(ART + value + ".png")
		button.icon_alignment = HORIZONTAL_ALIGNMENT_CENTER
		button.tooltip_text = _label(value)
		button.mouse_default_cursor_shape = CURSOR_POINTING_HAND
		for state in ["normal", "hover", "focus", "pressed"]:
			var box := StyleBoxFlat.new()
			box.bg_color = Color("26252e") if state == "normal" else Color("54515c")
			box.border_color = Color("dbd9de")
			box.set_border_width_all(2 if value == prefs[key] else 0)
			button.add_theme_stylebox_override(state, box)
		button.pressed.connect(_set_choice.bind(key, value))
		$Picker.add_child(button)
	$Picker.position.y = get_node(key).position.y + 4
	$Picker.reset_size()
	$Picker.show()

func _input(event: InputEvent) -> void:
	if not $Picker.is_visible_in_tree():
		return
	if event.is_action_pressed("ui_cancel"):
		$Picker.hide()
		get_viewport().set_input_as_handled()
	elif event is InputEventMouseButton and event.pressed:
		if not $Picker.get_global_rect().has_point(get_global_mouse_position()) and not get_node(_picker_key).get_global_rect().has_point(get_global_mouse_position()):
			$Picker.hide()

func _group(card: Button) -> String:
	match prefs.Group:
		"author": return card.get_meta("author", "—")
		"alphabet":
			var initial := str(card.get_meta("sort_name")).left(1)
			return "#" if initial == "~" else initial
	return ""

func _before(a: Button, b: Button) -> bool:
	var order := 0
	if prefs.Group == "author":
		order = str(a.get_meta("sort_author")).naturalnocasecmp_to(b.get_meta("sort_author"))
		if order == 0:
			order = _group(a).naturalnocasecmp_to(_group(b))
	elif prefs.Group == "alphabet":
		order = _group(a).replace("#", "~").casecmp_to(_group(b).replace("#", "~"))
	if order == 0:
		match prefs.Sort:
			"added", "updated":
				order = signi(int(a.get_meta(prefs.Sort, 0)) - int(b.get_meta(prefs.Sort, 0)))
			"author":
				order = str(a.get_meta("sort_author")).naturalnocasecmp_to(b.get_meta("sort_author"))
	if order == 0:
		order = str(a.get_meta("sort_name")).naturalnocasecmp_to(b.get_meta("sort_name"))
	if order == 0:
		order = a.tooltip_text.naturalnocasecmp_to(b.tooltip_text)
	if order == 0:
		order = str(a.name).naturalnocasecmp_to(str(b.name))
	return order < 0 if prefs.Order == "ascending" else order > 0

func _refresh() -> void:
	$Picker.hide()
	ui.get_node("%Message").text = ""
	$View/Cursor.position.x = 21 if prefs.View == "list" else 98
	$Order/Cursor.position.x = 21 if prefs.Order == "ascending" else 98
	for key in CHOICES:
		var pick: Button = get_node(key + "/Pick")
		pick.tooltip_text = _label(key) + " · " + _label(prefs[key])
		pick.get_node("Value").texture = load(ART + prefs[key] + ".png")
	var groups: VBoxContainer = ui.get_node("%Groups")
	var grid: GridContainer = ui.get_node("%Grid")
	var empty: Label = ui.get_node("%EmptyResults")
	for card in cards:
		if card.get_parent() != grid:
			card.reparent(grid, false)
	for child in groups.get_children():
		if child != grid and child != empty:
			child.free()
	var compact: bool = prefs.View == "list"
	grid.columns = 1 if compact else 4
	grid.visible = prefs.Group == "none"
	cards.sort_custom(_before)
	for index in cards.size():
		var item := cards[index]
		if item.has_meta("rail_icon"):
			ui.get_node("%Icons").move_child(item.get_meta("rail_icon"), index)
	var sections := {}
	var count := 0
	for card in cards:
		var enabled: bool = card.get_meta("enabled", true)
		card.visible = prefs.Filter == "all" or (prefs.Filter == "enabled") == enabled
		if not card.visible:
			continue
		var key := _group(card)
		if not grid.visible:
			if not sections.has(key):
				var label := Label.new()
				label.text = key
				label.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
				groups.add_child(label)
				var section := GridContainer.new()
				section.columns = grid.columns
				section.add_theme_constant_override("h_separation", 16)
				section.add_theme_constant_override("v_separation", 14)
				groups.add_child(section)
				sections[key] = section
			card.reparent(sections[key], false)
		else:
			grid.move_child(card, count)
		card.set_list_mode(compact)
		count += 1
	empty.visible = count == 0
	empty.text = "没有符合条件的模组" if zh else "No matching mods"
	ui.get_node("%Overview").scroll_vertical = 0
