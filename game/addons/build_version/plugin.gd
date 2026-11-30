@tool
extends EditorPlugin
## Registers [BuildVersionExport]: an exported package carries when and from which commit it was built, so the phone
## shows which version is installed (see [VersionTag]).

var _export: EditorExportPlugin


func _enter_tree() -> void:
	_export = preload("res://addons/build_version/build_version_export.gd").new()
	add_export_plugin(_export)


func _exit_tree() -> void:
	remove_export_plugin(_export)
	_export = null
