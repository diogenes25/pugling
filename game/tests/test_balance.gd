extends TestSuite
## The balance of an endless run as arithmetic on the smallest map (three towers): a run fed with every word its
## carriers drop keeps its towers stocked for many waves, and a run without words runs dry in the second wave. The
## model is on the cautious side: every tower shoots its plain projectile of one damage, a tenth of the shots is
## wasted on enemies that already fall, and the hero's own shot does not count.

const MINION: EnemyKind = preload("res://data/minion.tres")
const WARRIOR: EnemyKind = preload("res://data/warrior.tres")
const BOSS: EnemyKind = preload("res://data/boss.tres")
const TOWERS: int = 3


## Plays [param waves] waves; returns the first wave in which the towers ran dry, or 0. With [param fed] every
## dropped word reaches a tower as a correct word of middle value, in turn. With [param specials] the runners, shield
## bearers and healers march along; a healer's mending is counted as one more hit on every other enemy of its wave.
func _first_dry_wave(waves: int, fed: bool, specials: bool = false, arrows: int = 1) -> int:
	var plan := WavePlan.new(5.0, 1.6, 1, MINION, WARRIOR, BOSS)
	if specials:
		plan.runner = Catalog.RUNNER
		plan.shield = Catalog.SHIELD
		plan.healer = Catalog.HEALER
	var ammo: Array[TowerAmmo] = []
	var level: Array[TowerLevel] = []
	for i: int in TOWERS:
		ammo.append(TowerAmmo.new())
		level.append(TowerLevel.new())
	var next := 0
	for number: int in range(1, waves + 1):
		var words := 0
		for kind: EnemyKind in plan.troop(number):
			var hp := kind.hp + int(kind.hp_per_wave * (number - 1)) + plan.troop(number).count(Catalog.HEALER)
			while hp > 0:
				var tower := next % TOWERS
				next += 1
				if ammo[tower].count <= 0:
					return number
				# Every arrow takes its own ammunition and hits on its own (the double arrow, B-1042).
				ammo[tower].use(Balance.shot_cost(number) * arrows)
				for arrow: int in arrows:
					hp -= EnemyRules.damage_taken(1 + level[tower].damage_bonus(), kind.armor)
				# The last hit counts as the tower's kill and feeds its level.
				if hp <= 0:
					level[tower].kill()
			words += kind.drops
		# A tenth of a wave's shots hits an enemy that is already falling.
		var wasted := plan.troop(number).size() / 10 + 1
		for i: int in wasted:
			ammo[i % TOWERS].count = maxi(0, ammo[i % TOWERS].count - 1)
		if fed:
			for i: int in words:
				ammo[i % TOWERS].refill(Balance.DEFAULT_WORD_VALUE)
				level[i % TOWERS].add(Balance.DEFAULT_WORD_VALUE)
	return 0


func test_a_run_fed_with_every_word_keeps_its_towers_stocked_for_twenty_waves_but_not_for_ever() -> void:
	# Measured 2026-11-29: without the rising shot cost a fed run never ran dry (a boy played 44 waves at his ease);
	# with it the cautious model runs dry in wave 27, so a real child who is slower than the model feels it earlier.
	var dry := _first_dry_wave(60, true)
	check(dry > 20 and dry <= 40, "a fed run to run dry between waves 21 and 40 (wave %d)" % dry)


func test_the_double_arrow_never_stretches_a_run_past_the_ammunition_the_words_bring() -> void:
	# B-1042 decision 9: the extra arrow costs its own ammunition, so skeleton coins buy speed and not shots. Measured
	# 2026-12-14 in the worst case (both arrows of every shot at the same skeleton, so the second one is often wasted):
	# a fed run runs dry in wave 5 instead of 27, a run without words in wave 2 as before. Real volleys spread over the
	# skeletons in reach, so the true figure lies between - to be measured on the phone; here it only must never be longer.
	check(_first_dry_wave(60, true, false, 2) <= _first_dry_wave(60, true), "a fed run with the double arrow runs dry no later")
	check(_first_dry_wave(20, false, false, 2) <= _first_dry_wave(20, false), "a run without words with it runs dry no later")


func test_a_run_without_words_clears_the_first_wave_and_runs_dry_in_the_second() -> void:
	equal(2, _first_dry_wave(20, false))


