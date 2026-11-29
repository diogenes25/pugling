class_name TowerRun
extends RefCounted
## A run as the server started it: the goal, the queue of tower meanings and the words that can drop.

## The server's id of the run.
var run_id: int

## The plan position the words come from.
var plan_position_id: int

## Correct words needed for the level.
var goal: int

## Meanings in the order the towers ask for them.
var towers: Array[TowerTarget] = []

## The words that drop as books.
var tokens: Array[TowerToken] = []

## The server shuffles the tokens only within groups of this size along the tower order. A server that does not say
## it gets [constant Balance.DEFAULT_TOKEN_GROUP]: it has grouped by six since B-853, it just did not name the size.
var token_group: int = 0


## Reads the answer of "POST tower-game/runs". JSON numbers arrive as float, hence the int().
static func from_json(json: Dictionary) -> TowerRun:
	var run := TowerRun.new()
	run.run_id = int(json.get("runId", 0))
	run.plan_position_id = int(json.get("planPositionId", 0))
	run.goal = int(json.get("goal", 0))
	run.token_group = int(json.get("tokenGroup", 0))
	if run.token_group <= 0:
		run.token_group = Balance.DEFAULT_TOKEN_GROUP
	for tower: Dictionary in json.get("towers", []):
		var target := TowerTarget.new(str(tower.get("towerId", "")), str(tower.get("prompt", "")),
				int(tower.get("value", Balance.DEFAULT_WORD_VALUE)))
		if run.token_group > 0:
			@warning_ignore("integer_division")
			target.group = run.towers.size() / run.token_group
		run.towers.append(target)
	for token: Dictionary in json.get("tokens", []):
		run.tokens.append(TowerToken.new(str(token.get("tokenId", "")), str(token.get("word", "")),
				str(token.get("speechLang", "")) if token.get("speechLang") != null else ""))
	return run
