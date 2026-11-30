class_name KeyLayout
extends RefCounted
## The writing mask's split on-screen keyboard (B-1159 decision 9): one half for each thumb, laid out like the German
## keyboard the child knows (QWERTZ), with every letter of the language - a keyboard without some letters would give
## part of the word away and make free writing no harder than the letter help. French adds ç, œ and four accent keys
## that work like a typewriter's dead keys: ´ then e gives é. English and Latin need no more than letters, space,
## apostrophe and hyphen. Slash and comma stand on every keyboard: word-list entries carry them where no shorter form
## is accepted ("turn left/right", "all-star team/player"), and without the keys such a word could not be written from
## memory at all. Digits and other marks have no key - measured against the stock of 2026-11-30, nine of 1578 words
## need one.

## Deletes the last character (or a waiting accent).
const BACKSPACE := "⌫"

## Types a space.
const SPACE := "␣"

## What an accent key does to the letter after it. A letter it does not fit stays as it is.
const ACCENTS: Dictionary[String, Dictionary] = {
	"´": {"e": "é"},
	"`": {"a": "à", "e": "è", "u": "ù"},
	"^": {"a": "â", "e": "ê", "i": "î", "o": "ô", "u": "û"},
	"¨": {"e": "ë", "i": "ï", "u": "ü", "y": "ÿ"},
}

## The left thumb's rows, top to bottom.
var left: Array[PackedStringArray] = []

## The right thumb's rows, top to bottom.
var right: Array[PackedStringArray] = []

## The language the layout was made for ("en", "fr", "la").
var language: String = "en"


## The layout for a word of [param code] (the speech language of the run's tokens, e.g. "fr" or "fr-FR"); English for
## a language without a layout of its own, which also serves Latin.
static func for_language(code: String) -> KeyLayout:
	var layout := KeyLayout.new()
	var lang := code.get_slice("-", 0).to_lower()
	layout.language = lang if lang in ["en", "fr", "la"] else "en"
	var french := layout.language == "fr"
	layout.left = [
		PackedStringArray(["q", "w", "e", "r", "t"]),
		PackedStringArray(["a", "s", "d", "f", "g"]),
		PackedStringArray(["y", "x", "c", "v", "b"]),
		PackedStringArray(["´", "`", "^", "¨", "'", "-"] if french else ["'", "-"]),
	]
	layout.right = [
		PackedStringArray(["z", "u", "i", "o", "p"]),
		PackedStringArray(["h", "j", "k", "l", BACKSPACE]),
		PackedStringArray(["n", "m", "ç", "œ", SPACE] if french else ["n", "m", SPACE]),
		PackedStringArray(["/", ","]),
	]
	return layout


## Every key of both halves.
func keys() -> PackedStringArray:
	var all := PackedStringArray()
	for row: PackedStringArray in left + right:
		all.append_array(row)
	return all


## The most keys in one row of either half - what decides how wide a key can be.
func widest_row() -> int:
	var widest := 0
	for row: PackedStringArray in left + right:
		widest = maxi(widest, row.size())
	return widest


## Whether [param key] is an accent key that waits for the next letter.
static func is_accent(key: String) -> bool:
	return ACCENTS.has(key)


## Whether [param key] types a letter (not space, apostrophe, hyphen, an accent or backspace).
static func is_letter(key: String) -> bool:
	return key.length() == 1 and key.to_upper() != key.to_lower()


## The letter-box [param pattern] with [param typed] in its boxes, one character per underscore; the boxes still empty
## stay underscores. Every other character of the pattern is fixed by the solution and never typed.
static func fill(pattern: String, typed: String) -> String:
	var shown := ""
	var next := 0
	for c: String in pattern.split(""):
		if c == "_" and next < typed.length():
			shown += typed[next]
			next += 1
		else:
			shown += c
	return shown


## Number of boxes (underscores) in [param pattern].
static func boxes(pattern: String) -> int:
	return pattern.count("_")
