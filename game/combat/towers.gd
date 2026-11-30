class_name Towers
extends Node3D
## All towers of a level: places them on the map's tower spots, lets them shoot, and shows each one's rank - the
## model and the projectile change when a tower reaches the next one.


## A shot a tower just fired.
class Shot:
	extends RefCounted

	## The tower.
	var tower: Tower

	## The projectile on its way.
	var projectile: Projectile


## The towers, in the order of the map's tower spots, and the castle last.
var all: Array[Tower] = []

## The castle as a tower, or null.
var castle: Tower

## The first wave in which the castle shoots (see [constant Balance.CASTLE_FROM_WAVE]); a test may bring it forward.
var castle_from_wave: int = Balance.CASTLE_FROM_WAVE


## Builds one tower of [param kind] per spot, at its first rank, and the castle as a tower of [param castle_kind]
## when one is given. [param next_target] hands out the meanings in the server's order (it returns a [TowerTarget] or
## null) - the castle asks like every tower.
func setup(def: LevelDef, map: MapInfo, kind: TowerKind, next_target: Callable, castle_kind: TowerKind = null) -> void:
	for i: int in def.tower_spots.size():
		var tower := Tower.new()
		tower.kind = kind
		tower.pos = def.tower_spots[i]
		_dress(tower)
		add_child(Fx.ring(Geo.to3(tower.pos, 0.06), kind.attack_range, Color(1, 1, 1, 0.13)))
		map.block(tower.pos, kind.footprint)
		tower.target = next_target.call()
		all.append(tower)
	if castle_kind == null:
		return
	# The castle never runs dry, so it rises slower; the map builder already put its model there and blocked it.
	castle = Tower.new()
	castle.kind = castle_kind
	castle.pos = def.castle()
	castle.ammo.unlimited = true
	castle.level.factor = Balance.CASTLE_LEVEL_FACTOR
	add_child(Fx.ring(Geo.to3(castle.pos, 0.06), castle_kind.attack_range, Color(1, 1, 1, 0.13)))
	castle.target = next_target.call()
	all.append(castle)


## Lets every loaded tower with an enemy in range fire its rank's projectile; returns the shots of this frame.
func shoot(dt: float, enemies: Enemies, projectiles: Projectiles, wave: int = 0) -> Array[Shot]:
	var shots: Array[Shot] = []
	for tower: Tower in all:
		if not tower.reload.tick(dt) or tower.ammo.empty():
			continue
		if tower == castle and wave < castle_from_wave:
			continue
		var enemy := enemies.foremost(tower.pos, tower.kind.attack_range)
		if enemy == null:
			continue
		var rank := tower.current()
		tower.reload.start(rank.shot_interval)
		tower.ammo.use(Balance.shot_cost(wave))
		# A volley spreads over the enemies in reach; with fewer of them the rest fly at the foremost.
		var aimed: Array[Enemy] = [enemy]
		for i: int in rank.volley - 1:
			var next := enemies.foremost(tower.pos, tower.kind.attack_range, aimed)
			aimed.append(next if next != null else enemy)
		for target: Enemy in aimed:
			var shot := Shot.new()
			shot.tower = tower
			shot.projectile = projectiles.fire(rank.shot, Projectile.Shooter.TOWER, Geo.to3(tower.pos, rank.muzzle_height), target,
					tower.level.damage_bonus())
			shot.projectile.tower = tower
			shots.append(shot)
	return shots


## The place of [param tower] on the field as the server counts it (B-1159): its index among the towers of the map's
## spots, -1 for the castle and for a tower that is not one of these.
func slot_of(tower: Tower) -> int:
	return -1 if tower == null or tower == castle else all.find(tower)


## Moves a tower up to the rank its level and words have reached; returns whether it rose. The model is swapped in
## place.
func promote(tower: Tower) -> bool:
	var reached := tower.kind.rank_for(tower.level)
	if reached <= tower.rank:
		return false
	tower.rank = reached
	_dress(tower)
	return true


## The nearest tower within reach that still asks for a word, or null.
func nearest_asking(from: Vector2, reach: float) -> Tower:
	var best: Tower = null
	var best_distance := INF
	for tower: Tower in all:
		var distance := tower.pos.distance_to(from)
		if tower.target != null and distance <= reach and distance < best_distance:
			best = tower
			best_distance = distance
	return best


## The nearest tower within reach that the server says can be upgraded (B-1159), or null. Never the castle.
func nearest_ready(from: Vector2, reach: float) -> Tower:
	var best: Tower = null
	var best_distance := INF
	for tower: Tower in all:
		var distance := tower.pos.distance_to(from)
		if tower != castle and tower.level.upgrade_ready and distance <= reach and distance < best_distance:
			best = tower
			best_distance = distance
	return best


## Puts the model of the tower's rank on its spot, and the golden ring for the top rank. A rank without a model (the
## castle's) keeps what the map shows.
func _dress(tower: Tower) -> void:
	var rank := tower.current()
	if rank.model == "":
		return
	if tower.model != null:
		tower.model.queue_free()
	tower.model = Models.scenery(rank.model).instantiate() as Node3D
	tower.model.position = Geo.to3(tower.pos)
	tower.model.scale = Vector3.ONE * rank.model_scale
	add_child(tower.model)
	if rank.glow and tower.glow == null:
		tower.glow = Fx.ring(Geo.to3(tower.pos, 0.1), 1.8, Color(UiKit.GOLD, 0.8))
		add_child(tower.glow)
