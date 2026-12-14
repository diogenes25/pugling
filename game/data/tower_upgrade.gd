class_name TowerUpgrade
extends Resource
## One upgrade a tower can buy with the run's skeleton coins (B-1042): an ability, never ammunition - a tower still
## shoots only with the words it learned. The factors multiply, the extra arrows add; a field left at its default
## changes nothing.

## Name for logs and for the buy button.
@export var id: String = ""

## What the button says ("Reichweite").
@export var title: String = ""

## The line the feedback shows when it is bought.
@export var news: String = ""

## Multiplies how far the tower shoots.
@export var range_factor: float = 1.0

## Multiplies the seconds between two shots (below 1: faster).
@export var interval_factor: float = 1.0

## More arrows with every shot; each one costs its own ammunition, so the upgrade never makes a shot cheaper.
@export var extra_volley: int = 0
