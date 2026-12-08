class_name ProjectileKind
extends Resource
## One kind of projectile as data (bolt.tres, fire_arrow.tres, boulder.tres, fire_boulder.tres, master_boulder.tres).

## Name for logs and for picking the sound.
@export var id: String = ""

## Colour of the projectile and its hit sparks.
@export var color: Color = Color.WHITE

## Scale of the projectile.
@export var size: float = 1.0

## Flight speed in units per second.
@export var speed: float = 20.0

## Hit points one hit takes.
@export var damage: int = 1

## A model from the scenery pack instead of the plain sphere ("" for the sphere).
@export var model: String = ""

## A prop from the character pack that flies nose first, by file name ("" for none): the arrow. It wins over
## [member model].
@export var prop: String = ""

## Height of the bow the projectile flies, in units; 0 flies straight (arrows), more is a lobbed stone.
@export var arc: float = 0.0

## Leaves a trail of sparks while it flies.
@export var burning: bool = false

## A thin trail it leaves in the air, so a fast shot can be followed with the eye; alpha 0 leaves none.
@export var trail: Color = Color(1, 1, 1, 0)

## Enemies within this radius of the hit take one point too (the master catapult's fire); 0 hits only the target.
@export var splash: float = 0.0
