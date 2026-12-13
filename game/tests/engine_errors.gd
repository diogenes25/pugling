class_name EngineErrors
extends Logger
## Counts the errors the engine logs while a smoke run plays. A script error aborts a step before its checks, and an
## engine error (a renderer complaint, a null resource) stops nothing at all - both would otherwise end the run green
## with "0 Abweichungen" (Sprint 203: a probe that did not compile ran green; B-1627: smoke_screens logged
## 'Parameter "material" is null' and passed). Every smoke registers one with OS.add_logger and checks it at the end.

## Errors logged so far.
var errors: int = 0


func _log_error(_function: String, _file: String, _line: int, _code: String, _rationale: String, _editor_notify: bool,
		_error_type: int, _script_backtraces: Array[ScriptBacktrace]) -> void:
	errors += 1


func _log_message(_message: String, _error: bool) -> void:
	pass
