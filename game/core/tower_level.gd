class_name TowerLevel
extends RefCounted
## A tower's growth over an endless run: every correct word adds its value - a new word is worth more than a well
## learned one - and every [constant Balance.KILLS_PER_POWER] kills add one more; past each threshold the tower gains a
## level and its shots hit harder. Which rank a level opens also depends on the words (see [method TowerKind.rank_for]).

## The tower's level, starting at 1.
var level: int = 1

## The summed value of all words the tower got.
var power: int = 0

## Correct words the tower got.
var words: int = 0

## Enemies the tower's shots finished off.
var kills: int = 0

## How many times the usual power every level costs: 1 for a tower, [constant Balance.CASTLE_LEVEL_FACTOR] for the
## castle.
var factor: int = 1


## The summed word value a tower needs to reach the level after [param current]: each level costs one step more
## than the one before (4, 12, 24, 40 ...).
@warning_ignore("integer_division")
static func needed(current: int) -> int:
	return Balance.LEVEL_STEP * current * (current + 1) / 2


## A correct word of the given value; returns whether the tower just gained a level.
func add(value: int) -> bool:
	words += 1
	power += value
	return _grow()


## A kill by the tower's shot; returns whether the tower just gained a level.
func kill() -> bool:
	kills += 1
	return _grow()


## Word value and kills together: what the levels are measured by.
@warning_ignore("integer_division")
func total() -> int:
	return power + kills / Balance.KILLS_PER_POWER


## A wrong word at the castle: takes [param value] off the way to the next level, but never below the level it has
## reached. Returns the power it took.
func lose(value: int) -> int:
	var lost := mini(value, total() - _threshold(level - 1))
	power -= lost
	return lost


## The power that reaches the level after [param current] for this tower (0 for current 0).
func _threshold(current: int) -> int:
	return needed(current) * factor


func _grow() -> bool:
	var before := level
	while total() >= _threshold(level):
		level += 1
	return level > before


## Extra hit points every shot of the tower takes.
func damage_bonus() -> int:
	return level - 1


## How far the tower is on its way to the next level, 0 to 1.
func progress() -> float:
	var from := 0 if level == 1 else _threshold(level - 1)
	return float(total() - from) / float(_threshold(level) - from)
