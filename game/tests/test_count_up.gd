extends TestSuite
## The result screen's point count-up (B-1045).


func test_it_starts_at_zero() -> void:
	equal(0, CountUp.new(500).value())


func test_it_ends_on_the_target_after_its_duration() -> void:
	var c := CountUp.new(500)
	c.advance(CountUp.DURATION)
	equal(500, c.value())
	check(c.done())


func test_it_is_between_zero_and_the_target_half_way() -> void:
	var c := CountUp.new(500)
	c.advance(CountUp.DURATION / 2.0)
	check(c.value() > 0 and c.value() < 500, "value %d" % c.value())
	check(not c.done())


func test_a_tap_shows_the_end_value_at_once() -> void:
	var c := CountUp.new(500)
	c.advance(0.1)
	c.skip()
	equal(500, c.value())
	check(c.done())


func test_it_never_overshoots() -> void:
	var c := CountUp.new(37)
	c.advance(5.0)
	equal(37, c.value())


func test_zero_points_stay_zero() -> void:
	var c := CountUp.new(0)
	c.advance(0.6)
	equal(0, c.value())
