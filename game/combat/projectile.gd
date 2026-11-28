class_name Projectile
extends RefCounted
## One projectile in flight.

## Who fired a projectile: decides what a kill counts for and how it sounds.
enum Shooter {
	## A tower.
	TOWER,
	## The hero's sword (it fires nothing, but a kill counts the same way).
	HERO,
}

## What it is.
var kind: ProjectileKind

## Hit points its hit takes: the kind's damage plus the shooting tower's level bonus.
var damage: int = 1

## Who fired it.
var from: Shooter

## The tower that fired it (null for anything else): a kill counts for that tower.
var tower: Tower

## The enemy it flies at.
var target: Enemy

## Its node in the scene.
var node: Node3D

## Where the projectile is on its straight line to the target; the node is lifted off it by the arc.
var track: Vector3

## Distance flown along the track.
var flown: float = 0.0
