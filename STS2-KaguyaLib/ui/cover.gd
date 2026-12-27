@tool
extends TextureRect

## Leave blank to discover sibling Godot projects with kaguya.data/kaguya-config.json.
@export_global_dir var preview_project := "":
	set(value):
		preview_project = value
		_update_preview()
## Optional mod ID within the selected folder or among sibling projects.
@export var preview_mod_id := "":
	set(value):
		preview_mod_id = value
		_update_preview()
@export_tool_button("刷新项目封面") var refresh_cover = _update_preview

var _preview: Texture2D

func _ready() -> void:
	if Engine.is_editor_hint():
		_update_preview()

func _update_preview() -> void:
	if not Engine.is_editor_hint() or not is_inside_tree():
		return
	var projects := discover()
	_preview = load_cover(projects[0]) if not projects.is_empty() else null
	for path in ["%PreviewIcon/Icon", "%PreviewCard/Icon"]:
		var icon := get_node_or_null(path) as TextureRect
		if icon:
			var draw_icon := _draw_preview_icon.bind(icon)
			if not icon.draw.is_connected(draw_icon):
				icon.draw.connect(draw_icon)
			icon.queue_redraw()
	queue_redraw()
	update_configuration_warnings()

func _get_configuration_warnings() -> PackedStringArray:
	if _preview == null:
		return ["未找到封面。请选择含 kaguya.data 的项目目录，或填写模组 ID。"]
	return []

# Draw transient editor data without serializing external files into the scene.
func _draw_preview_icon(icon: TextureRect) -> void:
	if icon and _preview:
		_draw_image(icon)

func _draw() -> void:
	if not Engine.is_editor_hint():
		return
	if _preview == null:
		draw_string(ThemeDB.fallback_font, Vector2(0, size.y / 2), "mod_image.png ?", HORIZONTAL_ALIGNMENT_CENTER, size.x, 26)
		return
	_draw_image(self)

func _draw_image(target: TextureRect) -> void:
	var image_size := _preview.get_size()
	var scaled := image_size * minf(target.size.x / image_size.x, target.size.y / image_size.y)
	target.draw_texture_rect(_preview, Rect2((target.size - scaled) / 2, scaled), false)

func _json(path: String) -> Dictionary:
	if not FileAccess.file_exists(path):
		return {}
	var parser := JSON.new()
	if parser.parse(FileAccess.get_file_as_string(path).trim_prefix("\uFEFF")) == OK and parser.data is Dictionary:
		return parser.data
	return {}

# Only called by the editor / F6 preview. Game code uses the loaded mods and their PCKs.
func discover() -> Array[Dictionary]:
	var base := ProjectSettings.globalize_path("res://").trim_suffix("/").get_base_dir()
	var folders := PackedStringArray()
	if preview_project.is_empty():
		for folder in DirAccess.get_directories_at(base):
			var path := base.path_join(folder)
			if FileAccess.file_exists(path.path_join("project.godot")):
				folders.append(path)
	else:
		folders.append(preview_project)
	var projects: Array[Dictionary] = []
	for path in folders:
		var config := _json(path.path_join("kaguya.data/kaguya-config.json"))
		var id := str(config.get("modId", ""))
		if preview_project.is_empty() and config.get("schema") != "kaguya-mod":
			continue
		if not preview_project.is_empty() and id.is_empty():
			id = preview_mod_id if not preview_mod_id.is_empty() else path.get_file()
		if id.is_empty() or not id.is_valid_filename() or (not preview_mod_id.is_empty() and preview_mod_id != id):
			continue
		var file := path.path_join(id).path_join("mod_image.png")
		if not FileAccess.file_exists(file):
			file = path.path_join("mod_image.png")
		var manifest := _json(path.path_join(id + ".json"))
		projects.append({"id": id, "file": file, "config": config, "manifest": manifest})
	projects.sort_custom(func(a, b): return a.config.has("modes") and not b.config.has("modes"))
	return projects

func load_cover(project: Dictionary) -> Texture2D:
	if not FileAccess.file_exists(project.file):
		return null
	var image := Image.load_from_file(project.file)
	if image == null or image.is_empty():
		return null
	image.generate_mipmaps()
	return ImageTexture.create_from_image(image)
