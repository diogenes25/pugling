class_name UpgradeShop
extends RefCounted
## The rules of buying a tower's upgrade with the run's skeleton coins (B-1042): at most [constant Balance.MAX_UPGRADES]
## per tower, each of them once, at [constant Balance.UPGRADE_PRICE] - and the arithmetic of what the upgrades change.
## Nothing here makes a shot cheaper: an extra arrow costs its own ammunition (decision 1), so the words stay the only
## way to a loaded tower.

## Why a purchase is refused.
enum Refusal { NONE, FULL, OWNED, POOR }


## Whether [param option] may be bought by a tower that holds [param bought] with the coins of [param purse].
static func check(bought: Array[TowerUpgrade], option: TowerUpgrade, purse: RunPurse) -> Refusal:
	if bought.has(option):
		return Refusal.OWNED
	if bought.size() >= Balance.MAX_UPGRADES:
		return Refusal.FULL
	if not purse.can_afford(Balance.UPGRADE_PRICE):
		return Refusal.POOR
	return Refusal.NONE


## Buys [param option] for a tower that holds [param bought]: takes the price and adds it; the refusal otherwise.
static func buy(bought: Array[TowerUpgrade], option: TowerUpgrade, purse: RunPurse) -> Refusal:
	var refusal := check(bought, option, purse)
	if refusal != Refusal.NONE:
		return refusal
	purse.spend(Balance.UPGRADE_PRICE)
	bought.append(option)
	return Refusal.NONE


## How far a tower of base reach [param base] shoots with these upgrades.
static func reach(base: float, bought: Array[TowerUpgrade]) -> float:
	var result := base
	for upgrade: TowerUpgrade in bought:
		result *= upgrade.range_factor
	return result


## The seconds between two shots of a rank with interval [param base] under these upgrades.
static func interval(base: float, bought: Array[TowerUpgrade]) -> float:
	var result := base
	for upgrade: TowerUpgrade in bought:
		result *= upgrade.interval_factor
	return result


## The arrows of one shot of a rank with [param base] arrows under these upgrades.
static func arrows(base: int, bought: Array[TowerUpgrade]) -> int:
	var result := base
	for upgrade: TowerUpgrade in bought:
		result += upgrade.extra_volley
	return result


## The arrows an upgrade adds that the tower's ammunition can pay for: each one costs a full shot's price, and the shot
## itself is allowed with whatever is left (the tower's own rule), so a tower with one round left fires its plain arrows
## and no gift. Review finding of B-1042: without this the last shot of a refill sent more arrows than it paid for.
@warning_ignore("integer_division")
static func paid_extra(wave: int, bought: Array[TowerUpgrade], ammo_left: int) -> int:
	var wanted := arrows(0, bought)
	return clampi((ammo_left - Balance.shot_cost(wave)) / Balance.shot_cost(wave), 0, wanted)


## The ammunition one shot costs: the wave's price for the rank's own arrows, and the same again for every arrow an
## upgrade adds.
static func shot_cost(wave: int, bought: Array[TowerUpgrade]) -> int:
	return Balance.shot_cost(wave) * (1 + arrows(0, bought))
