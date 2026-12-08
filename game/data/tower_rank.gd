class_name TowerRank
extends Resource
## One rank of a tower as data (rank_wood.tres ... rank_master.tres): the level and the correct words it takes, how
## the tower looks and what it shoots. A tower grows visibly through its ranks - the level (a number) is the small
## step inside a rank, the rank is the big one you can see.

## What the rank is called on the banner ("Steinturm").
@export var title: String = ""

## The tower's level from which the rank is reached.
@export var from_level: int = 1

## Correct words the tower must have got for the rank: kills raise the level too, but only learning opens a rank.
@export var min_words: int = 0

## Model from the scenery pack.
@export var model: String = ""

## Model scale.
@export var model_scale: float = 1.6

## What it shoots.
@export var shot: ProjectileKind

## Seconds between two shots.
@export var shot_interval: float = 0.8

## Height the projectile leaves the tower at, when the rank has no [member weapon] (a weapon has its own muzzle).
@export var muzzle_height: float = 3.6

## The weapon on the tower's top that turns to the target and plays the shot: "ballista", "cannon" or "" for none
## (see [TowerWeapon]). The model's roof gives way to a wooden platform for it.
@export var weapon: String = ""

## A shot comes with a muzzle flash, smoke and a recoil of the model (see level/feedback.gd).
@export var blast: bool = false

## Projectiles per shot, each at another enemy when there are enough in reach.
@export var volley: int = 1

## A golden ring on the ground marks the top rank.
@export var glow: bool = false

## The line the feedback shows when the tower reaches the rank.
@export var news: String = ""
