class_name MapInfo
extends RefCounted
## The ground truth a built map hands to the level: where the hero may walk. The towers add their footprints here.

## Half the width of the band of water that blocks the hero.
const RIVER_HALF_WIDTH: float = 2.1

## How close to a bridge point the river can be crossed.
const BRIDGE_REACH: float = 2.3

## The map this was built from.
var def: LevelDef

## Circles the hero cannot walk into (towers, the castle, the store's tent): x and y are the centre, z the radius.
var obstacles: Array[Vector3] = []


func _init(map: LevelDef) -> void:
	def = map


## Adds a circle the hero cannot walk into.
func block(at: Vector2, radius: float) -> void:
	obstacles.append(Vector3(at.x, at.y, radius))


## Whether a point lies in the river and not on a bridge.
func is_water(p: Vector2) -> bool:
	if def.river.size() < 2 or Geo.dist_to_polyline(p, def.river) >= RIVER_HALF_WIDTH:
		return false
	for bridge: Vector2 in def.bridges:
		if bridge.distance_to(p) < BRIDGE_REACH:
			return false
	return true


## Where a body of the given radius ends up when it tries to move by [param step] from [param from]. Blocked by a
## circle, it glides around it instead of stopping (B-1046: head-on the hero stood still at towers and the tent): the
## step turns along the circle's edge, to the side the step leans to, and keeps its length. Against the map's edge or
## the water it slides along one axis as before; with no way at all it stays where it is.
func slide(from: Vector2, step: Vector2, radius: float) -> Vector2:
	if walkable(from + step, radius):
		return from + step
	var blocker := _blocker(from + step, radius)
	if blocker != Vector3.INF:
		var away := (from - Vector2(blocker.x, blocker.y)).normalized()
		var along := away.orthogonal()
		var side := signf(step.dot(along))
		# Straight at the centre the step leans to no side; one fixed side keeps the hero from trembling in place.
		var around := along * (side if side != 0.0 else 1.0) * step.length()
		if walkable(from + around, radius):
			return from + around
	if walkable(from + Vector2(step.x, 0), radius):
		return from + Vector2(step.x, 0)
	if walkable(from + Vector2(0, step.y), radius):
		return from + Vector2(0, step.y)
	return from


## The obstacle a body of the given radius at [param p] runs into most deeply, Vector3.INF for none.
func _blocker(p: Vector2, radius: float) -> Vector3:
	var deepest := Vector3.INF
	var depth := 0.0
	for obstacle: Vector3 in obstacles:
		var overlap := obstacle.z + radius - Vector2(obstacle.x, obstacle.y).distance_to(p)
		if overlap > depth:
			depth = overlap
			deepest = obstacle
	return deepest


## Whether a body of the given radius can stand at [param p]: inside the map, not in the water, clear of obstacles.
func walkable(p: Vector2, radius: float) -> bool:
	if p.x < radius or p.y < radius or p.x > def.size.x - radius or p.y > def.size.y - radius or is_water(p):
		return false
	for obstacle: Vector3 in obstacles:
		if Vector2(obstacle.x, obstacle.y).distance_to(p) < obstacle.z + radius:
			return false
	return true
