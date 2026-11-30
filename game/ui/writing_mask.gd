class_name WritingMask
extends ColorRect
## The writing mask that upgrades a tower (B-1159): the whole screen belongs to it while it is open. On top the meaning
## to write the learnt word for, the points of the round and what was written; below the split keyboard, one half for
## each thumb (decision 9). "Hilfe" swaps free writing for letter boxes and then for the word's letters to put in order
## - only before the answer, and each help brings fewer points. Every word of the tower is asked to the end (B-1245);
## the result says the points against the goal and which words were used up. The server asks, grades and keeps the
## round; the mask only shows it, so it never knows a word before the answer.
## A miss is copied out once before the round goes on: the word the server named as right has to be written exactly,
## "OK" checks it in the mask - no points, nothing sent - so a wrong spelling is never the last one the child wrote.

## The mask is done: [param succeeded] says whether the tower rose, [param tower] is the tower by the server's count
## afterwards (empty when the server could not be reached).
signal closed(succeeded: bool, tower: Dictionary)

const EASE_NEXT: Dictionary[String, String] = {"Free": "LetterBoxes", "LetterBoxes": "LetterScramble"}
const EASE_TEXT: Dictionary[String, String] = {"LetterBoxes": "Hilfe: Kästchen (3 Punkte)",
	"LetterScramble": "Hilfe: Buchstaben (1 Punkt)"}
const EASE_POINTS: Dictionary[String, int] = {"Free": 5, "LetterBoxes": 3, "LetterScramble": 1}
## How long the verdict of an answer stays before the next word.
const VERDICT_SECONDS: float = 1.2

var _server: TowerServer
var _run_id: int = 0
var _layout: KeyLayout
var _input: WordInput = WordInput.new()
var _tiles: LetterTiles = LetterTiles.new()
var _current: Dictionary = {}
var _state: Dictionary = {}
var _busy: bool = false
var _done: bool = false
## The right word of a miss while it is being copied out, else "".
var _copy: String = ""
## The round as the server holds it after the miss: shown once the copy is right.
var _after_copy: Dictionary = {}

var _points: Label
var _left: Label
var _prompt: Label
var _answer: Label
var _verdict: Label
var _ease: Button
var _submit: Button
var _cancel: Button
var _finish: Button
var _halves: Array[VBoxContainer] = []
var _tray: HBoxContainer
var _keys: Array[Button] = []


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	color = Color(UiKit.NIGHT, 0.96)
	mouse_filter = Control.MOUSE_FILTER_STOP
	var top := VBoxContainer.new()
	top.set_anchors_and_offsets_preset(Control.PRESET_TOP_WIDE)
	top.offset_left = 24
	top.offset_right = -24
	top.offset_top = 12
	top.alignment = BoxContainer.ALIGNMENT_BEGIN
	add_child(top)

	var header := HBoxContainer.new()
	header.add_theme_constant_override("separation", 24)
	top.add_child(header)
	var title := UiKit.caption("Turm verbessern")
	header.add_child(title)
	# Big enough to follow word by word while writing.
	_points = _big("", 38, UiKit.GOLD)
	header.add_child(_points)
	_left = UiKit.caption("")
	_left.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_left.horizontal_alignment = HORIZONTAL_ALIGNMENT_LEFT
	header.add_child(_left)
	_cancel = UiKit.button("Abbrechen", Color(0.55, 0.25, 0.2), 22)
	_cancel.custom_minimum_size = Vector2(170, 56)
	_cancel.pressed.connect(cancel)
	header.add_child(_cancel)

	_prompt = _big("", 46, Color.WHITE)
	top.add_child(_prompt)
	_answer = _big("", 54, UiKit.GOLD)
	top.add_child(_answer)
	_verdict = _big("", 28, Color.WHITE)
	top.add_child(_verdict)

	var actions := HBoxContainer.new()
	actions.alignment = BoxContainer.ALIGNMENT_CENTER
	actions.add_theme_constant_override("separation", 24)
	top.add_child(actions)
	_ease = UiKit.button("", Color(0.3, 0.4, 0.7), 22)
	_ease.custom_minimum_size = Vector2(300, 60)
	_ease.pressed.connect(_on_ease)
	actions.add_child(_ease)
	_submit = UiKit.button("Fertig", UiKit.GO, 26)
	_submit.custom_minimum_size = Vector2(200, 60)
	_submit.pressed.connect(_on_submit)
	actions.add_child(_submit)
	_finish = UiKit.button("Weiter", UiKit.GO, 26)
	_finish.custom_minimum_size = Vector2(220, 60)
	_finish.pressed.connect(_close)
	_finish.visible = false
	actions.add_child(_finish)

	_tray = HBoxContainer.new()
	_tray.set_anchors_and_offsets_preset(Control.PRESET_CENTER_BOTTOM)
	_tray.grow_horizontal = Control.GROW_DIRECTION_BOTH
	_tray.grow_vertical = Control.GROW_DIRECTION_BEGIN
	_tray.offset_bottom = -24
	_tray.add_theme_constant_override("separation", 10)
	_tray.visible = false
	add_child(_tray)
	resized.connect(_size_keys)