func test_the_special_enemies_do_not_starve_a_fed_run_before_wave_sixteen() -> void:
	var dry := _first_dry_wave(60, true, true)
	check(dry > 15 and dry <= 40, "a fed run with the specials to run dry between waves 16 and 40 (wave %d)" % dry)
	equal(2, _first_dry_wave(20, false, true))


func test_the_words_of_the_first_wave_outweigh_the_shots_of_the_second() -> void:
	var plan := WavePlan.new(5.0, 1.6, 1, MINION, WARRIOR, BOSS)
	var supply := 0
	for kind: EnemyKind in plan.troop(1):
		supply += kind.drops * TowerAmmo.refill_size(1)
	var demand := 0
	for kind: EnemyKind in plan.troop(2):
		demand += kind.hp + int(kind.hp_per_wave)
	check(supply >= demand, "the first wave's words (%d shots, even well learned ones) to cover the second wave (%d hits)" % [supply, demand])


## The hero alone on the first map: how many skeletons of wave [param number] reach the castle. The model is on the
## hero's side - he is always in range of every skeleton, fires at the one that will reach the castle first the moment
## a shot is loaded, and every bolt lands - so a wave he cannot hold here he cannot hold in a real run either.
func _escaped_from_hero(number: int, hero_level: int) -> int:
	var def := Catalog.LEVELS[0]
	var plan := WavePlan.new(def.spawn_interval, def.monster_speed, 1, MINION, WARRIOR, BOSS)
	plan.runner = Catalog.RUNNER
	plan.shield = Catalog.SHIELD
	plan.healer = Catalog.HEALER
	var length := Geo.length(def.paths[0])
	var gap := maxf(def.spawn_interval * Balance.WAVE_INTERVAL_FLOOR,
			def.spawn_interval * (Balance.WAVE_INTERVAL_START - Balance.WAVE_INTERVAL_RAMP * (number - 1)))
	var speed := def.monster_speed + minf(Balance.MAX_SPEED_RAMP, Balance.WAVE_SPEED_RAMP * (number - 1))
	var damage := HeroShot.damage(true, Balance.HERO_MODEL_DISTANCE, hero_level)
	var reload := HeroLevel.reload_time(hero_level)
	var quiver := Quiver.new()
	var step := 0.05
	# Every skeleton as [arrival on the map, arrival at the castle, hit points, armour].
	var coming: Array[Array] = []
	var troop := plan.troop(number)
	for i: int in troop.size():
		var kind := troop[i]
		coming.append([i * gap, i * gap + length / (speed * kind.speed_factor), kind.hp + int(kind.hp_per_wave * (number - 1)), kind.armor])
	var on_map: Array[Array] = []
	var clock := 0.0
	var escaped := 0
	while not coming.is_empty() or not on_map.is_empty():
		while not coming.is_empty() and coming[0][0] <= clock:
			on_map.append(coming.pop_front())
		for enemy: Array in on_map.duplicate():
			if enemy[1] < clock:
				on_map.erase(enemy)
				escaped += 1
		if on_map.is_empty():
			if not coming.is_empty():
				quiver.tick(coming[0][0] - clock, reload)
				clock = coming[0][0]
			continue
		if quiver.use(reload):
			var first: Array = on_map[0]
			for enemy: Array in on_map:
				if enemy[1] < first[1]:
					first = enemy
			first[2] -= EnemyRules.damage_taken(damage, first[3])
			if first[2] <= 0:
				on_map.erase(first)
		quiver.tick(step, reload)
		clock += step
	return escaped


func test_a_hero_alone_cannot_hold_the_waves_even_walking_along_every_skeleton() -> void:
	# Measured with the old bolt (one damage every second): the first skeleton got through in wave 5, the castle fell
	# in wave 7. Aimed shots from mid range take three (decision of the father, 2026-11-28: good aim pays), which buys
	# the hero one wave more - and no more than that.
	var lost := 0
	var first_breach := 0
	var fallen := 0
	for number: int in range(1, 11):
		var escaped := _escaped_from_hero(number, 1)
		if escaped > 0 and first_breach == 0:
			first_breach = number
		lost += escaped
		if lost >= Balance.CASTLE_LIVES and fallen == 0:
			fallen = number
	check(first_breach > 0 and first_breach <= 7, "the first skeleton to get past the hero by wave 7 (wave %d)" % first_breach)
	check(fallen > 0 and fallen <= 8, "the castle to fall by wave 8 with the hero alone (wave %d)" % fallen)


