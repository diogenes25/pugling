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

