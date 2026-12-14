extends TestSuite
## The lines and bars the result screen draws from the server's game progress (B-1045): the numbers are the server's
## own, so what is tested is that the text and the fill say exactly them.


func _progress(trophies: int, chest_words: int = 0, chest_needed: int = 10) -> GameProgress:
	var game := GameProgress.new()
	game.known = true
	game.trophies = trophies
	game.path.add(30, 5)
	game.path.add(90, 10)
	game.chest_words = chest_words
	game.chest_needed = chest_needed
	return game


func test_the_trophy_note_counts_down_to_the_next_step_and_names_its_gems() -> void:
	equal("noch 20 bis +5 Gems", _progress(10).trophy_note())


func test_the_trophy_bar_fills_by_the_way_from_the_last_step_to_the_next() -> void:
	# 60 trophies: halfway between the steps at 30 and 90.
	var bar := _progress(60).trophy_fraction()
	check(absf(bar - 0.5) < 0.001, "fraction %f" % bar)


func test_past_the_last_step_the_path_is_done_and_the_bar_full() -> void:
	var game := _progress(120)
	equal("Trophäen-Pfad geschafft!", game.trophy_note())
	equal(1.0, game.trophy_fraction())


func test_a_server_without_a_path_leaves_the_trophy_note_empty() -> void:
	var game := GameProgress.new()
	game.trophies = 4
	equal("", game.trophy_note())


func test_the_chest_note_shows_the_words_and_the_bar_their_share() -> void:
	var game := _progress(0, 3, 12)
	equal("Spiel-Truhe  3/12 Vokabeln", game.chest_note())
	check(absf(game.chest_fraction() - 0.25) < 0.001, "fraction %f" % game.chest_fraction())


func test_a_full_chest_says_so_and_fills_the_bar() -> void:
	var game := _progress(0, 10, 10)
	game.chest_ready = true
	check(game.chest_note().contains("voll"), game.chest_note())
	equal(1.0, game.chest_fraction())


func test_an_opened_chest_says_so_and_fills_the_bar() -> void:
	var game := _progress(0, 0, 10)
	game.chest_opened = true
	equal("Spiel-Truhe für heute geöffnet.", game.chest_note())
	equal(1.0, game.chest_fraction())
