class_name AimLine
extends RefCounted
## Where the aim line of the right thumb leads (idea of the father, 2026-11-28: with a word in hand, aiming at a tower
## and letting go hands the word over - a quick way to assign it). Pure geometry on the ground plane, so the rule is
## tested without a level.


## The index of the first of [param towers] the line from [param from] along [param direction] runs into within
## [param reach], or -1. A tower counts when the line passes within [param radius] of it. A living enemy in
## [param enemies] standing on the line before the tower takes the shot instead: then it is -1, the bolt is meant
## for the skeleton and no word is given away by accident.
static func tower_hit(from: Vector2, direction: Vector2, towers: PackedVector2Array, enemies: PackedVector2Array,
		reach: float, radius: float) -> int:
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
	if best < 0:
		return -1
	for enemy: Vector2 in enemies:
		var along := _along(from, dir, enemy, best_along, Balance.HERO_HIT_RADIUS)
		if along >= 0.0:
			return -1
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
