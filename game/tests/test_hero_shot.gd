extends TestSuite
## What a bolt of the hero's crossbow takes: a tap least, an aimed shot more, a long aimed shot most.


func test_a_tap_takes_one_however_far_it_flew() -> void:
	equal(1, HeroShot.damage(false, 0.5, 1))
	equal(1, HeroShot.damage(false, 8.5, 1))


func test_even_the_shortest_aimed_shot_beats_the_tap() -> void:
	equal(2, HeroShot.damage(true, 0.5, 1))
	check(HeroShot.damage(true, 0.0, 1) > HeroShot.damage(false, 9.0, 1), "an aimed shot at point blank to beat any tap")


func test_every_three_units_of_flight_add_one() -> void:
	equal(2, HeroShot.damage(true, 2.9, 1))
	equal(3, HeroShot.damage(true, 3.0, 1))
	equal(3, HeroShot.damage(true, 5.9, 1))
	equal(4, HeroShot.damage(true, 6.0, 1))
	equal(5, HeroShot.damage(true, Balance.HERO_SHOT_RANGE, 1))


func test_the_heros_level_adds_to_every_shot() -> void:
	equal(2, HeroShot.damage(false, 1.0, 5))
	equal(5, HeroShot.damage(true, 6.0, 5))


func test_only_an_aimed_shot_that_flew_far_is_a_long_shot() -> void:
	check(HeroShot.long_shot(true, 3.0), "an aimed shot over three units to be a long shot")
	check(not HeroShot.long_shot(true, 2.9), "a short aimed shot not to be one")
	check(not HeroShot.long_shot(false, 8.0), "a tap never to be one")