## The castle and (when [param with_hero]) the hero on the first map without words, step by step: the hero as in
## [method _escaped_from_hero], the castle shooting its first rank at the enemy closest to it within its reach of the
## path's end. Returns how many skeletons of wave [param number] reach the castle.
func _escaped_from_castle(number: int, with_hero: bool) -> int:
	var def := Catalog.LEVELS[0]
	var plan := WavePlan.new(def.spawn_interval, def.monster_speed, 1, MINION, WARRIOR, BOSS)
	plan.runner = Catalog.RUNNER
	plan.shield = Catalog.SHIELD
	plan.healer = Catalog.HEALER
	var length := Geo.length(def.paths[0])
	var gap := maxf(def.spawn_interval * Balance.WAVE_INTERVAL_FLOOR,
			def.spawn_interval * (Balance.WAVE_INTERVAL_START - Balance.WAVE_INTERVAL_RAMP * (number - 1)))
	var speed := def.monster_speed + minf(Balance.MAX_SPEED_RAMP, Balance.WAVE_SPEED_RAMP * (number - 1))
	var arrows := Catalog.CASTLE_TOWER.ranks[0]
	# Every skeleton as [arrival, speed, hit points, armour, distance walked, arrival at the castle].
	var coming: Array[Array] = []
	var troop := plan.troop(number)
	for i: int in troop.size():
		var kind := troop[i]
		var walk := speed * kind.speed_factor
		coming.append([i * gap, walk, kind.hp + int(kind.hp_per_wave * (number - 1)), kind.armor, 0.0, i * gap + length / walk])
	var on_map: Array[Array] = []
	var clock := 0.0
	var quiver := Quiver.new()
	var reload := HeroLevel.reload_time(1)
	var castle_ready := 0.0
	var escaped := 0
	var step := 0.05
	while not coming.is_empty() or not on_map.is_empty():
		while not coming.is_empty() and coming[0][0] <= clock:
			on_map.append(coming.pop_front())
		for enemy: Array in on_map.duplicate():
			enemy[4] += enemy[1] * step
			if enemy[4] >= length:
				on_map.erase(enemy)
				escaped += 1
		if with_hero and not on_map.is_empty() and quiver.use(reload):
			var first: Array = on_map[0]
			for enemy: Array in on_map:
				if enemy[5] < first[5]:
					first = enemy
			first[2] -= EnemyRules.damage_taken(HeroShot.damage(true, Balance.HERO_MODEL_DISTANCE, 1), first[3])
			if first[2] <= 0:
				on_map.erase(first)
		quiver.tick(step, reload)
		if clock >= castle_ready:
			var closest: Array = []
			for enemy: Array in on_map:
				if enemy[4] >= length - Catalog.CASTLE_TOWER.attack_range and (closest.is_empty() or enemy[4] > closest[4]):
					closest = enemy
			if not closest.is_empty():
				closest[2] -= EnemyRules.damage_taken(arrows.shot.damage, closest[3])
				castle_ready = clock + arrows.shot_interval
				if closest[2] <= 0:
					on_map.erase(closest)
		clock += step
	return escaped


## The wave in which ten skeletons have reached the castle, or 0 within twelve waves.
func _castle_falls(escaped: Callable) -> int:
	var lost := 0
	for number: int in range(1, 13):
		lost += escaped.call(number)
		if lost >= Balance.CASTLE_LIVES:
			return number
	return 0


func test_the_castle_alone_falls_early_and_does_not_carry_the_hero_further() -> void:
	# Measured 2026-11-28: the castle alone falls in wave 3, the hero alone in wave 8, both together in wave 8. The
	# castle's arrows must not turn a run without words into a longer one.
	var alone := _castle_falls(func(number: int) -> int: return _escaped_from_castle(number, false))
	var together := _castle_falls(func(number: int) -> int: return _escaped_from_castle(number, true))
	check(alone > 0 and alone <= 3, "the castle alone to fall by wave 3 (wave %d)" % alone)
	check(together > 0 and together <= 8, "castle and hero without words to fall by wave 8 like the hero alone (wave %d)" % together)

