class_name TowerTarget
extends RefCounted
## A meaning a tower asks for, as the server names it. Which word fits is the server's secret.

## The server's id of the tower slot.
var tower_id: String

## The meaning shown on the tower.
var prompt: String

## What the word is worth for the tower: 3 for a new word down to 1 for a well learned one.
var value: int

## The server's token group the meaning belongs to (its place in the tower order divided by the group size), or -1
## when the server did not say (an older one). The words of that group are the only ones that can fit.
var group: int = -1


func _init(id: String, meaning: String, worth: int = Balance.DEFAULT_WORD_VALUE) -> void:
	tower_id = id
	prompt = meaning
	value = worth
