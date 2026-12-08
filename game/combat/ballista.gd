class_name Ballista
extends TowerWeapon
## The first rank's weapon: a big crossbow on a post. A shot lets the string snap forward and the bolt is gone; then
## the string is drawn back, the arms bend and a new bolt is laid on - a loaded ballista waits drawn.

## Where the bow arms sit on the stock, and how long one arm is.
const ARM_ROOT: Vector3 = Vector3(0, 0.3, -0.34)
const ARM_LENGTH: float = 0.5
## How far the arms bend back: loose after the shot, drawn when loaded.
const BEND_LOOSE: float = 0.18
const BEND_DRAWN: float = 0.62
## Where the string's middle sits when drawn, along the stock.
const NUT_DRAWN: float = 0.3
## Height of the rail the bolt lies on.
const RAIL: float = 0.36

var _left_arm: Node3D = Node3D.new()
var _right_arm: Node3D = Node3D.new()
var _left_string: Node3D
var _right_string: Node3D
var _nut: Node3D
var _bolt: Node3D = Node3D.new()
var _frame: Node3D = Node3D.new()

## 0 after the shot, 1 drawn and loaded.
var _tension: float = 1.0

## Whether the last shot left a drawn and loaded bow (for tests: a shot from a half drawn one looks wrong).
var shot_drawn: bool = false


func _init() -> void:
	add_child(_frame)
	TowerWeapon.cylinder(self, 0.08, 0.06, 0.26, Vector3(0, 0.13, 0), TowerWeapon.DARK_WOOD)
	TowerWeapon.box(_frame, Vector3(0.16, 0.1, 0.92), Vector3(0, 0.28, 0), TowerWeapon.WOOD)
	TowerWeapon.box(_frame, Vector3(0.05, 0.03, 0.8), Vector3(0, RAIL - 0.03, -0.02), TowerWeapon.DARK_WOOD)
	TowerWeapon.box(_frame, Vector3(0.2, 0.14, 0.1), ARM_ROOT, TowerWeapon.IRON)
	TowerWeapon.cylinder(_frame, 0.05, 0.05, 0.22, Vector3(0, 0.28, 0.44), TowerWeapon.IRON).rotation.z = PI / 2
	for arm: Node3D in [_left_arm, _right_arm]:
		_frame.add_child(arm)
		arm.position = ARM_ROOT
	var limb := TowerWeapon.box(_left_arm, Vector3(ARM_LENGTH, 0.06, 0.07), Vector3(-ARM_LENGTH / 2, 0, 0), TowerWeapon.WOOD)
	limb.rotation.z = -0.06
	limb = TowerWeapon.box(_right_arm, Vector3(ARM_LENGTH, 0.06, 0.07), Vector3(ARM_LENGTH / 2, 0, 0), TowerWeapon.WOOD)
	limb.rotation.z = 0.06
	TowerWeapon.ball(_left_arm, 0.045, Vector3(-ARM_LENGTH, 0, 0), TowerWeapon.IRON)
	TowerWeapon.ball(_right_arm, 0.045, Vector3(ARM_LENGTH, 0, 0), TowerWeapon.IRON)
	_left_string = _rope()
	_right_string = _rope()
	_nut = TowerWeapon.box(_frame, Vector3(0.07, 0.05, 0.05), Vector3.ZERO, TowerWeapon.IRON)
	# The bolt: a shaft with an iron head and pale fletching, lying on the rail in front of the string.
	_frame.add_child(_bolt)
	TowerWeapon.box(_bolt, Vector3(0.035, 0.035, 0.7), Vector3.ZERO, TowerWeapon.DARK_WOOD)
	TowerWeapon.cylinder(_bolt, 0.05, 0.0, 0.14, Vector3(0, 0, -0.41), TowerWeapon.IRON).rotation.x = -PI / 2
	TowerWeapon.box(_bolt, Vector3(0.13, 0.01, 0.12), Vector3(0, 0, 0.28), TowerWeapon.ROPE)
	_frame.add_child(_muzzle)
	_muzzle.position = Vector3(0, RAIL, -0.6)
	_layout(1.0)


## The string snaps forward, the arms spring and the frame kicks back; the rest of [param reload] draws it again.
func fire(reload: float) -> void:
	face()
	shot_drawn = _bolt.visible and is_equal_approx(_tension, 1.0)
	_bolt.visible = false
	var tween := create_tween()
	tween.tween_method(_layout, _tension, 0.0, 0.05)
	tween.parallel().tween_property(_frame, "position:z", 0.09, 0.05)
	tween.tween_property(_frame, "position:z", 0.0, 0.2).set_trans(Tween.TRANS_SINE)
	# Drawing takes most of the pause between two shots, so the next shot follows a drawn bow.
	var draw := maxf(reload * 0.7 - 0.25, 0.15)
	tween.tween_method(_layout, 0.0, 1.0, draw).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN_OUT)
	tween.tween_callback(_load)


## Whether a bolt lies ready (for tests).
func loaded() -> bool:
	return _bolt.visible


func _load() -> void:
	_bolt.visible = true
	_bolt.scale = Vector3(0.3, 0.3, 0.3)
	create_tween().tween_property(_bolt, "scale", Vector3.ONE, 0.12).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)


## Puts arms, string and bolt where [param tension] has them.
func _layout(tension: float) -> void:
	_tension = tension
	var bend := lerpf(BEND_LOOSE, BEND_DRAWN, tension)
	_left_arm.rotation = Vector3(0, bend, 0)
	_right_arm.rotation = Vector3(0, -bend, 0)
	var reach := Vector3(-ARM_LENGTH * cos(bend), 0, ARM_LENGTH * sin(bend))
	var left_tip := ARM_ROOT + reach
	var right_tip := ARM_ROOT + Vector3(-reach.x, 0, reach.z)
	var nut := Vector3(0, RAIL, lerpf(left_tip.z + 0.02, NUT_DRAWN, tension))
	_nut.position = nut
	TowerWeapon.span(_left_string, left_tip, nut)
	TowerWeapon.span(_right_string, right_tip, nut)
	_bolt.position = Vector3(0, RAIL + 0.02, nut.z - 0.36)


func _rope() -> Node3D:
	return TowerWeapon.box(_frame, Vector3(0.022, 0.022, 1.0), Vector3.ZERO, TowerWeapon.ROPE)
