extends TestSuite
## A tower's level over an endless run.


func test_a_tower_gains_its_second_level_at_four_value_points() -> void:
	var level := TowerLevel.new()
	check(not level.add(3), "three points not to lift the tower")
	equal(1, level.level)
	check(level.add(1), "the fourth point to lift the tower")
	equal(2, level.level)
	equal(2, level.words)


func test_every_level_costs_one_step_more_than_the_one_before() -> void:
	equal(4, TowerLevel.needed(1))
	equal(12, TowerLevel.needed(2))
	equal(24, TowerLevel.needed(3))
	var level := TowerLevel.new()
	level.add(11)
	equal(2, level.level)
	level.add(1)
	equal(3, level.level)


func test_a_new_word_lifts_a_tower_faster_than_a_well_learned_one() -> void:
	var fed_new := TowerLevel.new()
	var fed_known := TowerLevel.new()
	for i: int in 4:
		fed_new.add(3)
		fed_known.add(1)
	equal(3, fed_new.level)
	equal(2, fed_known.level)


func test_one_big_word_can_lift_a_tower_two_levels_and_reports_it_once() -> void:
	var level := TowerLevel.new()
	check(level.add(12), "twelve points to lift the tower")
	equal(3, level.level)


func test_every_level_adds_one_damage() -> void:
	var level := TowerLevel.new()
	equal(0, level.damage_bonus())
	level.add(12)
	equal(2, level.damage_bonus())


func test_the_progress_runs_from_the_last_threshold_to_the_next() -> void:
	var level := TowerLevel.new()
	level.add(2)
	near(0.5, level.progress())
	level.add(6)  # 8 of the way from 4 to 12
	near(0.5, level.progress())


func test_five_kills_add_one_point_of_power() -> void:
	var level := TowerLevel.new()
	for i: int in 4:
		check(not level.kill(), "kill %d not to lift the tower" % (i + 1))
	equal(0, level.total())
	level.kill()
	equal(1, level.total())
	for i: int in 15:
		level.kill()
	equal(2, level.level)
	equal(0, level.words)


func test_kills_alone_never_open_the_stone_tower() -> void:
	var level := TowerLevel.new()
	for i: int in 100:
		level.kill()
	equal(3, level.level)
	equal(0, Catalog.TOWER.rank_for(level))
	level.add(1)
	equal(0, Catalog.TOWER.rank_for(level))
	level.add(1)
	equal(1, Catalog.TOWER.rank_for(level))


func test_a_rank_needs_its_level_and_its_correct_words() -> void:
	var level := TowerLevel.new()
	level.level = 5
	level.words = 4
	equal(1, Catalog.TOWER.rank_for(level))
	level.words = 5
	equal(2, Catalog.TOWER.rank_for(level))
	level.level = 7
	level.words = 10
	equal(2, Catalog.TOWER.rank_for(level))
	level.level = 8
	equal(3, Catalog.TOWER.rank_for(level))
	level.level = 2
	equal(0, Catalog.TOWER.rank_for(level))


func test_the_ranks_shoot_arrows_then_stones_then_fire_then_fire_that_burns_around() -> void:
	var ranks := Catalog.TOWER.ranks
	equal(["Holzturm", "Steinturm", "Katapult", "Meister-Katapult"] as Array[String],
			ranks.map(func(r: TowerRank) -> String: return r.title) as Array[String])
	equal(["bolt", "boulder", "fire-boulder", "master-boulder"] as Array[String],
			ranks.map(func(r: TowerRank) -> String: return r.shot.id) as Array[String])
	equal([1, 3, 5, 8] as Array[int], ranks.map(func(r: TowerRank) -> int: return r.from_level) as Array[int])
	equal([0, 2, 5, 10] as Array[int], ranks.map(func(r: TowerRank) -> int: return r.min_words) as Array[int])
	# Each rank hits harder and the catapults fire more slowly.
	for i: int in range(1, 3):
		check(ranks[i].shot.damage > ranks[i - 1].shot.damage, "rank %d to hit harder than rank %d" % [i + 1, i])
		check(ranks[i].shot_interval > ranks[i - 1].shot_interval, "rank %d to fire more slowly than rank %d" % [i + 1, i])
	check(ranks[3].shot.splash > 0.0 and ranks[2].shot.splash == 0.0, "only the master catapult's fire to burn around")


func test_the_castle_needs_twice_the_power_for_every_level() -> void:
	var castle := TowerLevel.new()
	castle.factor = Balance.CASTLE_LEVEL_FACTOR
	check(not castle.add(3), "three points not to lift the castle")
	check(not castle.add(3), "six points not to lift the castle (a tower would be on level 2)")
	check(castle.add(2), "eight points to lift the castle")
	equal(2, castle.level)
	near(0.0, castle.progress())


func test_a_wrong_word_takes_back_progress_but_never_a_level() -> void:
	var castle := TowerLevel.new()
	castle.factor = Balance.CASTLE_LEVEL_FACTOR
	castle.add(3)
	castle.add(3)
	castle.add(3)
	equal(2, castle.level)
	equal(1, castle.lose(3))
	equal(8, castle.total())
	equal(2, castle.level)
	equal(0, castle.lose(2))
	equal(8, castle.total())
	var young := TowerLevel.new()
	young.factor = Balance.CASTLE_LEVEL_FACTOR
	young.add(3)
	equal(2, young.lose(2))
	equal(1, young.total())


