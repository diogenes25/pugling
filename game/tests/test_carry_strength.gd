extends TestSuite
## The hero's carrying strength within a run (B-1623): kills of his own lift it from one word to four.


func test_a_run_starts_with_one_word_and_steps_up_at_fifty_two_hundred_and_five_hundred() -> void:
	equal([1, 1, 2, 2, 3, 3, 4, 4], [CarryStrength.of(0), CarryStrength.of(49), CarryStrength.of(50), CarryStrength.of(199),
			CarryStrength.of(200), CarryStrength.of(499), CarryStrength.of(500), CarryStrength.of(5000)])


func test_he_never_carries_more_than_four_words() -> void:
	equal(4, CarryStrength.most())
	equal(4, CarryStrength.of(100000))


func test_adding_kill_points_reports_each_new_step_once() -> void:
	var strength := CarryStrength.new()
	var rises: Array[int] = []
	# A skeleton is worth 10, a warrior 30: the hero kills his way up enemy by enemy.
	for i: int in 60:
		if strength.add(10):
			rises.append(strength.points)
	equal([50, 200, 500] as Array[int], rises)
	check(not strength.add(300), "no step after the fourth word")


func test_the_progress_runs_from_the_last_step_to_the_next() -> void:
	var strength := CarryStrength.new()
	strength.add(25)
	near(0.5, strength.progress())
	equal(50, strength.next_step())
	strength.add(100)
	near(0.5, strength.progress())
	equal(200, strength.next_step())
	strength.add(400)
	near(1.0, strength.progress())
	equal(-1, strength.next_step())
