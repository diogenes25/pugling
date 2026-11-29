extends TestSuite
## Long words and meanings cut down for the field, so the screen is not crammed full.


func test_short_words_stay_as_they_are() -> void:
	equal("Riff", Overlay.short_label("Riff"))
	equal("mountainous", Overlay.short_label("mountainous"))


func test_parts_in_brackets_go() -> void:
	equal("Unterhaltung", Overlay.short_label("Unterhaltung (Belustigung, Vergnügen)"))
	equal("injure sb.", Overlay.short_label("(to) injure sb."))
	equal("folk", Overlay.short_label("folk (pl) (infml)"))


func test_only_the_first_of_several_meanings_stays() -> void:
	equal("Jahreszeit", Overlay.short_label("Jahreszeit; Saison"))
	equal("bergig", Overlay.short_label("bergig, gebirgig"))
	equal("Unsinn", Overlay.short_label("Unsinn, dummes Zeug"))


func test_a_long_rest_is_cut_with_an_ellipsis() -> void:
	equal("Verkehrsberuhig…", Overlay.short_label("Verkehrsberuhigungsmaßnahme"))
	equal(16, Overlay.short_label("Verkehrsberuhigungsmaßnahme").length())


func test_brackets_inside_a_word_go_and_a_text_of_only_brackets_keeps_them() -> void:
	equal("kürzen", Overlay.short_label("(ver)kürzen"))
	equal("(pl)", Overlay.short_label("(pl)"))