func test_a_tower_that_rises_by_writing_never_rises_by_words_or_kills() -> void:
	var level := TowerLevel.new()
	level.by_writing = true
	# Red if the old growth still ran: twelve value points and a hundred kills would make level 3 or more.
	check(not level.add(12), "words not to lift a writing tower")
	for i: int in 100:
		check(not level.kill(), "kills not to lift a writing tower")
	equal(1, level.level)
	equal(1, level.words)
	equal(12, level.power)


func test_a_passed_writing_round_sets_the_servers_level_and_only_upwards() -> void:
	var level := TowerLevel.new()
	level.by_writing = true
	check(level.upgraded(2), "a passed round to lift the tower")
	equal(2, level.level)
	equal(1, level.damage_bonus())
	check(not level.upgraded(2), "the same level not to count twice")
	check(not level.upgraded(1), "a lower level never to take one away")
	equal(2, level.level)


func test_a_writing_tower_keeps_counting_all_its_words_for_the_ranks() -> void:
	var level := TowerLevel.new()
	level.by_writing = true
	level.add(1)
	level.add(1)
	level.upgraded(3)
	# The words of an upgrade are used up for the next round, not for the rank: two words and level 3 make the stone tower.
	level.count_from({"words": 0.0, "wordsNeeded": 5.0, "upgradeReady": false})
	equal(1, Catalog.TOWER.rank_for(level))


func test_a_writing_towers_ring_fills_with_its_words_towards_the_next_round() -> void:
	var level := TowerLevel.new()
	level.by_writing = true
	level.count_from({"words": 2.0, "wordsNeeded": 5.0, "upgradeReady": false})
	near(0.4, level.progress())
	check(not level.upgrade_ready, "two words not to be ready")
	level.count_from({"words": 7.0, "wordsNeeded": 5.0, "upgradeReady": true})
	near(1.0, level.progress())
	check(level.upgrade_ready, "the server's word to make it ready")


func test_the_note_counts_towards_the_round_or_calls_for_it() -> void:
	# Pure on purpose: a rule test that names LevelFeedback loads the level's scenes into the runner, which then
	# crashed on exit in about every second run (measured 2026-11-30).
	var level := TowerLevel.new()
	level.by_writing = true
	level.count_from({"words": 3.0, "wordsNeeded": 5.0, "upgradeReady": false})
	equal("Wörter 3/5", level.upgrade_note())
	level.count_from({"words": 5.0, "wordsNeeded": 5.0, "upgradeReady": true})
	equal("Turm kann verbessert werden!", level.upgrade_note())



func test_the_game_double_asks_level_plus_two_words_and_five_points_for_each() -> void:
	# B-1622: the fake server the smokes play against must count like the server, or the smokes test another game.
	equal([3, 4, 5] as Array[int], [FakeApi.words_needed(1), FakeApi.words_needed(2), FakeApi.words_needed(3)] as Array[int])
	equal([15, 20, 25] as Array[int], [FakeApi.points_needed(1), FakeApi.points_needed(2), FakeApi.points_needed(3)] as Array[int])
	var fake := FakeApi.new()
	fake.slot_words[0] = 3
	var level := TowerLevel.new()
	level.by_writing = true
	level.count_from(fake._tower(0))
	check(level.upgrade_ready, "three words to make a level-1 tower ready")
	# One level up the same three words are one short, and the note shows the grown count.
	fake.slot_levels[0] = 1
	level.count_from(fake._tower(0))
	check(not level.upgrade_ready, "three words not to make a level-2 tower ready")
	equal("Wörter 3/4", level.upgrade_note())
	fake.free()


func test_every_rank_stays_reachable_when_each_rise_costs_a_word_more() -> void:
	# B-1622 AK 4: the words a tower has received by the time it reaches a rank's level - the needed words of every
	# rise before - must cover the rank's own word count, or the rank could never open.
	for rank: TowerRank in Catalog.TOWER.ranks:
		var received := 0
		for from: int in range(1, rank.from_level):
			received += FakeApi.words_needed(from)
		check(received >= rank.min_words, "%s: %d words by level %d, needs %d" % [rank.title, received, rank.from_level, rank.min_words])

func test_the_castle_shoots_arrows_then_fire_arrows_then_two_at_once() -> void:
	var ranks := Catalog.CASTLE_TOWER.ranks
	equal(["bolt", "fire-arrow", "fire-arrow"] as Array[String], ranks.map(func(r: TowerRank) -> String: return r.shot.id) as Array[String])
	equal([1, 1, 2] as Array[int], ranks.map(func(r: TowerRank) -> int: return r.volley) as Array[int])
	equal([0, 2, 5] as Array[int], ranks.map(func(r: TowerRank) -> int: return r.min_words) as Array[int])
	check(ranks.all(func(r: TowerRank) -> bool: return r.model == ""), "the castle to keep its model through every rank")

