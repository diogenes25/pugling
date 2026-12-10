class_name CarryStrength
extends RefCounted
## How many words the hero can carry in this run (B-1623): one at the start, one more at every step of
## [constant Balance.CARRY_STEPS] his own kills reach, never more than one plus the number of steps (four). It lives
## only in the game; the server never hears of it.

## Points of the enemies the hero's own bolts killed in this run.
var points: int = 0


## The most words he can ever carry.
static func most() -> int:
	return 1 + Balance.CARRY_STEPS.size()


## The words a run with [param total] kill points lets him carry.
static func of(total: int) -> int:
	var count := 1
	for step: int in Balance.CARRY_STEPS:
		if total >= step:
			count += 1
	return count


## Books the points of an enemy his bolt killed; returns whether he can carry one word more since.
func add(kill_points: int) -> bool:
	var before := words()
	points += kill_points
	return words() > before


## The words he can carry now.
func words() -> int:
	return of(points)


## The points the next step needs, or -1 at the most.
func next_step() -> int:
	return -1 if words() >= most() else Balance.CARRY_STEPS[words() - 1]


## How far he is from his last step to the next, 0 to 1 (1 at the most).
func progress() -> float:
	if words() >= most():
		return 1.0
	var from := 0 if words() == 1 else Balance.CARRY_STEPS[words() - 2]
	return float(points - from) / float(next_step() - from)
