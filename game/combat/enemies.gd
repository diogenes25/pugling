class_name Enemies
extends Node3D
## All enemies of a level: spawns them by the [WavePlan], walks them along the paths, and answers the towers'
## and the hero's question "whom do I shoot at".

## A defeated skeleton collapses into a heap of bones (the pack's skeleton clip, not a doll falling over) and sinks
## into the ground during its last SINK_SECONDS.
const DEATH_SECONDS: float = 1.8
const SINK_SECONDS: float = 0.5
const WALK_CLIPS: Array[String] = ["Walking_A", "Walking_B", "Running_A"]
const DEATH_CLIPS: Array[String] = ["Death_C_Skeletons", "Death_A"]

## The enemies on the map, the dying ones included.
var all: Array[Enemy] = []

var _def: LevelDef
## The waves of the run.
var waves: WavePlan
var _path_lengths: PackedFloat32Array = PackedFloat32Array()


## Binds the enemies to a map; call before the first frame.
func setup(def: LevelDef) -> void:
	_def = def
	waves = WavePlan.new(def.spawn_interval, def.monster_speed, def.paths.size(), Catalog.MINION, Catalog.WARRIOR, Catalog.BOSS)
	waves.runner = Catalog.RUNNER
	waves.shield = Catalog.SHIELD
	waves.healer = Catalog.HEALER
	for path: PackedVector2Array in def.paths:
		_path_lengths.append(Geo.length(path))


## Lets the wave plan decide whether an enemy comes now; returns the new one, or null.
func spawn(dt: float) -> Enemy:
	var next := waves.tick(dt, alive())
	if next == null:
		return null
	var enemy := Enemy.new()
	enemy.kind = next.kind
	enemy.path = next.path
	enemy.speed = next.speed
	enemy.hp = next.hp
	enemy.max_hp = next.hp
	enemy.node = Models.character(next.kind.model).instantiate() as Node3D
	enemy.node.scale = Vector3.ONE * next.kind.model_scale
	Models.keep_only(enemy.node, [next.kind.mesh_prefix])
	if next.kind.tint != Color.WHITE:
		Models.tint(enemy.node, next.kind.tint)
	enemy.heal.start(next.kind.heal_interval)
	enemy.anim = Models.animator(enemy.node)
	add_child(enemy.node)
	Models.play(enemy.anim, true, WALK_CLIPS)
	all.append(enemy)
	_place(enemy)
	return enemy


## Enemies still walking (the dying ones do not count).
func alive() -> int:
	var count := 0
	for enemy: Enemy in all:
		if not enemy.dying:
			count += 1
	return count


## Walks every enemy; returns how many reached the castle this frame (they are gone afterwards).
func move(dt: float) -> int:
	var arrived := 0
	for i: int in range(all.size() - 1, -1, -1):
		var enemy := all[i]
		if enemy.dying:
			enemy.dying_time -= dt
			if enemy.dying_time > 0.0:
				if enemy.dying_time < SINK_SECONDS:
					enemy.node.position.y -= dt * 1.2
				continue
			enemy.node.queue_free()
			all.remove_at(i)
			continue
		enemy.distance += enemy.speed * dt
		if enemy.distance < _path_lengths[enemy.path]:
			_place(enemy)
			continue
		enemy.node.queue_free()
		all.remove_at(i)
		arrived += 1
	return arrived


## Lets every healer on the map pulse when its time has come: each other living enemy within its radius that is
## hurt gets hit points back, never more than it came with. Returns the mended enemies of this frame.
func heal(dt: float) -> Array[Enemy]:
	var mended: Array[Enemy] = []
	for healer: Enemy in all:
		if healer.dying or healer.kind.heal_amount <= 0 or not healer.heal.tick(dt):
			continue
		healer.heal.start(healer.kind.heal_interval)
		for other: Enemy in all:
			if other == healer or other.dying or other.hp >= other.max_hp:
				continue
			if other.ground().distance_to(healer.ground()) > healer.kind.heal_radius:
				continue
			other.hp = EnemyRules.healed(other.hp, other.max_hp, healer.kind.heal_amount)
			mended.append(other)
	return mended


## Marks an enemy as defeated: it plays its death clip and is removed a moment later.
static func defeat(enemy: Enemy) -> void:
	enemy.dying = true
	enemy.dying_time = DEATH_SECONDS
	Models.play(enemy.anim, false, DEATH_CLIPS)


## Where an enemy is on its path, and its direction of travel.
func path_point(enemy: Enemy) -> Geo.PathPoint:
	return Geo.point_at(_def.paths[enemy.path], enemy.distance)


## The living enemy in reach that is closest to the castle (what a tower shoots at), or null; [param skip] are left
## out (the other arrows of a volley).
func foremost(from: Vector2, reach: float, skip: Array[Enemy] = []) -> Enemy:
	var best: Enemy = null
	for enemy: Enemy in all:
		if enemy.dying or skip.has(enemy):
			continue
		if enemy.ground().distance_to(from) <= reach and (best == null or enemy.remaining < best.remaining):
			best = enemy
	return best


## The living enemy in reach the [param mode] picks (B-953), or null; [param skip] are left out.
func pick(from: Vector2, reach: float, mode: TargetMode.Mode, skip: Array[Enemy] = []) -> Enemy:
	var found: Array[Enemy] = []
	var candidates: Array[TargetMode.Candidate] = []
	for enemy: Enemy in all:
		var distance := enemy.ground().distance_to(from)
		if not enemy.dying and not skip.has(enemy) and distance <= reach:
			found.append(enemy)
			candidates.append(TargetMode.Candidate.new(enemy.remaining, distance, enemy.hp))
	var index := TargetMode.pick(mode, candidates)
	return found[index] if index >= 0 else null


## The living enemy in reach that is closest to a point (what the hero shoots at), or null.
func nearest(from: Vector2, reach: float) -> Enemy:
	var best: Enemy = null
	var best_distance := INF
	for enemy: Enemy in all:
		var distance := enemy.ground().distance_to(from)
		if not enemy.dying and distance <= reach and distance < best_distance:
			best = enemy
			best_distance = distance
	return best


func _place(enemy: Enemy) -> void:
	var point := path_point(enemy)
	enemy.node.position = Geo.to3(point.pos, 0.05)
	enemy.node.rotation = Vector3(0, atan2(point.dir.x, point.dir.y), 0)
	enemy.remaining = _path_lengths[enemy.path] - enemy.distance
