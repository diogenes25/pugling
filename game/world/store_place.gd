class_name StorePlace
extends RefCounted
## Where a map's store stands (B-1621, decision 1 of the father: in the middle of the map, off the skeletons' roads).
## On every map the middle itself lies on or beside a road, so the store takes the free spot nearest to the middle
## (the story's rule for that case). The maps keep the result in their store_spot; a rule test holds both together.

## A free spot keeps this much more than the store's radius from every road, as the level smoke always demanded.
const ROAD_CLEARANCE: float = 1.0

## ... this much more than the store's radius from every tower place, so tower and tent do not overlap.
const TOWER_CLEARANCE: float = Balance.TOWER_REACH

## ... this much more than the store's radius from the castle.
const CASTLE_CLEARANCE: float = 3.0

## ... and this much more than the store's radius from where the hero starts, so a run does not begin inside the
## store with the tent in his way.
const START_CLEARANCE: float = 1.0

## The search walks a grid of this step around the middle.
const STEP: float = 0.5


## Whether the store fits at [param at]: inside the map with its whole circle, clear of roads, towers, castle, the
## hero's start and water.
static func is_free(def: LevelDef, at: Vector2) -> bool:
	var edge := Balance.STORE_RADIUS + 1.0
	if at.x < edge or at.y < edge or at.x > def.size.x - edge or at.y > def.size.y - edge:
		return false
	for path: PackedVector2Array in def.paths:
		if Geo.dist_to_polyline(at, path) < Balance.STORE_RADIUS + ROAD_CLEARANCE:
			return false
	for spot: Vector2 in def.tower_spots:
		if spot.distance_to(at) < Balance.STORE_RADIUS + TOWER_CLEARANCE:
			return false
	if def.castle().distance_to(at) < Balance.STORE_RADIUS + CASTLE_CLEARANCE:
		return false
	if def.player_start.distance_to(at) < Balance.STORE_RADIUS + START_CLEARANCE:
		return false
	if def.river.size() >= 2 and Geo.dist_to_polyline(at, def.river) < MapInfo.RIVER_HALF_WIDTH + Balance.STORE_RADIUS:
		return false
	return true


## The free spots nearest to the middle of the map - one when the choice is clear, several when they tie (then the
## map's store place is a decision, not a rule).
static func nearest_free(def: LevelDef) -> Array[Vector2]:
	var middle := def.size / 2.0
	var best := INF
	var found: Array[Vector2] = []
	var reach := int(ceilf(maxf(def.size.x, def.size.y) / STEP))
	for i: int in range(-reach, reach + 1):
		for j: int in range(-reach, reach + 1):
			var at := middle + Vector2(i, j) * STEP
			if not is_free(def, at):
				continue
			var distance := at.distance_to(middle)
			if distance < best - 0.0001:
				best = distance
				found = [at]
			elif absf(distance - best) <= 0.0001:
				found.append(at)
	return found
