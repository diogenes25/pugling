extends Node
## Smoke run of the writing mask (B-1159) on a [FakeApi]: presses the keys a child presses and checks what the mask
## shows and sends. A round with every help (an accent from the dead keys, letter boxes, the scrambled letters) and two
## misses that runs to its last word and fails short of 20 (B-1245), a double tap on "Fertig" that must send once, a passed
## round that uses up only the words written from memory, a tower without enough words, the wait for a new word after a
## failed or left round, and the keyboard per language. Exit code 0 only when every expectation held.
## Run: godot --headless --path . res://tests/smoke_writing.tscn
## With a window and "-- --shots=<folder>" it also saves a picture of the mask in each help.

const WATCHDOG_SECONDS: float = 120.0

var _fake := FakeApi.new()
var _mask: WritingMask
var _failed: int = 0
var _closed: Array[Dictionary] = []
## The mask lives on a canvas layer like in the level (level.tscn "Ui"): under a plain node its anchors find no frame.
var _ui := CanvasLayer.new()
var _errors := ErrorCount.new()


## Counts the errors the engine logs: a script error aborts a step before its checks, which would otherwise end the
## run green with "0 Abweichungen" (seen on the first run of this smoke).
class ErrorCount:
	extends Logger

	## Errors logged so far.
	var errors: int = 0

	func _log_error(_function: String, _file: String, _line: int, _code: String, _rationale: String, _editor_notify: bool,
			_error_type: int, _script_backtraces: Array[ScriptBacktrace]) -> void:
		errors += 1

	func _log_message(_message: String, _error: bool) -> void:
		pass


func _ready() -> void:
	get_tree().create_timer(WATCHDOG_SECONDS, true, false, true).timeout.connect(_give_up)
	OS.add_logger(_errors)
	Engine.time_scale = 4.0
	add_child(_fake)
	add_child(_ui)

	await _every_help()
	await _double_tap_and_pass()
	await _not_ready()
	await _waits_for_new_word()
	await _leave()
	await _lost_replies()
	await _keyboards()
	await _copies_the_core()

	_check(_errors.errors == 0, "die Engine meldet keine Fehler (%d)" % _errors.errors)
	Log.line("schreiben fertig, %d Abweichungen" % _failed)
	get_tree().quit(1 if _failed > 0 else 0)


# --- scenarios ---------------------------------------------------------------------------------------------------

