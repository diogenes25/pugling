class_name AimLine
extends RefCounted
## Where the aim line of the right thumb leads (idea of the father, 2026-11-28: with a word in hand, aiming at a tower
## and letting go hands the word over - a quick way to assign it). Pure geometry on the ground plane, so the rule is
## tested without a level.


## The index of the first of [param towers] the line from [param from] along [param direction] runs into within
## [param reach], or -1. A tower counts when the line passes within [param radius] of it. Skeletons on the line
## do not matter (wish of the father, 2026-11-29): towers stand at the road, so from the third wave on one was
## always in the way and the throw turned into a bolt. Whoever carries a word and wants to shoot taps instead.
static func tower_hit(from: Vector2, direction: Vector2, towers: PackedVector2Array, reach: float, radius: float) -> int:
	if direction.length() < 0.001:
		return -1
	var dir := direction.normalized()
	var best := -1
	var best_along := INF
	for i: int in towers.size():
		var along := _along(from, dir, towers[i], reach, radius)
		if along >= 0.0 and along < best_along:
			best = i
			best_along = along
	return best


## How far along the line [param point] lies, when the line passes within [param radius] of it no further than
## [param reach] ahead; -1 otherwise.
static func _along(from: Vector2, dir: Vector2, point: Vector2, reach: float, radius: float) -> float:
	var to := point - from
	var along := to.dot(dir)
	if along < 0.0 or along > reach:
		return -1.0
	if absf(to.cross(dir)) > radius:
		return -1.0
	return along