## Opens the round for the tower at [param slot] of run [param run_id]; [param language] picks the keyboard (the
## speech language of the run's words).
func open(server: TowerServer, run_id: int, slot: int, language: String) -> void:
	_server = server
	_run_id = run_id
	_layout = KeyLayout.for_language(language)
	_build_keyboard()
	_busy = true
	_show_busy()
	@warning_ignore("redundant_await")
	var started := await _server.start_upgrade(_run_id, slot)
	_busy = false
	if not started.ok:
		_end_with(started.error, {})
		return
	_show(started.data)


## Leaves the round (the "Abbrechen" button, the Android back button): nothing of it is kept, the tower keeps its words,
## and the try counts - the next one needs a new word for the tower (B-1245 decision 4).
func cancel() -> void:
	if _done:
		_close()
		return
	if _busy:
		return
	_busy = true
	_show_busy()
	@warning_ignore("redundant_await")
	var left := await _server.cancel_upgrade(_run_id)
	# A leave the server refused may be a round that is over already (its last reply got lost): its result counts.
	if not left.ok:
		@warning_ignore("redundant_await")
		left = await _server.upgrade(_run_id)
	_busy = false
	_finish_round(left.data if left.ok else _state)
	_close()


## Presses one key of the keyboard (also what the smoke runs call).
func press_key(key: String) -> void:
	if _busy or _done or _current.is_empty():
		return
	if _copy != "":
		_input.press(key)
	elif _ease_now() == "LetterScramble":
		if key == KeyLayout.BACKSPACE:
			_tiles.undo()
	else:
		_input.press(key)
	_refresh_answer()


## Places tile [param index] of the scramble help.
func press_tile(index: int) -> void:
	if _busy or _done or _copy != "" or _ease_now() != "LetterScramble":
		return
	_tiles.take(index)
	_refresh_answer()


## What would be sent as the answer right now: the written text, in the boxes' frame for a help.
func written() -> String:
	if _copy != "":
		return _input.text
	match _ease_now():
		"LetterBoxes":
			return KeyLayout.fill(_pattern(), _input.text).replace("_", "")
		"LetterScramble":
			return KeyLayout.fill(_pattern(), _tiles.text()).replace("_", "")
	return _input.text


# --- the round ----------------------------------------------------------------------------------------------------

