class_name TowerWeapon
extends Node3D
## The weapon on a tower's top (see [member TowerRank.weapon]): it turns to the skeleton it is after and plays its
## shot, so a child sees where a tower shoots and when. Built from plain shapes in code - the packs have no such
## model. Its nose points along -Z; [method muzzle] is where the projectile leaves it.

## How fast it swings round, in radians per second: quick enough to follow a runner, slow enough to be seen turning.
const TURN_SPEED: float = 7.0

## Wood, darker wood, iron and rope: the weapons' colours.
const WOOD: Color = Color(0.62, 0.4, 0.2)
const DARK_WOOD: Color = Color(0.36, 0.22, 0.11)
const IRON: Color = Color(0.22, 0.22, 0.25)
const ROPE: Color = Color(0.93, 0.88, 0.72)

## The direction it turns to, as an angle about the up axis.
var _heading: float = 0.0

## Where the projectile leaves it; placed by the weapon that is built.
var _muzzle: Node3D = Node3D.new()

static var _materials: Dictionary[Color, StandardMaterial3D] = {}


## The weapon named by a rank ("ballista", "cannon"), or null for a name without one.
static func build(weapon: String) -> TowerWeapon:
	match weapon:
		"ballista":
			return Ballista.new()
		"cannon":
			return Cannon.new()
	return null


## Turns it towards a point in the world over the next frames (see [method turn]).
func aim(at: Vector3) -> void:
	var to := at - global_position
	if Vector2(to.x, to.z).length() > 0.01:
		_heading = atan2(-to.x, -to.z)


## Swings it a step towards where it aims.
func turn(dt: float) -> void:
	rotation.y = rotate_toward(rotation.y, _heading, TURN_SPEED * dt)


## Turns it at once to where it aims: a shot always leaves the way the weapon points.
func face() -> void:
	rotation.y = _heading


## Where the projectile leaves it, in the world.
func muzzle() -> Vector3:
	return _muzzle.global_position


## The way its nose points, in the world.
func forward() -> Vector3:
	return -_muzzle.global_basis.z.normalized()


## Plays the shot; [param reload] is the time until the next one may go, which the weapon fills with getting ready.
func fire(_reload: float) -> void:
	pass


## A box of [param size] in one colour, at [param at] below [param parent].
static func box(parent: Node3D, size: Vector3, at: Vector3, color: Color) -> MeshInstance3D:
	var mesh := BoxMesh.new()
	mesh.size = size
	return _put(parent, mesh, at, color)


## An upright cylinder (or cone, with a zero top) in one colour, at [param at] below [param parent].
static func cylinder(parent: Node3D, bottom: float, top: float, height: float, at: Vector3, color: Color) -> MeshInstance3D:
	var mesh := CylinderMesh.new()
	mesh.bottom_radius = bottom
	mesh.top_radius = top
	mesh.height = height
	mesh.radial_segments = 12
	mesh.rings = 1
	return _put(parent, mesh, at, color)


## A ball in one colour, at [param at] below [param parent].
static func ball(parent: Node3D, radius: float, at: Vector3, color: Color) -> MeshInstance3D:
	var mesh := SphereMesh.new()
	mesh.radius = radius
	mesh.height = radius * 2.0
	mesh.radial_segments = 10
	mesh.rings = 5
	return _put(parent, mesh, at, color)


## Stretches a thin node (a unit long along Z) between two points of its parent: a bow string.
static func span(node: Node3D, from: Vector3, to: Vector3) -> void:
	var along := to - from
	node.position = (from + to) * 0.5
	if along.length() < 0.001:
		node.scale = Vector3(1, 1, 0.001)
		return
	node.basis = Basis.looking_at(along, Vector3.UP if absf(along.normalized().y) < 0.99 else Vector3.RIGHT)
	node.scale = Vector3(1, 1, along.length())


static func _put(parent: Node3D, mesh: Mesh, at: Vector3, color: Color) -> MeshInstance3D:
	if not _materials.has(color):
		var material := StandardMaterial3D.new()
		material.albedo_color = color
		material.roughness = 0.8
		_materials[color] = material
	var instance := MeshInstance3D.new()
	instance.mesh = mesh
	instance.material_override = _materials[color]
	instance.position = at
	parent.add_child(instance)
	return instance
