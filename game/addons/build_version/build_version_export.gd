@tool
extends EditorExportPlugin
## Writes the build stamp into the package being exported: local build time, the short commit and a "+" when the
## working copy differs from it - two APKs from the same commit with different edits must not look alike.

## Where the stamp lives in the package; [VersionTag] reads it.
const STAMP_PATH: String = "res://build_version.txt"


func _get_name() -> String:
	return "BuildVersion"


func _export_begin(_features: PackedStringArray, _is_debug: bool, _path: String, _flags: int) -> void:
	var now := Time.get_datetime_dict_from_system()
	var stamp := "%04d-%02d-%02d %02d:%02d" % [now.year, now.month, now.day, now.hour, now.minute]
	var commit := _git(["rev-parse", "--short", "HEAD"])
	if commit != "":
		stamp += " · " + commit
		if _git(["status", "--porcelain", "--", "."]) != "":
			stamp += "+"
	add_file(STAMP_PATH, stamp.to_utf8_buffer(), false)


## The trimmed output of one git command in the project folder, or "" when git is missing or fails.
func _git(arguments: PackedStringArray) -> String:
	var output: Array = []
	var args := PackedStringArray(["-C", ProjectSettings.globalize_path("res://")])
	args.append_array(arguments)
	if OS.execute("git", args, output, true) != 0 or output.is_empty():
		return ""
	return str(output[0]).strip_edges()
