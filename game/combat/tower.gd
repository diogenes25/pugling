class_name Tower
extends RefCounted
## A tower on the map: it shoots while it has ammo and asks for the word of one meaning.


## The rank it has reached.
func current() -> TowerRank:
	return kind.ranks[rank]


## How far it shoots, with its upgrades.
func reach() -> float:
	return UpgradeShop.reach(kind.attack_range, bought)


## The seconds between its shots, with its upgrades.
func interval() -> float:
	return UpgradeShop.interval(current().shot_interval, bought)

## What it is.
var kind: TowerKind

## Its place on the ground.
var pos: Vector2

## The meaning the tower asks for, or null when the run has no more.
var target: TowerTarget

## Its ammunition.
var ammo: TowerAmmo = TowerAmmo.new()

## Its level, grown by the value of the words it got and its kills.
var level: TowerLevel = TowerLevel.new()

## Its rank, an index into [member TowerKind.ranks].
var rank: int = 0

## Marks the top rank on the ground, or null.
var glow: Node3D

## What it aims at among the skeletons in reach (B-953); the child cycles it at the tower.
var mode: TargetMode.Mode = TargetMode.Mode.FIRST

## The upgrades it bought with the run's skeleton coins (B-1042), at most [constant Balance.MAX_UPGRADES].
var bought: Array[TowerUpgrade] = []

## The ring on the ground that shows how far it shoots, or null (an upgrade resizes it).
var range_ring: Node3D

## Its reload timer.
var reload: Cooldown = Cooldown.new()

## The tower's model in the scene (launch effects move it).
var model: Node3D

## The weapon on its top, or null for a rank without one (it goes with the model).
var weapon: TowerWeapon
