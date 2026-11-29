class_name Quiver
extends RefCounted
## The hero's shots like in Brawl Stars: a few charges that refill one after the other. A burst empties them in a
## moment, then the hero has to wait - so he aims at one skeleton instead of firing all the time.

## Shots ready now.
var charges: int

var _size: int
var _refill_left: float = 0.0
var _refill_time: float = 1.0
var _gap_left: float = 0.0


## A full quiver of [param count] shots.
func _init(count: int = Balance.HERO_CHARGES) -> void:
	_size = count
	charges = count


## The number of shots it holds when full.
func capacity() -> int:
	return _size


## Counts down by [param dt]; an empty shot refills after [param reload] seconds, then the next one starts.
func tick(dt: float, reload: float) -> void:
	_refill_time = reload
	_gap_left = maxf(0.0, _gap_left - dt)
	if charges >= _size:
		return
	_refill_left -= dt
	while _refill_left <= 0.0 and charges < _size:
		charges += 1
		_refill_left += reload
	if charges >= _size:
		_refill_left = 0.0


## A shot may go now: one is loaded and the last one left at least [constant Balance.HERO_SHOT_GAP] ago.
func ready() -> bool:
	return charges > 0 and _gap_left <= 0.0


## Takes one shot; returns false when none may go (see [method ready]).
func use(reload: float) -> bool:
	if not ready():
		return false
	if charges == _size:
		_refill_left = reload
	_refill_time = reload
	charges -= 1
	_gap_left = Balance.HERO_SHOT_GAP
	return true


## How far the shot being refilled is, 0 to 1; 1 when the quiver is full.
func refill_progress() -> float:
	if charges >= _size:
		return 1.0
	return clampf(1.0 - _refill_left / _refill_time, 0.0, 1.0)