func _show(state: Dictionary) -> void:
	_state = state
	_show_score(state)
	if state.get("succeeded") != null:
		_finish_round(state)
		return
	var current: Variant = state.get("current")
	if not current is Dictionary:
		_finish_round(state)
		return
	var next: Dictionary = current
	var new_word := _current.is_empty() or int(next.get("order", -1)) != int(_current.get("order", -2))
	_current = next
	if new_word or _ease_now() != "Free":
		_input.clear()
	var ease := _ease_now()
	_input.box_count = KeyLayout.boxes(_pattern()) if ease == "LetterBoxes" else -1
	var letters := PackedStringArray()
	for letter: Variant in (_current.get("letters") as Array if _current.get("letters") is Array else []):
		letters.append(str(letter))
	_tiles = LetterTiles.new(letters)
	_prompt.text = str(_current.get("prompt", ""))
	_verdict.text = "Schreib das Wort – frei gibt es %d Punkte." % EASE_POINTS["Free"] if ease == "Free" \
			else "Mit Hilfe gibt es %s." % _points_text(EASE_POINTS[ease])
	_verdict.add_theme_color_override("font_color", Color.WHITE)
	_ease.text = EASE_TEXT.get(EASE_NEXT.get(ease, ""), "")
	_ease.visible = _ease_possible()
	_submit.visible = true
	_submit.text = "Fertig"
	_show_ready()
	for half: VBoxContainer in _halves:
		half.visible = ease != "LetterScramble"
	_build_tray()
	_refresh_answer()


func _on_ease() -> void:
	if _busy or _done or _copy != "" or not _ease_possible():
		return
	_busy = true
	_show_busy()
	@warning_ignore("redundant_await")
	var eased := await _server.ease_upgrade(_run_id, int(_current.get("order", 0)), EASE_NEXT[_ease_now()])
	if not eased.ok:
		await _recover(eased.error)
		return
	_busy = false
	_show(eased.data)


func _on_submit() -> void:
	# The lock is taken before the first await: a second tap while the answer travels must not send it again.
	if _busy or _done or _current.is_empty():
		return
	if _copy != "":
		_check_copy()
		return
	_busy = true
	_show_busy()
	var given := written()
	@warning_ignore("redundant_await")
	var graded := await _server.answer_upgrade(_run_id, int(_current.get("order", 0)), given)
	if not graded.ok:
		await _recover(graded.error)
		return
	var correct: bool = graded.data.get("correct", false)
	var points := int(graded.data.get("pointsAwarded", 0))
	var expected := str(graded.data.get("expected", ""))
	var state: Variant = graded.data.get("state")
	var next: Dictionary = state if state is Dictionary else _state
	# The score moves with the answer, not only with the next word.
	_show_score(next)
	if not correct and expected != "":
		# The server sends the core to copy ("the tropics" for "the tropics (pl.)"); an older one only the entry.
		_start_copy(str(graded.data.get("copy", expected)), next)
		return
	_answer.text = _spaced(expected)
	_verdict.text = "Richtig! +%d" % points if correct else "Leider falsch – richtig ist: %s" % expected
	_verdict.add_theme_color_override("font_color", Color(0.5, 1.0, 0.55) if correct else Color(1.0, 0.55, 0.45))
	if is_inside_tree():
		await get_tree().create_timer(VERDICT_SECONDS).timeout
	_busy = false
	_show(next)


## After a miss: the word's core stands on top and the keyboard is free writing, whatever help the word had. The
## word list's explanations ("(pl.)", "sth.") are not copied - the keyboard has no brackets, and they are not the word.
func _start_copy(core: String, next: Dictionary) -> void:
	_copy = core
	_after_copy = next
	_input.clear()
	_input.box_count = -1
	_prompt.text = "Schreib ab: %s" % core
	_verdict.text = "Leider falsch – schreib das Wort einmal richtig ab."
	_verdict.add_theme_color_override("font_color", Color(1.0, 0.55, 0.45))
	_ease.visible = false
	_tray.visible = false
	for half: VBoxContainer in _halves:
		half.visible = true
	_submit.text = "OK"
	_busy = false
	_show_ready()
	_refresh_answer()


## "OK" while copying: only the right word lets the round go on - compared as [method WordInput.comparable] does, so
## letter case, spacing and a mark the keyboard has no key for do not stop it.
func _check_copy() -> void:
	if WordInput.comparable(_input.text) != WordInput.comparable(_copy):
		_verdict.text = "Noch nicht gleich – schau genau: %s" % _copy
		return
	_copy = ""
	_show(_after_copy)


