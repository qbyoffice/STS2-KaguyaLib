# Run with Godot 4.5: --headless --fixed-fps 60 --script tools/test_overview.gd
extends SceneTree

const UI := "res://STS2-KaguyaLib/ui/"
var failed := 0
var saved := {}

func _initialize():
	run.call_deferred()

func check(ok, label):
	if not ok:
		push_error(label)
		failed += 1

func wait_frames(count):
	for i in count:
		await process_frame

func run():
	var view = load(UI + "kaguyalibray.tscn").instantiate()
	view.set_meta("live", true)
	view.set_meta("overview_preferences", {"View":"grid", "Sort":"alphabet", "Group":"alphabet"})
	view.save_overview.connect(func(data): saved = JSON.parse_string(data))
	for name in ["PreviewIcon","PreviewSwitch","Examples","PreviewHeading"]:
		view.get_node("%" + name).free()
	root.add_child(view)
	var grid = view.get_node("%Grid")
	for title in ["故障机器人", "Echo", "渡鸦疫医", "alice", "Zebra", "3D", "大海", "Dawn"]:
		var item = load(UI + "mod_card.tscn").instantiate()
		item.tooltip_text = title
		item.get_node("Title").text = title
		item.set_meta("author", "作者" if title == "Echo" else "A")
		item.set_meta("enabled", title != "Zebra")
		grid.add_child(item)
	view.setup_overview()
	var tools = view.get_node("%OverviewTools")
	var toggle = view.get_node("%ExpandMods")
	var start = view.get_node("%Cover").global_position
	var expected = ["alice", "大海", "Dawn", "渡鸦疫医", "Echo", "故障机器人", "Zebra", "3D"]
	var names = tools.cards.map(func(c): return c.tooltip_text)
	print("Sorted ", names)
	check(names == expected, "Mixed A-Z")
	var keys = tools.cards.map(func(c): return tools._group(c))
	check(keys == ["A","D","D","D","E","G","Z","#"], "Group by initial")
	toggle.button_pressed = true
	await wait_frames(12)
	var partial = toggle.position.x
	check(partial > 353 and partial < 1718, "Mid-slide")
	toggle.button_pressed = false
	check(is_equal_approx(toggle.position.x, partial), "Reverse without jump")
	await wait_frames(35)
	check(not view.get_node("%DrawerClip").visible, "Closed")
	toggle.button_pressed = true
	await wait_frames(35)
	check(not view.get_node("%DetailClip").visible, "Open")
	check(view.get_node("%Cover").global_position == start, "Fixed details")
	tools.get_node("Order/Descending").pressed.emit()
	expected.reverse()
	check(tools.cards.map(func(c): return c.tooltip_text) == expected, "Descending")
	tools.get_node("View/List").pressed.emit()
	tools.get_node("Filter/Pick").pressed.emit()
	tools.get_node("Picker").get_child(2).pressed.emit()
	check(tools.cards.filter(func(c): return c.visible).size() == 1, "Disabled only")
	tools.get_node("Save").pressed.emit()
	check(saved.get("View") == "list" and saved.get("Filter") == "disabled", "Save")
	tools.get_node("Reset").pressed.emit()
	check(grid.get_child_count() == expected.size() and grid.columns == 4, "Reset")
	for key in tools.CHOICES:
		for value in tools.CHOICES[key]:
			tools._set_choice(key, value)
	view.reset_drawer()
	check(is_equal_approx(toggle.position.x, 353.0), "Reopen menu")
	print("Overview failures: ", failed)
	quit(failed)
