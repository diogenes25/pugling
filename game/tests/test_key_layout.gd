extends TestSuite
## The writing mask's keyboard and input (B-1159 decision 9): every letter of the language on two thumb halves, accents
## as dead keys in French only, letter boxes that take letters only, and the scramble tiles.

const ALPHABET := "abcdefghijklmnopqrstuvwxyz"


func _letters(layout: KeyLayout) -> PackedStringArray:
	var found := PackedStringArray()
	for key: String in layout.keys():
		if KeyLayout.is_letter(key):
			found.append(key)
	return found


func test_english_and_latin_carry_every_letter_and_no_accent() -> void:
	for code: String in ["en", "la"]:
		var layout := KeyLayout.for_language(code)
		var letters := _letters(layout)
		# Red if a letter were missing: the keyboard would give away which letters the word does not have.
		for c: String in ALPHABET.split(""):
			check(letters.has(c), "%s to have the key %s" % [code, c])
		equal(26, letters.size())
		check(not layout.keys().has("´"), "%s to have no accent keys" % code)
		for key: String in ["'", "-", KeyLayout.SPACE, KeyLayout.BACKSPACE]:
			check(layout.keys().has(key), "%s to have the key %s" % [code, key])


## Red if slash or comma lost its key: "turn left/right" has no accepted form without the slash, so the word could
## not be written from memory on any keyboard.
func test_every_keyboard_writes_slash_and_comma_in_free_writing_only() -> void:
	for code: String in ["en", "fr", "la"]:
		var layout := KeyLayout.for_language(code)
		for key: String in ["/", ","]:
			check(layout.keys().has(key), "%s to have the key %s" % [code, key])
	var free := WordInput.new()
	for key: String in ["l", "/", "r", ","]:
		free.press(key)
	equal("l/r,", free.text)
	# In the letter boxes the pattern fixes every mark; a typed one must not fill a box.
	var boxes := WordInput.new()
	boxes.box_count = 2
	for key: String in ["l", "/", "r"]:
		boxes.press(key)
	equal("lr", boxes.text)


func test_french_adds_c_cedilla_oe_and_four_accent_keys() -> void:
	var layout := KeyLayout.for_language("fr-FR")
	equal("fr", layout.language)
	var letters := _letters(layout)
	equal(28, letters.size())
	check(letters.has("ç") and letters.has("œ"), "ç and œ on the French keyboard")
	for accent: String in ["´", "`", "^", "¨"]:
		check(layout.keys().has(accent), "the accent key %s" % accent)


func test_an_unknown_language_falls_back_to_english() -> void:
	equal("en", KeyLayout.for_language("").language)
	equal("en", KeyLayout.for_language("es").language)


func test_no_key_appears_twice_and_no_row_is_wider_than_six() -> void:
	var layout := KeyLayout.for_language("fr")
	var seen: Dictionary[String, bool] = {}
	for key: String in layout.keys():
		check(not seen.has(key), "the key %s once" % key)
		seen[key] = true
	check(layout.widest_row() <= 6, "at most six keys in a row (%d)" % layout.widest_row())


func test_an_accent_key_changes_the_next_letter() -> void:
	var input := WordInput.new()
	for key: String in ["´", "e", "c", "o", "l", "`", "e"]:
		input.press(key)
	equal("écolè", input.text)
	input.clear()
	for key: String in ["^", "o", "¨", "i", "^", "x"]:
		input.press(key)
	# Red if an accent that does not fit swallowed the letter.
	equal("ôïx", input.text)


func test_a_second_tap_on_an_accent_and_backspace_take_it_back_before_a_letter() -> void:
	var input := WordInput.new()
	input.press("a")
	input.press("´")
	input.press("´")
	input.press("e")
	equal("ae", input.text)
	input.press("^")
	input.press(KeyLayout.BACKSPACE)
	equal("ae", input.text)
	equal("", input.pending)
	input.press(KeyLayout.BACKSPACE)
	equal("a", input.text)


func test_free_writing_takes_space_apostrophe_and_hyphen() -> void:
	var input := WordInput.new()
	for key: String in ["l", "'", "a", KeyLayout.SPACE, "x", "-", "y"]:
		input.press(key)
	equal("l'a x-y", input.text)


func test_letter_boxes_take_letters_only_and_no_more_than_boxes() -> void:
	var input := WordInput.new()
	input.box_count = KeyLayout.boxes("__-__")
	for key: String in ["a", "-", KeyLayout.SPACE, "b", "c", "d", "e"]:
		input.press(key)
	# Red if the hyphen typed by hand landed in a box: the boxes would shift against the fixed characters.
	equal("abcd", input.text)
	equal("ab-cd", KeyLayout.fill("__-__", input.text))
	equal("a_ ___", KeyLayout.fill("__ ___", "a"))


func test_tiles_are_used_once_and_taken_back_last_first() -> void:
	var tiles := LetterTiles.new(PackedStringArray(["o", "d", "g"]))
	tiles.take(1)
	tiles.take(1)
	tiles.take(0)
	tiles.take(7)
	equal("do", tiles.text())
	check(tiles.used(1) and not tiles.used(2), "used tiles to be known")
	tiles.undo()
	tiles.take(2)
	tiles.take(0)
	equal("dgo", tiles.text())


## The copy after a miss (writing mask) compares in the keyboard's terms. Red if case, spacing at a slash or a mark
## without a key ("Mr. Bell") made a right copy fail - the round would hang on a word the child cannot type otherwise.
func test_copy_compares_what_the_keyboard_can_type() -> void:
	equal("the tropics", WordInput.comparable("  The   Tropics "))
	equal("turn left/right", WordInput.comparable("turn left / right"))
	equal(WordInput.comparable("Mr. Bell"), WordInput.comparable("mr bell"))
	equal("l'école", WordInput.comparable("L’école"))
	# Red if a real letter were dropped: a wrong copy would pass.
	check(WordInput.comparable("tropic") != WordInput.comparable("tropics"), "a missing letter to stay a difference")