## A call of the round failed. The server may have taken it all the same - the reply got lost on the way - and then asks
## the next word already, or the round is over: every retry with the old word would be refused. So the round is read
## again and shown as the server holds it; only when it still stands where the mask does, the failure is shown.
func _recover(message: String) -> void:
	@warning_ignore("redundant_await")
	var held := await _server.upgrade(_run_id)
	_busy = false
	if held.ok and _moved_on(held.data):
		_show(held.data)
		return
	_verdict.text = message
	_show_ready()


## Whether the server's round is past what the mask shows: over, another word, or another help for the same word.
func _moved_on(state: Dictionary) -> bool:
	var current: Variant = state.get("current")
	if state.get("succeeded") != null or not current is Dictionary:
		return true
	var asked: Dictionary = current
	return int(asked.get("order", -1)) != int(_current.get("order", -2)) or str(asked.get("ease", "Free")) != _ease_now()


func _finish_round(state: Dictionary) -> void:
	_done = true
	_state = state
	var succeeded: bool = state.get("succeeded", false) == true
	var tower: Dictionary = state.get("tower") if state.get("tower") is Dictionary else {}
	var points := "%d von %d Punkten" % [int(state.get("points", 0)), int(state.get("pointsNeeded", 20))]
	if succeeded:
		_prompt.text = "Turm verbessert! Stufe %d" % int(tower.get("level", 2))
		var kept := int(tower.get("words", 0))
		_verdict.text = "%s – %s verbraucht%s" % [points, _words_text(int(state.get("wordsUsed", 0))),
				", %s" % ("1 bleibt" if kept == 1 else "%d bleiben" % kept) if kept > 0 else ""]
	else:
		_prompt.text = "Nicht geschafft – der Turm behält seine Wörter."
		_verdict.text = "%s – kein Wort verbraucht\nEin neues Wort schaltet den nächsten Versuch frei." % points
	_answer.text = ""
	_verdict.add_theme_color_override("font_color", UiKit.GOLD)
	_end_buttons()


func _end_with(message: String, state: Dictionary) -> void:
	_done = true
	_state = state
	_prompt.text = message
	_answer.text = ""
	_verdict.text = ""
	_end_buttons()


func _end_buttons() -> void:
	_ease.visible = false
	_submit.visible = false
	_cancel.visible = false
	_finish.visible = true
	_tray.visible = false
	for half: VBoxContainer in _halves:
		half.visible = false


func _close() -> void:
	var tower: Dictionary = _state.get("tower") if _state.get("tower") is Dictionary else {}
	closed.emit(_state.get("succeeded", false) == true, tower)
	queue_free()


# --- what the mask shows ------------------------------------------------------------------------------------------

func _ease_now() -> String:
	return str(_current.get("ease", "Free"))


func _pattern() -> String:
	var pattern: Variant = _current.get("pattern")
	if pattern is String:
		return pattern
	# A scramble of one word has no pattern: one box per tile.
	return "_".repeat((_current.get("letters") as Array).size()) if _current.get("letters") is Array else ""


func _ease_possible() -> bool:
	var next: String = EASE_NEXT.get(_ease_now(), "")
	return next != "" and (next != "LetterScramble" or _current.get("scramblable", false) == true)


func _show_score(state: Dictionary) -> void:
	_points.text = "Punkte %d / %d" % [int(state.get("points", 0)), int(state.get("pointsNeeded", 20))]
	_left.text = "noch %s" % _words_text(int(state.get("wordsLeft", 0)))


func _refresh_answer() -> void:
	if _copy != "":
		_answer.text = (_input.text if _input.text != "" else " ") + _pending()
		return
	match _ease_now():
		"LetterBoxes":
			_answer.text = _spaced(KeyLayout.fill(_pattern(), _input.text)) + _pending()
		"LetterScramble":
			_answer.text = _spaced(KeyLayout.fill(_pattern(), _tiles.text()))
			for i: int in _tray.get_child_count() - 1:
				(_tray.get_child(i) as Button).disabled = _tiles.used(i)
		_:
			_answer.text = (_input.text if _input.text != "" else " ") + _pending()


