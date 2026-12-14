extends TestSuite
## The first runs explain the towers' need for words in their first two waves (B-1050).


func test_a_first_run_says_in_wave_one_that_towers_need_words() -> void:
	check(LevelFeedback.wave_note(1, 0).begins_with("Türme brauchen Wörter"), LevelFeedback.wave_note(1, 0))


func test_a_first_run_says_in_wave_two_that_an_empty_tower_stops() -> void:
	check(LevelFeedback.wave_note(2, 0).contains("leerer Turm"), LevelFeedback.wave_note(2, 0))


func test_the_last_intro_run_still_explains_and_the_next_one_does_not() -> void:
	check(LevelFeedback.wave_note(1, Balance.INTRO_RUNS - 1).begins_with("Türme brauchen Wörter"), "last intro run")
	equal("Die Skelette kommen!", LevelFeedback.wave_note(1, Balance.INTRO_RUNS))


func test_the_intro_never_hides_the_news_of_a_new_enemy() -> void:
	equal("Neu: flinke Läufer!", LevelFeedback.wave_note(Balance.RUNNER_FROM, 0))
	equal("Boss-Welle!", LevelFeedback.wave_note(Balance.BOSS_EVERY, 0))


func test_without_a_run_count_the_plain_notes_stay() -> void:
	equal("Die Skelette kommen!", LevelFeedback.wave_note(2))
