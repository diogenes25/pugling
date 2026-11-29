class_name TowerAmmo
extends RefCounted
## A tower's ammunition economy: it shoots while it has shots, a correct word refills it, a wrong one costs shots. The
## castle's ammunition never runs out: it neither spends nor loses shots.

## Shots left.
var count: int = Balance.START_AMMO

## The castle's arrows: shots are never spent, refilled or taken.
var unlimited: bool = false


## No shot left; the castle is never empty.
func empty() -> bool:
	return not unlimited and count <= 0


## One more wrong word would empty the tower.
func is_low() -> bool:
	return not unlimited and count <= Balance.WRONG_PENALTY


## Uses one shot; [param cost] is what it costs (see [method Balance.shot_cost]), never below zero.
func use(cost: int = 1) -> void:
	if not unlimited:
		count = maxi(0, count - cost)


## Shots a correct word of the given value adds.
static func refill_size(value: int) -> int:
	return Balance.REFILL_AMMO + Balance.REFILL_PER_VALUE * value


## A correct word of the given value: adds [method refill_size] shots.
func refill(value: int) -> void:
	if not unlimited:
		count += refill_size(value)


## A wrong word: costs [constant Balance.WRONG_PENALTY] shots, never below zero.
func penalize() -> void:
	if not unlimited:
		count = maxi(0, count - Balance.WRONG_PENALTY)
