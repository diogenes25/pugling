class_name VersionTag
extends CanvasLayer
## The installed version, small in the bottom left corner above every screen, the level and the writing mask: build
## time and commit of the export (res://build_version.txt, written by addons/build_version). A game run from the
## project folder has no stamp and says so.

const STAMP_PATH: String = "res://build_version.txt"

## The text shown, for tests.
var text: String = ""


func _ready() -> void:
	# Above the level's own canvas layers, so the tag is never covered.
	layer = 100
	text = "Version " + stamp()
	var label := Label.new()
	label.text = text
	label.mouse_filter = Control.MOUSE_FILTER_IGNORE
	label.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_LEFT)
	label.grow_vertical = Control.GROW_DIRECTION_BEGIN
	label.offset_left = 8
	label.offset_bottom = -4
	label.add_theme_font_size_override("font_size", 16)
	label.add_theme_color_override("font_color", Color(1, 1, 1, 0.55))
	label.add_theme_color_override("font_outline_color", Color(0, 0, 0, 0.55))
	label.add_theme_constant_override("outline_size", 4)
	add_child(label)


## The build stamp of this package, or "Entwicklung" outside an export.
static func stamp() -> String:
	if not FileAccess.file_exists(STAMP_PATH):
		return "Entwicklung"
	var read := FileAccess.get_file_as_string(STAMP_PATH).strip_edges()
	return read if read != "" else "Entwicklung"
