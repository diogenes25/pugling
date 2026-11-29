extends TestSuite
## The tower's ammunition economy (decisions E2 and of 2026-11-26; refill by word value since 2026-11-28; the
## strong tower gave way to the ranks in Etappe 5).


func test_a_tower_starts_with_sixteen_shots_and_a_wrong_word_costs_three() -> void:
	var ammo := TowerAmmo.new()
	equal(16, ammo.count)
	ammo.penalize()
	equal(13, ammo.count)


func test_a_correct_word_adds_eight_shots_plus_two_per_value_point() -> void:
	equal(10, TowerAmmo.refill_size(1))
	equal(12, TowerAmmo.refill_size(2))
	equal(14, TowerAmmo.refill_size(3))
	var ammo := TowerAmmo.new()
	ammo.refill(3)
	equal(30, ammo.count)
	ammo.refill(1)
	equal(40, ammo.count)


func test_a_penalty_never_drives_the_ammo_below_zero() -> void:
	var ammo := TowerAmmo.new()
	for i: int in 15:
		ammo.use()
	ammo.penalize()
	equal(0, ammo.count)





func test_three_shots_or_fewer_count_as_low() -> void:
	var ammo := TowerAmmo.new()
	for i: int in 12:
		ammo.use()
	check(not ammo.is_low(), "4 shots not to be low")
	ammo.use()
	check(ammo.is_low(), "3 shots to be low")


func test_the_castle_never_spends_or_loses_a_shot() -> void:
	var ammo := TowerAmmo.new()
	ammo.unlimited = true
	for i: int in 40:
		ammo.use()
	ammo.penalize()
	ammo.refill(3)
	equal(Balance.START_AMMO, ammo.count)
	check(not ammo.is_low(), "the castle never to count as low")
	ammo.count = 0
	check(not ammo.empty(), "the castle never to be empty, whatever its count says")
	var tower := TowerAmmo.new()
	tower.count = 0
	check(tower.empty(), "a tower without shots to be empty")



func test_a_late_wave_makes_every_shot_cost_more_ammo() -> void:
	equal(1, Balance.shot_cost(1))
	equal(1, Balance.shot_cost(Balance.AMMO_COST_EVERY - 1))
	equal(2, Balance.shot_cost(Balance.AMMO_COST_EVERY))
	equal(3, Balance.shot_cost(44))
	var ammo := TowerAmmo.new()
	ammo.use(Balance.shot_cost(44))
	equal(Balance.START_AMMO - 3, ammo.count)


func test_a_costly_shot_never_drives_the_ammo_below_zero() -> void:
	var ammo := TowerAmmo.new()
	ammo.count = 2
	ammo.use(5)
	equal(0, ammo.count)
