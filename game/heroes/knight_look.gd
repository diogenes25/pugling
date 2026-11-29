extends HeroLook
## The hero as the KayKit knight (CC0): a rigged 3D model that turns where he walks and plays the pack's clips.
## knight_look.tscn inherits the model's scene and puts this script on its root. Instead of the sword he carries the
## one-handed crossbow of the rogue from the same pack (CC0), in the slot the sword hangs in.

const KEEP: Array[String] = ["Knight_", "Round_Shield"]
const CROSSBOW: String = "crossbow_1handed.gltf"
## Where the rogue holds it, relative to his right hand slot (from Rogue.glb).
const CROSSBOW_GRIP := Transform3D(Basis(Quaternion(0, 0.7071068, 0, 0.7071068)), Vector3(-0.1046, -0.0104, 0))

var _anim: AnimationPlayer
var _aiming: bool = false
# While a one-shot clip plays, walking and standing must not cut it off.
var _action_time: float = 0.0


func _ready() -> void:
	scale = Vector3.ONE * 0.8
	Models.keep_only(self, KEEP)
	_arm_crossbow()
	_anim = Models.animator(self)


func wear(skin: HeroSkin) -> void:
	if skin.tint != Color.WHITE:
		Models.tint(self, skin.tint)


func update(dt: float, moving: bool, yaw: float) -> void:
	_action_time -= dt
	if _action_time <= 0.0:
		# Standing while the thumb aims, he holds the crossbow up; walking, he keeps running and only turns.
		var pose := "Running_A" if moving else "1H_Ranged_Aiming" if _aiming else "Idle"
		Models.play(_anim, true, [pose, "Idle"])
	rotation = Vector3(0, yaw, 0)


func aim(aiming: bool) -> void:
	_aiming = aiming


func play(action: Action) -> void:
	match action:
		Action.PICK_UP:
			_act(0.5, ["PickUp", "Interact"])
		Action.LAY_DOWN:
			_act(0.4, ["PickUp", "Interact"])
		Action.GIVE:
			_act(0.6, ["Interact", "PickUp"])
		Action.SHOOT:
			_act(0.5, ["1H_Ranged_Shoot", "Throw"])
		Action.CHEER:
			_act(1.6, ["Cheer"])
		Action.VICTORY:
			Models.play(_anim, false, ["Cheer"])
		Action.DEFEAT:
			Models.play(_anim, false, ["Death_A"])
		# The knight has no clip for a graded word; he stays as he is.


## Hangs the crossbow next to the sword in the right hand slot; the sword itself is hidden by [constant KEEP].
func _arm_crossbow() -> void:
	var sword := find_child("1H_Sword", true, false) as Node3D
	if sword == null:
		return
	var crossbow := Models.character(CROSSBOW).instantiate() as Node3D
	crossbow.name = "Crossbow"
	crossbow.transform = CROSSBOW_GRIP
	sword.get_parent().add_child(crossbow)


func _act(seconds: float, clips: Array[String]) -> void:
	_action_time = seconds
	Models.play(_anim, false, clips)
