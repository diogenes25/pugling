class_name LabelLayout
extends RefCounted
## Keeps the signs on the field readable (B-1047, B-1626): every sign the overlay draws asks here where it may stand.
## What is blocked first (the HUD, the buttons, the hero with his bars and the words over his head) never moves;
## each sign after that keeps its spot if it is free, otherwise it moves to the nearest free spot - up, down, then
## sideways - and it never leaves the screen. Signs placed earlier win, so the overlay places the important ones first.

## How far a sign moves per try, in pixels.
const STEP: float = 6.0
## How far a sign may move from where it belongs before it stays put (and overlaps): further away it would point at
## the wrong tower or book.
const REACH: float = 300.0
## The air kept between two signs.
const GAP: float = 3.0

## The ways a sign moves, in the order they are tried at the same distance.
const WAYS: Array[Vector2] = [Vector2.UP, Vector2.DOWN, Vector2.LEFT, Vector2.RIGHT]

var _screen: Rect2
var _taken: Array[Rect2] = []
# Whether the rect at the same index is a sign (placed) rather than blocked.
var _signs: Array[bool] = []


func _init(screen: Rect2) -> void:
	_screen = screen


## Marks [param rect] as taken without moving it.
func block(rect: Rect2) -> void:
	if rect.has_area():
		_taken.append(rect)
		_signs.append(false)


## Where a sign wanted at [param rect] stands: inside the screen, on the nearest free spot above, below, left or right
## of it, in that order at the same distance (above first, since signs hang over what they name; sideways last, for a
## sign caught between the screen edge and a tall button list). Without a free spot within [constant REACH] it keeps its
## own spot and overlaps. The spot is taken from then on.
func place(rect: Rect2) -> Rect2:
	var start := _inside(rect)
	var spot := start
	var shift := 0.0
	while _collides(spot) and shift < REACH:
		shift += STEP
		var any_on_screen := false
		for way: Vector2 in WAYS:
			var moved := Rect2(start.position + way * shift, start.size)
			# The cheap screen test first: only a spot on the screen is worth checking against every taken rect.
			if not _on_screen(moved):
				continue
			any_on_screen = true
			if not _collides(moved):
				spot = moved
				break
		# Every way has left the screen and none comes back: further tries would only cost frame time.
		if not any_on_screen:
			break
	_taken.append(spot)
	_signs.append(true)
	return spot


## The spots of the signs placed so far, in order.
func signs() -> Array[Rect2]:
	var placed: Array[Rect2] = []
	for i: int in _taken.size():
		if _signs[i]:
			placed.append(_taken[i])
	return placed


## Every rect taken so far, in the order it was blocked or placed.
func taken() -> Array[Rect2]:
	return _taken.duplicate()


## How many signs overlap another sign or a blocked rect: 0 when every sign found a free spot. Blocked rects among
## themselves (a button over the HUD) are not the signs' business.
func overlaps() -> int:
	var count := 0
	for i: int in _taken.size():
		for j: int in range(i + 1, _taken.size()):
			if (_signs[i] or _signs[j]) and _taken[i].intersects(_taken[j]):
				count += 1
	return count


func _collides(rect: Rect2) -> bool:
	var padded := rect.grow(GAP)
	for other: Rect2 in _taken:
		if padded.intersects(other):
			return true
	return false


func _on_screen(rect: Rect2) -> bool:
	return _screen.encloses(rect)


## [param rect] pushed back onto the screen where it sticks out (a sign wider than the screen keeps its left edge).
func _inside(rect: Rect2) -> Rect2:
	var moved := rect
	moved.position.x = clampf(moved.position.x, _screen.position.x, maxf(_screen.position.x, _screen.end.x - moved.size.x))
	moved.position.y = clampf(moved.position.y, _screen.position.y, maxf(_screen.position.y, _screen.end.y - moved.size.y))
	return moved
