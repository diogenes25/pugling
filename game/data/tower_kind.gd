class_name TowerKind
extends Resource
## One kind of tower as data (tower.tres, castle_tower.tres): its reach and its ranks. Every tower starts at the
## first rank and grows through the others; see [TowerRank].

## Name for logs.
@export var id: String = ""

## How far the tower shoots.
@export var attack_range: float = 8.0

## Radius the hero cannot walk into.
@export var footprint: float = 1.0

## The ranks from the first to the top one.
@export var ranks: Array[TowerRank]


## The highest rank a tower of this level and these correct words has reached (an index into [member ranks]).
func rank_for(level: TowerLevel) -> int:
	var reached := 0
	for i: int in ranks.size():
		if level.level >= ranks[i].from_level and level.words >= ranks[i].min_words:
			reached = i
	return reached
