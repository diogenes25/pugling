extends TestSuite
## Buying and the effect of a tower's upgrades with the run's skeleton coins (B-1042).

const RANGE: TowerUpgrade = preload("res://data/upgrade_range.tres")
const RAPID: TowerUpgrade = preload("res://data/upgrade_rapid.tres")
const DOUBLE: TowerUpgrade = preload("res://data/upgrade_double.tres")


func _none() -> Array[TowerUpgrade]:
	return []


func test_an_upgrade_costs_sixty_coins_and_the_tower_holds_it() -> void:
	var purse := RunPurse.new()
	var bought := _none()
	equal(UpgradeShop.Refusal.NONE, UpgradeShop.buy(bought, RANGE, purse))
	equal(40, purse.coins)
	equal([RANGE] as Array[TowerUpgrade], bought)


func test_a_purse_under_the_price_buys_nothing_and_loses_nothing() -> void:
	var purse := RunPurse.new()
	purse.spend(41)
	var bought := _none()
	equal(UpgradeShop.Refusal.POOR, UpgradeShop.buy(bought, RANGE, purse))
	equal(59, purse.coins)
	check(bought.is_empty(), "the tower holds nothing")


func test_a_purse_of_exactly_the_price_buys() -> void:
	var purse := RunPurse.new()
	purse.spend(40)
	equal(UpgradeShop.Refusal.NONE, UpgradeShop.buy(_none(), RAPID, purse))
	equal(0, purse.coins)


func test_an_upgrade_is_bought_once_per_tower() -> void:
	var purse := RunPurse.new()
	purse.earn(500)
	var bought := _none()
	UpgradeShop.buy(bought, RANGE, purse)
	equal(UpgradeShop.Refusal.OWNED, UpgradeShop.buy(bought, RANGE, purse))
	equal(540, purse.coins)
	equal(1, bought.size())


func test_a_tower_holds_two_of_the_three_and_a_third_is_refused_for_free() -> void:
	var purse := RunPurse.new()
	purse.earn(500)
	var bought := _none()
	UpgradeShop.buy(bought, RANGE, purse)
	UpgradeShop.buy(bought, DOUBLE, purse)
	equal(UpgradeShop.Refusal.FULL, UpgradeShop.buy(bought, RAPID, purse))
	equal(480, purse.coins)
	equal(2, bought.size())


func test_the_two_upgrades_may_be_any_two_of_the_three() -> void:
	var purse := RunPurse.new()
	purse.earn(500)
	var bought := _none()
	equal(UpgradeShop.Refusal.NONE, UpgradeShop.buy(bought, RAPID, purse))
	equal(UpgradeShop.Refusal.NONE, UpgradeShop.buy(bought, DOUBLE, purse))
	equal(2, bought.size())


func test_the_range_upgrade_stretches_the_reach_by_thirty_percent() -> void:
	near(10.4, UpgradeShop.reach(8.0, [RANGE] as Array[TowerUpgrade]))
	near(8.0, UpgradeShop.reach(8.0, [RAPID, DOUBLE] as Array[TowerUpgrade]))


func test_rapid_fire_shortens_the_pause_between_shots_to_seven_tenths() -> void:
	near(0.77, UpgradeShop.interval(1.1, [RAPID] as Array[TowerUpgrade]))
	near(1.1, UpgradeShop.interval(1.1, [RANGE, DOUBLE] as Array[TowerUpgrade]))


func test_the_double_arrow_adds_one_arrow_to_every_shot() -> void:
	equal(2, UpgradeShop.arrows(1, [DOUBLE] as Array[TowerUpgrade]))
	equal(3, UpgradeShop.arrows(2, [DOUBLE] as Array[TowerUpgrade]))
	equal(1, UpgradeShop.arrows(1, [RANGE, RAPID] as Array[TowerUpgrade]))


func test_no_upgrade_makes_a_shot_cheaper_in_ammunition() -> void:
	# Decision 1 (B-1042): coins buy abilities, never ammunition - the arrows an upgrade adds cost their own.
	for wave: int in [1, 10, 25]:
		var base := Balance.shot_cost(wave)
		equal(base, UpgradeShop.shot_cost(wave, _none()))
		equal(base, UpgradeShop.shot_cost(wave, [RANGE, RAPID] as Array[TowerUpgrade]))
		equal(base * 2, UpgradeShop.shot_cost(wave, [DOUBLE] as Array[TowerUpgrade]))


func test_the_last_round_of_ammunition_pays_no_extra_arrow() -> void:
	# Review finding of B-1042: with one round left a double-arrow tower fired two arrows for one round. Only the arrows
	# the ammunition pays for fly, the plain shot stays allowed.
	var both := [DOUBLE] as Array[TowerUpgrade]
	equal(0, UpgradeShop.paid_extra(1, both, 1))
	equal(1, UpgradeShop.paid_extra(1, both, 2))
	equal(1, UpgradeShop.paid_extra(1, both, 50))
	equal(0, UpgradeShop.paid_extra(Balance.AMMO_COST_EVERY, both, 3))
	equal(1, UpgradeShop.paid_extra(Balance.AMMO_COST_EVERY, both, 4))
	equal(0, UpgradeShop.paid_extra(1, [RANGE, RAPID] as Array[TowerUpgrade], 50))


func test_the_catalog_offers_three_different_upgrades() -> void:
	equal(3, Catalog.UPGRADES.size())
	var ids: Array[String] = []
	for upgrade: TowerUpgrade in Catalog.UPGRADES:
		check(not ids.has(upgrade.id) and upgrade.id != "", "upgrade ids are distinct and set (%s)" % upgrade.id)
		ids.append(upgrade.id)


func test_a_tower_reads_its_reach_and_pause_from_its_upgrades() -> void:
	var tower := Tower.new()
	tower.kind = Catalog.TOWER
	near(Catalog.TOWER.attack_range, tower.reach())
	near(Catalog.TOWER.ranks[0].shot_interval, tower.interval())
	tower.bought.append(RANGE)
	tower.bought.append(RAPID)
	near(Catalog.TOWER.attack_range * 1.3, tower.reach())
	near(Catalog.TOWER.ranks[0].shot_interval * 0.7, tower.interval())
