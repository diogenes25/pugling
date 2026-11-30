extends TestSuite
## The hero glides around towers and the tent instead of standing still in front of them (B-1046).

const RADIUS: float = 0.45
const STEP: float = 0.1


func _map() -> MapInfo:
	var def := LevelDef.new()
	def.size = Vector2(40, 30)
	var map := MapInfo.new(def)
	map.block(Vector2(20, 15), 1.0)
	return map


## Walks [param steps] steps in one direction and reports whether the body ever stood inside the obstacle.
func _walk(map: MapInfo, from: Vector2, direction: Vector2, steps: int) -> Dictionary:
	var at := from
	var inside := false
	for i: int in steps:
		at = map.slide(at, direction * STEP, RADIUS)
		inside = inside or at.distance_to(Vector2(20, 15)) < 1.0 + RADIUS - 0.001
	return {"at": at, "inside": inside}


func test_head_on_the_hero_glides_around_a_tower_and_gets_past_it() -> void:
	var walk := _walk(_map(), Vector2(16, 15), Vector2.RIGHT, 80)
	var at: Vector2 = walk["at"]
	check(at.x > 21.5, "past the tower (x %.2f)" % at.x)
	check(not walk["inside"], "never inside the tower")


func test_a_slanted_step_glides_to_the_side_it_leans_to() -> void:
	var map := _map()
	# Just in front of the tower, leaning a little to one side.
	var start := Vector2(20 - 1.0 - RADIUS - 0.01, 15)
	var down := map.slide(start, Vector2(1, 0.2).normalized() * STEP, RADIUS)
	check(down.y > 15.0, "leaning down, he goes round below (y %.3f)" % down.y)
	near(STEP, start.distance_to(down))
	# And leaning up, round above: the side follows the lean, it is not one fixed side.
	var up := map.slide(start, Vector2(1, -0.2).normalized() * STEP, RADIUS)
	check(up.y < 15.0, "leaning up, he goes round above (y %.3f)" % up.y)


func test_the_edge_of_the_map_still_lets_him_slide_along_it() -> void:
	var map := _map()
	var next := map.slide(Vector2(5, RADIUS + 0.01), Vector2(1, -1).normalized() * STEP, RADIUS)
	check(next.x > 5.0 and is_equal_approx(next.y, RADIUS + 0.01), "slides along the edge (%s)" % next)


func test_with_no_way_at_all_he_stays_where_he_is() -> void:
	var map := _map()
	# Wedged: circles just beyond each side step and behind him, so he stands free but no step is.
	var start := Vector2(20 - 1.0 - RADIUS - 0.01, 15)
	map.block(start + Vector2(0, -1.3), 0.8)
	map.block(start + Vector2(0, 1.3), 0.8)
	map.block(start + Vector2(-1.3, 0), 0.8)
	check(map.walkable(start, RADIUS), "he stands free")
	equal(start, map.slide(start, Vector2.RIGHT * STEP, RADIUS))


func test_standing_inside_a_circle_he_cannot_step_deeper_into_it() -> void:
	var map := _map()
	# A tower footprint laid over him: every step that goes further in is refused.
	var start := Vector2(20 - 0.5, 15)
	equal(start, map.slide(start, Vector2.RIGHT * STEP, RADIUS))
