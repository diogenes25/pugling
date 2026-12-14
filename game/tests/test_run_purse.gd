extends TestSuite
## The skeleton coins of a run (B-1042).

const MINION: EnemyKind = preload("res://data/minion.tres")
const RUNNER: EnemyKind = preload("res://data/runner.tres")
const SHIELD: EnemyKind = preload("res://data/shield.tres")
const BOSS: EnemyKind = preload("res://data/boss.tres")


func test_a_run_starts_with_one_hundred_coins() -> void:
	var purse := RunPurse.new()
	equal(100, purse.coins)
	equal(0, purse.earned)
	equal(0, purse.spent)


func test_a_kill_brings_a_tenth_of_its_points_and_never_less_than_one_coin() -> void:
	equal(1, RunPurse.kill_coins(MINION))
	# 15 points are one coin and a half: the whole coins count.
	equal(1, RunPurse.kill_coins(RUNNER))
	# No enemy of the game is worth under ten points, but a cheaper one must still pay a coin.
	var cheap := EnemyKind.new()
	cheap.points = 4
	equal(1, RunPurse.kill_coins(cheap))
	equal(4, RunPurse.kill_coins(SHIELD))
	equal(30, RunPurse.kill_coins(BOSS))


func test_earning_adds_to_the_purse_and_counts_what_the_run_earned() -> void:
	var purse := RunPurse.new()
	equal(10, purse.earn(10))
	purse.earn(3)
	equal(113, purse.coins)
	equal(13, purse.earned)


func test_a_negative_gain_takes_nothing_away() -> void:
	var purse := RunPurse.new()
	equal(0, purse.earn(-50))
	equal(100, purse.coins)


func test_spending_takes_the_price_and_counts_it() -> void:
	var purse := RunPurse.new()
	check(purse.spend(60), "the first upgrade is affordable at the start")
	equal(40, purse.coins)
	equal(60, purse.spent)


func test_a_purse_too_light_for_the_price_keeps_everything() -> void:
	var purse := RunPurse.new()
	purse.spend(60)
	check(not purse.spend(60), "the second upgrade must wait for savings")
	equal(40, purse.coins)
	equal(60, purse.spent)


func test_a_purse_may_be_emptied_to_the_last_coin() -> void:
	var purse := RunPurse.new()
	check(purse.spend(100), "exactly the purse is affordable")
	equal(0, purse.coins)


func test_the_purse_knows_nothing_of_the_server() -> void:
	# The coins live and die with the run (B-1042 AK 1): a purse that could call the server could pay out in coins or gems.
	var source := (load("res://core/run_purse.gd") as GDScript).source_code
	check(not source.contains("TowerServer") and not source.contains("Api"), "run_purse.gd names no server class")