## Seven words at tower 0, which stands on level 2 and so needs four words and 20 points (B-1622): école free with the dead key, "to go" and ice-cream in boxes (ice-cream cannot be
## scrambled), dog from the tiles, then a miss: 12 points with two words left can no longer reach 20, and the round still
## asks both (B-1245 decision 2). cat right and a last miss end it at 17.
func _every_help() -> void:
	_fake.slot_levels[0] = 1
	_fake.slot_words[0] = 7
	await _open(0, "fr")
	_expect("start", ["Turm verbessern", "Punkte 0 / 20", "noch 7 Wörter", "Schule", "[Hilfe: Kästchen (3 Punkte)]", "[Fertig]", "[Abbrechen]"])
	_check(not _mask.written().contains("é"), "die Maske kennt das Wort vor der Antwort nicht")
	for key: String in ["´", "e", "c", "o", "l", "e"]:
		_key(key)
	_check(_mask.written() == "école", "Akzent-Taste vor e gibt é (%s)" % _mask.written())
	await UiDriver.shot(get_tree(), "schreiben-1-frei")
	await _submit()
	_expect("nach école", ["Punkte 5 / 20", "gehen"])

	_press("Hilfe: Kästchen")
	await _frames(4)
	_expect("kästchen", ["_ _   _ _", "[Hilfe: Buchstaben (1 Punkt)]", "Mit Hilfe gibt es 3 Punkte."])
	for key: String in ["t", "o", KeyLayout.SPACE, "g", "o", "x"]:
		_key(key)
	# Red if a space typed by hand took a box: "to go" would shift to "to  g".
	_check(_mask.written() == "to go", "Kästchen nehmen nur Buchstaben, so viele wie Kästchen (%s)" % _mask.written())
	await UiDriver.shot(get_tree(), "schreiben-2-kaestchen")
	await _submit()
	_expect("nach to go", ["Punkte 8 / 20", "Eis"])

	_press("Hilfe: Kästchen")
	await _frames(4)
	_check(UiDriver.find_button(_mask, "Hilfe: Buchstaben") == null, "ice-cream lässt sich nicht mischen: keine Buchstaben-Hilfe")
	for key: String in ["i", "c", "e", "c", "r", "e", "a", "m"]:
		_key(key)
	_check(_mask.written() == "ice-cream", "der Bindestrich steht fest im Kästchen-Muster (%s)" % _mask.written())
	await _submit()
	_expect("nach ice-cream", ["Punkte 11 / 20", "Hund"])

	_press("Hilfe: Kästchen")
	await _frames(4)
	_press("Hilfe: Buchstaben")
	await _frames(4)
	_check(_key_button("q") == null, "bei den Buchstaben ist die Tastatur weg")
	await UiDriver.shot(get_tree(), "schreiben-3-buchstaben")
	for index: int in [2, 1, 1, 0]:
		_mask.press_tile(index)
	_check(_mask.written() == "dog", "Buchstaben-Kacheln werden je einmal gelegt (%s)" % _mask.written())
	await _submit()
	_expect("nach dog", ["Punkte 12 / 20", "Haus"])

	for key: String in ["h", "o", "s", "e"]:
		_key(key)
	await _submit()
	# Red without the copy step: the mask would be on "Katze" already and the misspelling the last thing written.
	_expect("abschreiben", ["Schreib ab: house", "schreib das Wort einmal richtig ab", "[OK]", "Punkte 12 / 20"])
	_check(UiDriver.find_button(_mask, "Hilfe") == null, "beim Abschreiben gibt es keine Hilfe")
	for key: String in ["h", "o", "u", "s"]:
		_key(key)
	_press("OK")
	await _frames(2)
	# Red if "OK" let a wrong copy through.
	_expect("falsch abgeschrieben", ["Schreib ab: house", "Noch nicht gleich – schau genau: house"])
	_key("e")
	_press("OK")
	await _frames(2)
	_check(_fake.upgrade_answers.size() == 5, "Abschreiben sendet nichts (%s)" % [_fake.upgrade_answers])
	# Red if the round still ended once 20 was out of reach (B-1159): two words would go unpractised.
	_expect("nach dem fehler geht es weiter", ["Punkte 12 / 20", "noch 2 Wörter", "Katze", "[Fertig]"])
	for key: String in ["c", "a", "t"]:
		_key(key)
	_press("Fertig")
	await _frames(4)
	# Red if the score waited for the verdict to pass: the child would see the old points under "Richtig! +5".
	_expect("punkte sofort", ["Richtig! +5", "Punkte 17 / 20"])
	await _settle()
	_expect("nach cat", ["Punkte 17 / 20", "Baum"])
	for key: String in ["t", "r", "e"]:
		_key(key)
	await _submit()
	# The last word missed: it is copied out before the result.
	_expect("letztes wort abschreiben", ["Schreib ab: tree", "[OK]"])
	for key: String in ["t", "r", "e", "e"]:
		_key(key)
	_press("OK")
	await _frames(2)
	_expect("nicht geschafft", ["Nicht geschafft – der Turm behält seine Wörter.",
			"17 von 20 Punkten – kein Wort verbraucht", "Ein neues Wort schaltet den nächsten Versuch frei.", "[Weiter]"])
	await UiDriver.shot(get_tree(), "schreiben-4-nicht-geschafft")
	_check(_fake.upgrade_answers == (["0:école", "1:to go", "2:ice-cream", "3:dog", "4:hose", "5:cat", "6:tre"] as Array[String]),
			"gesendet: %s" % [_fake.upgrade_answers])
	_check(_fake.slot_words[0] == 7, "ein Fehlschlag verbraucht kein Wort")
	_press("Weiter")
	await _frames(2)
	_check(_closed.size() == 1 and _closed[0]["succeeded"] == false, "Weiter schließt die Maske ohne Erfolg")


