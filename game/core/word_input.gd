class_name WordInput
extends RefCounted
## What the child has written in the writing mask so far, key by key (B-1159): letters, an accent waiting for its
## letter (´ then e gives é), backspace. In the letter boxes only letters count - space, apostrophe and hyphen are fixed
## by the boxes - and no more letters than there are boxes.

## The characters written so far.
var text: String = ""

## The accent key waiting for its letter, or "".
var pending: String = ""

## Letters only, as many as there are boxes; -1 for free writing.
var box_count: int = -1


## Applies one key of [KeyLayout].
func press(key: String) -> void:
	if key == KeyLayout.BACKSPACE:
		if pending != "":
			pending = ""
		elif text != "":
			text = text.left(-1)
		return
	if KeyLayout.is_accent(key):
		# The same accent twice takes it back, like a second tap on a dead key.
		pending = "" if pending == key else key
		return
	var c := " " if key == KeyLayout.SPACE else key
	if pending != "":
		var combined: Dictionary = KeyLayout.ACCENTS[pending]
		c = combined.get(c, c)
		pending = ""
	if box_count >= 0 and (not KeyLayout.is_letter(c) or text.length() >= box_count):
		return
	text += c


## Starts over (a new word, or a new help for the same word).
func clear() -> void:
	text = ""
	pending = ""


## [param written] as a copy is compared: lower case, single-spaced, no space at a slash, and only what a key of
## [KeyLayout] can type - the keyboard has no capitals, and a dot or digit in a word ("Mr. Bell") has no key at all.
static func comparable(written: String) -> String:
	var kept := ""
	for c: String in written.to_lower().replace("’", "'").split(""):
		if KeyLayout.is_letter(c) or c in [" ", "'", "-", "/", ","]:
			kept += c
	var words := kept.split(" ", false)
	return " ".join(words).replace(" /", "/").replace("/ ", "/")
