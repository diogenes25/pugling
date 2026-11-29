extends TestSuite
## The hero's three shots that refill one after the other.


func test_a_full_quiver_fires_a_burst_of_three_and_then_nothing() -> void:
	var quiver := Quiver.new(3)
	var fired := 0
	for i: int in 3:
		if quiver.use(1.5):
			fired += 1
		quiver.tick(Balance.HERO_SHOT_GAP, 1.5)
	equal(3, fired)
	equal(0, quiver.charges)
	check(not quiver.use(1.5), "a fourth shot right after the burst to fail")


func test_shots_keep_a_short_gap() -> void:
	var quiver := Quiver.new(3)
	check(quiver.use(1.5), "the first shot to go")
	check(not quiver.use(1.5), "a second shot in the same moment to fail")
	quiver.tick(Balance.HERO_SHOT_GAP, 1.5)
	check(quiver.use(1.5), "the second shot to go after the gap")


func test_empty_shots_refill_one_after_the_other() -> void:
	var quiver := Quiver.new(3)
	for i: int in 3:
		quiver.use(1.5)
		quiver.tick(Balance.HERO_SHOT_GAP, 1.5)
	# 0.66 s of the first refill have passed during the burst.
	quiver.tick(1.5 - 3 * Balance.HERO_SHOT_GAP - 0.01, 1.5)
	equal(0, quiver.charges)
	quiver.tick(0.02, 1.5)
	equal(1, quiver.charges)
	check(quiver.refill_progress() < 0.05, "the next refill to start from the beginning")
	quiver.tick(1.5, 1.5)
	equal(2, quiver.charges)
	quiver.tick(1.5, 1.5)
	equal(3, quiver.charges)
	near(1.0, quiver.refill_progress())
	# A full quiver does not bank time for later.
	quiver.tick(10.0, 1.5)
	equal(3, quiver.charges)


func test_a_shot_from_a_partly_empty_quiver_does_not_restart_the_running_refill() -> void:
	var quiver := Quiver.new(3)
	quiver.use(1.5)
	quiver.tick(1.0, 1.5)
	quiver.use(1.5)
	quiver.tick(0.51, 1.5)
	equal(2, quiver.charges)
