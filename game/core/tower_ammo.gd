class_name TowerAmmo
extends RefCounted
## A tower's ammunition economy: it shoots while it has shots, a correct word refills it, a wrong one costs shots.

## Shots left.
var count: int = Balance.START_AMMO


## One more wrong word would empty the tower.
func is_low() -> bool:
	return count <= Balance.WRONG_PENALTY


## Uses one shot.
func use() -> void:
	count -= 1


## Shots a correct word of the given value adds.
static func refill_size(value: int) -> int:
	return Balance.REFILL_AMMO + Balance.REFILL_PER_VALUE * value


## A correct word of the given value: adds [method refill_size] shots.
func refill(value: int) -> void:
	count += refill_size(value)


## A wrong word: costs [constant Balance.WRONG_PENALTY] shots, never below zero.
func penalize() -> void:
	count = maxi(0, count - Balance.WRONG_PENALTY)
