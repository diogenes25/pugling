class_name Cannon
extends TowerWeapon
## The second rank's weapon: an iron cannon on a wooden carriage. A shot throws the barrel back and it rolls into
## place again; the fire and smoke at its mouth are the level's (see level/feedback.gd).

## How far the barrel jumps back on a shot.
const KICK: float = 0.16
## The barrel points a little upwards.
const LIFT: float = 0.14

var _barrel: Node3D = Node3D.new()
var _carriage: Node3D = Node3D.new()


func _init() -> void:
	add_child(_carriage)
	TowerWeapon.box(_carriage, Vector3(0.34, 0.16, 0.52), Vector3(0, 0.12, 0.04), TowerWeapon.DARK_WOOD)
	for side: float in [-1.0, 1.0]:
		for z: float in [-0.14, 0.22]:
			var wheel := TowerWeapon.cylinder(_carriage, 0.12, 0.12, 0.06, Vector3(side * 0.2, 0.12, z), TowerWeapon.WOOD)
			wheel.rotation.z = PI / 2
	_carriage.add_child(_barrel)
	_barrel.position = Vector3(0, 0.3, 0)
	_barrel.rotation.x = LIFT
	# The tube lies along -Z: a cylinder stands on Y, a quarter turn about X lays its top to the front.
	TowerWeapon.cylinder(_barrel, 0.11, 0.085, 0.7, Vector3(0, 0, -0.16), TowerWeapon.IRON).rotation.x = -PI / 2
	TowerWeapon.cylinder(_barrel, 0.11, 0.11, 0.07, Vector3(0, 0, -0.49), TowerWeapon.IRON).rotation.x = -PI / 2
	TowerWeapon.cylinder(_barrel, 0.125, 0.125, 0.06, Vector3(0, 0, 0.12), TowerWeapon.IRON).rotation.x = -PI / 2
	TowerWeapon.ball(_barrel, 0.075, Vector3(0, 0, 0.24), TowerWeapon.IRON)
	TowerWeapon.ball(_barrel, 0.06, Vector3(0, 0, -0.535), Color(0.05, 0.05, 0.05))
	_barrel.add_child(_muzzle)
	_muzzle.position = Vector3(0, 0, -0.58)


## The barrel jumps back and rolls forward again; the whole gun jolts.
func fire(_reload: float) -> void:
	face()
	var tween := create_tween()
	tween.tween_property(_barrel, "position:z", KICK, 0.04)
	tween.parallel().tween_property(_barrel, "rotation:x", LIFT + 0.18, 0.04)
	tween.parallel().tween_property(_carriage, "position:z", 0.05, 0.04)
	tween.tween_property(_barrel, "position:z", 0.0, 0.45).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
	tween.parallel().tween_property(_barrel, "rotation:x", LIFT, 0.3).set_trans(Tween.TRANS_SINE)
	tween.parallel().tween_property(_carriage, "position:z", 0.0, 0.3).set_trans(Tween.TRANS_SINE)


## How far the barrel is back from its place (for tests).
func kicked() -> float:
	return _barrel.position.z