func _pending() -> String:
	return "  (%s)" % _input.pending if _input.pending != "" else ""


static func _words_text(words: int) -> String:
	return "1 Wort" if words == 1 else "%d Wörter" % words


static func _points_text(points: int) -> String:
	return "1 Punkt" if points == 1 else "%d Punkte" % points


## Letters in boxes read better apart: "é c o _ _".
static func _spaced(text: String) -> String:
	return " ".join(text.split(""))


func _show_busy() -> void:
	_submit.disabled = true
	_ease.disabled = true
	_cancel.disabled = true


func _show_ready() -> void:
	_submit.disabled = false
	_ease.disabled = false
	_cancel.disabled = false


static func _big(text: String, font_size: int, tint: Color) -> Label:
	var label := Label.new()
	label.text = text
	label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	label.add_theme_font_size_override("font_size", font_size)
	label.add_theme_color_override("font_color", tint)
	label.add_theme_color_override("font_outline_color", Color.BLACK)
	label.add_theme_constant_override("outline_size", 8)
	return label


# --- keyboard -----------------------------------------------------------------------------------------------------

func _build_keyboard() -> void:
	for side: int in 2:
		var half := VBoxContainer.new()
		half.add_theme_constant_override("separation", 8)
		half.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_LEFT if side == 0 else Control.PRESET_BOTTOM_RIGHT)
		half.grow_vertical = Control.GROW_DIRECTION_BEGIN
		half.grow_horizontal = Control.GROW_DIRECTION_END if side == 0 else Control.GROW_DIRECTION_BEGIN
		half.offset_left = 16 if side == 0 else 0
		half.offset_right = 0 if side == 0 else -16
		half.offset_bottom = -16
		var rows: Array[PackedStringArray] = _layout.left if side == 0 else _layout.right
		for row: PackedStringArray in rows:
			var line := HBoxContainer.new()
			line.add_theme_constant_override("separation", 8)
			line.alignment = BoxContainer.ALIGNMENT_BEGIN if side == 0 else BoxContainer.ALIGNMENT_END
			for key: String in row:
				var button := UiKit.button(key, Color(0.22, 0.26, 0.38), 34)
				button.pressed.connect(press_key.bind(key))
				_keys.append(button)
				line.add_child(button)
			half.add_child(line)
		_halves.append(half)
		add_child(half)
	_size_keys()


func _build_tray() -> void:
	for child: Node in _tray.get_children():
		child.queue_free()
		_tray.remove_child(child)
	_tray.visible = _ease_now() == "LetterScramble"
	if not _tray.visible:
		return
	var edge := _key_edge()
	for i: int in _tiles.tiles.size():
		var tile := UiKit.button(_tiles.tiles[i], UiKit.GOLD.darkened(0.35), 34)
		tile.custom_minimum_size = Vector2(edge, edge)
		tile.pressed.connect(press_tile.bind(i))
		_tray.add_child(tile)
	var back := UiKit.button(KeyLayout.BACKSPACE, Color(0.22, 0.26, 0.38), 34)
	back.custom_minimum_size = Vector2(edge, edge)
	back.pressed.connect(press_key.bind(KeyLayout.BACKSPACE))
	_tray.add_child(back)


## One key's edge: as big as both halves allow side by side with a gap in the middle, and four rows under the text.
func _key_edge() -> float:
	var widest := _layout.widest_row() if _layout != null else 6
	var by_width := (size.x * 0.44) / widest - 8.0
	var by_height := (size.y * 0.52) / 4.0 - 8.0
	return clampf(minf(by_width, by_height), 48.0, 150.0)


func _size_keys() -> void:
	var edge := _key_edge()
	for key: Button in _keys:
		key.custom_minimum_size = Vector2(edge, edge)