## Five words at tower 1, on level 2 like tower 0 (20 points): a double tap on "Fertig" sends one answer; four free words and house in boxes make 23 and
## pass the round, which uses up the four free words and keeps house (B-1245 decision 5).
func _double_tap_and_pass() -> void:
	_fake.slot_levels[1] = 1
	_fake.slot_words[1] = 5
	_fake.upgrade_answers.clear()
	await _open(1, "fr")
	for key: String in ["´", "e", "c", "o", "l", "e"]:
		_key(key)
	# Two touches can land in one frame, before the greyed-out button is drawn: they reach the handler past "disabled",
	# so they are fired directly here - the lock inside the mask is what must hold.
	var submit := UiDriver.find_button(_mask, "Fertig")
	submit.pressed.emit()
	submit.pressed.emit()
	await _frames(2)
	submit.pressed.emit()
	await _settle()
	# Red without the lock taken before the first await: the second tap would grade "école" against the next word.
	_check(_fake.upgrade_answers.size() == 1, "ein Doppeltipp sendet einmal (%s)" % [_fake.upgrade_answers])
	for word: Array in [["t", "o", KeyLayout.SPACE, "g", "o"], ["i", "c", "e", "-", "c", "r", "e", "a", "m"], ["d", "o", "g"]]:
		for key: String in word:
			_key(key)
		await _submit()
	# Red if the round passed at 20 before the last word: house would go unpractised.
	_expect("ziel erreicht, ein wort noch", ["Punkte 20 / 20", "Haus", "[Fertig]"])
	_press("Hilfe: Kästchen")
	await _frames(4)
	for key: String in ["h", "o", "u", "s", "e"]:
		_key(key)
	await _submit()
	_expect("geschafft", ["Turm verbessert! Stufe 3", "23 von 20 Punkten – 4 Wörter verbraucht, 1 bleibt", "[Weiter]"])
	_check(_fake.slot_words[1] == 1, "nur die frei geschriebenen Wörter sind verbraucht (%d bleiben)" % _fake.slot_words[1])
	await UiDriver.shot(get_tree(), "schreiben-5-geschafft")
	_press("Weiter")
	await _frames(2)
	_check(_closed.back()["succeeded"] == true and int(_closed.back()["tower"].get("level", 0)) == 3,
			"die Maske meldet den Turm auf Stufe 3")


func _not_ready() -> void:
	# Level 1 needs three words (B-1622): two are too few.
	_fake.slot_words[2] = 2
	await _open(2, "en")
	_expect("zu wenig wörter", ["Dieser Turm braucht erst noch mehr Wörter.", "[Weiter]"])
	_press("Weiter")
	await _frames(2)
	_check(_closed.back()["succeeded"] == false, "ohne Runde kein Erfolg")


## Tower 0 failed in the first scenario with its seven words: it waits for a new word, and the eighth opens the round.
func _waits_for_new_word() -> void:
	await _open(0, "fr")
	# Red without the wait: the same words could be retried at once.
	_expect("wartet auf ein neues wort", ["Dieser Turm hatte schon seinen Versuch – ein neues Wort für ihn schaltet den nächsten frei.", "[Weiter]"])
	_press("Weiter")
	await _frames(2)
	_fake.slot_words[0] = 8
	await _open(0, "fr")
	_expect("neues wort, neuer versuch", ["Punkte 0 / 20", "noch 8 Wörter"])
	_press("Abbrechen")
	await _settle()


func _leave() -> void:
	_fake.slot_words[3] = 5
	await _open(3, "en")
	_key("d")
	_press("Abbrechen")
	await _settle()
	_check(_closed.back()["succeeded"] == false and not is_instance_valid(_mask), "Abbrechen schließt die Maske ohne Erfolg")
	_check(_fake.slot_words[3] == 5, "der Turm behält seine Wörter")
	# Leaving counts as the try (B-1245 decision 4).
	await _open(3, "en")
	_expect("abbrechen zählt als versuch", ["Dieser Turm hatte schon seinen Versuch – ein neues Wort für ihn schaltet den nächsten frei."])
	_press("Weiter")
	await _frames(2)


## English has no accent keys, French has them; the keys are big enough for a thumb on the 1280x720 frame.
func _keyboards() -> void:
	_fake.slot_words[4] = 5
	await _open(4, "en")
	_check(_key_button("´") == null and _key_button("ç") == null, "Englisch ohne Akzent-Tasten")
	var key := _key_button("q")
	_check(key != null and key.size.x >= 80.0, "eine Taste ist mindestens 80 px breit (%s)" % [key.size if key != null else "-"])
	# Both halves keep a gap in the middle: the left half ends left of the screen's centre, the right one starts right of it.
	var left := _key_button("t")
	var right := _key_button("z")
	var middle := _mask.size.x / 2.0
	_check(left != null and right != null and left.get_global_rect().end.x < middle and right.get_global_rect().position.x > middle,
			"die Tastatur ist geteilt, links und rechts je eine Hälfte")
	await UiDriver.shot(get_tree(), "schreiben-6-englisch")
	_press("Abbrechen")
	await _settle()


