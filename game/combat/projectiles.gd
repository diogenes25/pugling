class_name Projectiles
extends Node3D
## All projectiles in flight. They home in on their target: straight like an arrow, or in a bow like a catapult stone
## (see [member ProjectileKind.arc]) - or, the hero's bolts, straight where he aimed. What a hit does is the level's
## business ([method Level._on_hit]).


## A projectile that reached its living target.
class Hit:
	extends RefCounted

	## The projectile.
	var projectile: Projectile

	## Where it struck.
	var at: Vector3


var _flying: Array[Projectile] = []
var _sphere: SphereMesh = SphereMesh.new()
var _materials: Dictionary[ProjectileKind, StandardMaterial3D] = {}


func _init() -> void:
	_sphere.radius = 0.16
	_sphere.height = 0.32
	_sphere.radial_segments = 8
	_sphere.rings = 4


## Launches a projectile from a point at a target; [param damage_bonus] is added to the kind's damage.
func fire(kind: ProjectileKind, shooter: Projectile.Shooter, from: Vector3, target: Enemy, damage_bonus: int = 0) -> Projectile:
	var projectile := Projectile.new()
	projectile.kind = kind
	projectile.damage = kind.damage + damage_bonus
	projectile.from = shooter
	projectile.target = target
	projectile.track = from
	projectile.node = _body(kind)
	projectile.node.position = from
	projectile.node.scale = Vector3.ONE * kind.size
	add_child(projectile.node)
	_point(projectile.node, target.node.position + Vector3(0, 1, 0) - from)
	_add_trails(projectile.node, kind)
	_flying.append(projectile)
	return projectile


## Launches an aimed bolt: straight along [param direction] (ground plane) for up to [param reach] units; it hits the
## first living enemy that comes within [constant Balance.HERO_HIT_RADIUS] of it.
func fire_aimed(kind: ProjectileKind, shooter: Projectile.Shooter, from: Vector3, direction: Vector2, reach: float,
		damage_bonus: int = 0) -> Projectile:
	var projectile := Projectile.new()
	projectile.kind = kind
	projectile.damage = kind.damage + damage_bonus
	projectile.from = shooter
	projectile.aim = Vector3(direction.x, 0, direction.y).normalized()
	projectile.reach = reach
	projectile.track = from
	projectile.node = _body(kind)
	projectile.node.position = from
	projectile.node.scale = Vector3.ONE * kind.size
	add_child(projectile.node)
	_point(projectile.node, projectile.aim)
	_add_trails(projectile.node, kind)
	_flying.append(projectile)
	return projectile


## Flies every projectile; returns the ones that reached a living target this frame, in the order they arrived.
## [param enemies] are what an aimed bolt can run into.
func move(dt: float, enemies: Array[Enemy] = []) -> Array[Hit]:
	var hits: Array[Hit] = []
	for i: int in range(_flying.size() - 1, -1, -1):
		var projectile := _flying[i]
		if projectile.aim != Vector3.ZERO:
			var hit := _fly_aimed(projectile, dt, enemies)
			if hit != null:
				hits.append(hit)
			if hit != null or projectile.reach <= 0.0:
				projectile.node.queue_free()
				_flying.remove_at(i)
			continue
		var target := projectile.target
		# The skeleton may be gone already (freed after its death); the projectile then just fizzles where it is.
		var alive := is_instance_valid(target.node) and not target.dying
		var dest := target.node.position + Vector3(0, 1, 0) if alive else projectile.track
		var to := dest - projectile.track
		var step := projectile.kind.speed * dt
		if to.length() > step:
			projectile.track += to.normalized() * step
			projectile.flown += step
			# The bow: highest halfway between launch and target, measured on what is still to fly.
			var share := projectile.flown / (projectile.flown + to.length())
			projectile.node.position = projectile.track + Vector3.UP * (projectile.kind.arc * 4 * share * (1 - share))
			if projectile.kind.arc > 0.0:
				projectile.node.rotate_x(6 * dt)
			else:
				_point(projectile.node, to)
			continue
		projectile.node.queue_free()
		_flying.remove_at(i)
		if not alive:
			continue
		var hit := Hit.new()
		hit.projectile = projectile
		hit.at = dest
		hits.append(hit)
	return hits


## Moves an aimed bolt one frame in small steps, so a fast bolt cannot jump over a skeleton; returns its hit or null.
func _fly_aimed(projectile: Projectile, dt: float, enemies: Array[Enemy]) -> Hit:
	var left := minf(projectile.kind.speed * dt, projectile.reach)
	while left > 0.0:
		var step := minf(left, Balance.HERO_HIT_RADIUS * 0.5)
		left -= step
		projectile.reach -= step
		projectile.flown += step
		projectile.track += projectile.aim * step
		projectile.node.position = projectile.track
		var at := Vector2(projectile.track.x, projectile.track.z)
		for enemy: Enemy in enemies:
			if enemy.dying or not is_instance_valid(enemy.node):
				continue
			if enemy.ground().distance_to(at) <= Balance.HERO_HIT_RADIUS:
				projectile.target = enemy
				var hit := Hit.new()
				hit.projectile = projectile
				hit.at = enemy.node.position + Vector3(0, 1, 0)
				return hit
	return null


## Hangs the sparks of a burning projectile and the kind's trail on its node.
static func _add_trails(node: Node3D, kind: ProjectileKind) -> void:
	if kind.burning:
		node.add_child(Fx.trail(kind.color))
	if kind.trail.a > 0.0:
		node.add_child(Fx.streak(kind.trail))


## Turns a projectile's node so its nose points along [param direction].
static func _point(node: Node3D, direction: Vector3) -> void:
	if direction.length() > 0.001 and absf(direction.normalized().y) < 0.99:
		node.basis = Basis.looking_at(direction).scaled(node.scale)


func _body(kind: ProjectileKind) -> Node3D:
	if kind.prop != "":
		# The pack's arrow is long along y with its point at -y; the holder's -z is the direction of flight.
		var holder := Node3D.new()
		var arrow := Models.character(kind.prop).instantiate() as Node3D
		arrow.rotation = Vector3(PI / 2, 0, 0)
		arrow.scale = Vector3.ONE * 1.8
		holder.add_child(arrow)
		return holder
	if kind.model != "":
		return Models.scenery(kind.model).instantiate() as Node3D
	if not _materials.has(kind):
		_materials[kind] = Fx.unshaded(kind.color)
	var ball := MeshInstance3D.new()
	ball.mesh = _sphere
	ball.material_override = _materials[kind]
	ball.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	return ball
