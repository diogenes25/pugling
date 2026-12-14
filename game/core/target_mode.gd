class_name TargetMode
extends RefCounted
## What a tower aims at among the skeletons in its reach (B-953): the one furthest along the road (the plain rule so
## far), the one that has just come, the nearest to the tower, or the toughest. The child sets it per tower; ties go to
## the one furthest along, so a mode never leaves a tower without a decision.

enum Mode { FIRST, LAST, NEAREST, STRONGEST }

## The buttons' words, in the order the button cycles.
const TITLES: Array[String] = ["Erster", "Letzter", "Nächster", "Stärkster"]


## One skeleton in reach, reduced to what a mode compares.
class Candidate:
	extends RefCounted

	## Distance still to go to the castle.
	var remaining: float

	## Distance to the tower.
	var distance: float

	## Hit points left.
	var hp: int

	func _init(road_left: float, from_tower: float, hit_points: int) -> void:
		remaining = road_left
		distance = from_tower
		hp = hit_points


## The index of the candidate the mode picks, -1 for none.
static func pick(mode: Mode, candidates: Array[Candidate]) -> int:
	var best := -1
	for i: int in candidates.size():
		if best < 0 or _better(mode, candidates[i], candidates[best]):
			best = i
	return best


## The mode after [param mode] in the button's cycle.
static func next(mode: Mode) -> Mode:
	return ((mode + 1) % TITLES.size()) as Mode


static func _better(mode: Mode, a: Candidate, b: Candidate) -> bool:
	match mode:
		Mode.LAST:
			if a.remaining != b.remaining:
				return a.remaining > b.remaining
		Mode.NEAREST:
			if a.distance != b.distance:
				return a.distance < b.distance
		Mode.STRONGEST:
			if a.hp != b.hp:
				return a.hp > b.hp
	return a.remaining < b.remaining