## Four words at the sixth tower place, and the reply to the first and to the last answer gets lost on the way: the
## server graded both. The mask reads the round again and goes on with the word the server asks - and takes the result
## of a round that ended with the lost reply.
func _lost_replies() -> void:
	_fake.slot_words[5] = 4
	_fake.upgrade_answers.clear()
	await _open(5, "fr")
	# A level-1 tower plays for 15: three words from memory (B-1622). Red if the mask kept a fixed goal.
	_expect("stufe 1 spielt um 15", ["Punkte 0 / 15", "noch 4 Wörter"])
	for key: String in ["´", "e", "c", "o", "l", "e"]:
		_key(key)
	_fake.lose_next_answer = true
	await _submit()
	# Red without the reload: the mask would stay on "Schule" and every further answer would be refused as stale.
	_expect("verlorene antwort", ["gehen"])
	for word: Array in [["t", "o", KeyLayout.SPACE, "g", "o"], ["i", "c", "e", "-", "c", "r", "e", "a", "m"]]:
		for key: String in word:
			_key(key)
		await _submit()
	for key: String in ["d", "o", "g"]:
		_key(key)
	_fake.lose_next_answer = true
	await _submit()
	_check(_fake.upgrade_answers == (["0:école", "1:to go", "2:ice-cream", "3:dog"] as Array[String]),
			"jedes Wort wird einmal gesendet (%s)" % [_fake.upgrade_answers])
	# Red if the lost last reply left the mask open on "dog", or closed it with the state from before the answer.
	_expect("verlorene letzte antwort", ["Turm verbessert! Stufe 2"])
	_press("Weiter")
	await _frames(2)
	_check(_closed.back()["succeeded"] == true and int(_closed.back()["tower"].get("level", 0)) == 2,
			"die Maske meldet den Erfolg der Runde, deren letzte Antwort verloren ging")


## A missed word-list entry with an explanation: "the tropics (pl.)" is copied as "the tropics" - the keyboard has no
## brackets, so without the core the round would hang on a word the child cannot copy.
func _copies_the_core() -> void:
	_fake.upgrade_words = [["Tropen", "the tropics (pl.)"]]
	_fake.slot_words[6] = 4
	await _open(6, "en")
	_key("x")
	await _submit()
	# Red if the mask asked for the whole entry: the prompt would carry "(pl.)".
	_expect("abschreiben mit erklärung", ["Schreib ab: the tropics", "[OK]"])
	_check(not " ".join(UiDriver.texts(_mask)).contains("Schreib ab: the tropics (pl.)"), "die Erklärung wird nicht abgeschrieben")
	for key: String in ["t", "h", "e", KeyLayout.SPACE, "t", "r", "o", "p", "i", "c", "s"]:
		_key(key)
	_press("OK")
	await _frames(2)
	# Red if the copy were compared with the whole entry: "Noch nicht gleich" instead of the next word.
	_expect("kern abgeschrieben", ["Tropen", "noch 3 Wörter", "[Fertig]"])
	_fake.upgrade_words = FakeApi.UPGRADE_WORDS.duplicate()
	_press("Abbrechen")
	await _settle()


# --- plumbing ----------------------------------------------------------------------------------------------------

func _open(slot: int, language: String) -> void:
	_mask = WritingMask.new()
	_mask.closed.connect(func(succeeded: bool, tower: Dictionary) -> void:
		_closed.append({"succeeded": succeeded, "tower": tower}))
	_ui.add_child(_mask)
	_mask.open(_fake, 1, slot, language)
	await _settle()


## The visible key labelled exactly [param key]: "t" must not find "Fertig".
func _key_button(key: String) -> Button:
	for node: Node in _mask.find_children("*", "Button", true, false):
		var button := node as Button
		if button.is_visible_in_tree() and button.text == key:
			return button
	return null


func _key(key: String) -> void:
	var button := _key_button(key)
	_check(button != null and not button.disabled, "Taste „%s“ ist da und frei" % key)
	if button != null and not button.disabled:
		button.pressed.emit()


func _submit() -> void:
	_press("Fertig")
	await _settle()


## Long enough for the server's answer and the verdict to pass.
func _settle() -> void:
	await get_tree().create_timer(WritingMask.VERDICT_SECONDS + 0.3).timeout
	await _frames(2)


func _frames(count: int) -> void:
	for i: int in count:
		await get_tree().process_frame


## Presses a button the way a thumb can: a disabled one does not react (UiDriver.press would fire it anyway - so a mask
## whose buttons stayed greyed out passed this smoke once).
func _press(text: String) -> void:
	var button := UiDriver.find_button(_mask, text) if is_instance_valid(_mask) else null
	_check(button != null and not button.disabled, "Knopf „%s“ ist da und frei" % text)
	if button != null and not button.disabled:
		button.pressed.emit()


func _expect(screen: String, wanted: Array[String]) -> void:
	var all := " | ".join(UiDriver.texts(_mask)) if is_instance_valid(_mask) else ""
	Log.line("schreiben %s: %s" % [screen, all])
	for text: String in wanted:
		_check(all.contains(text), "%s zeigt „%s“" % [screen, text])


func _check(condition: bool, what: String) -> void:
	if not condition:
		_failed += 1
		Log.line("schreiben ABWEICHUNG: %s" % what)


func _give_up() -> void:
	Log.line("schreiben ABBRUCH: Zeit abgelaufen")
	get_tree().quit(1)
