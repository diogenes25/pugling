extends TestSuite
## Which tower the right thumb's aim line leads to (handing a word over by aiming).

const REACH: float = 9.0
const RADIUS: float = 1.6
var _none := PackedVector2Array()


func test_a_tower_straight_ahead_is_hit() -> void:
	equal(0, AimLine.tower_hit(Vector2.ZERO, Vector2(1, 0), PackedVector2Array([Vector2(5, 0.5)]), _none, REACH, RADIUS))


func test_a_tower_beside_the_line_behind_the_hero_or_out_of_reach_is_not() -> void:
	var towers := PackedVector2Array([Vector2(5, 3), Vector2(-5, 0), Vector2(12, 0)])
	equal(-1, AimLine.tower_hit(Vector2.ZERO, Vector2(1, 0), towers, _none, REACH, RADIUS))


func test_the_nearer_of_two_towers_on_the_line_wins() -> void:
	var towers := PackedVector2Array([Vector2(8, 0), Vector2(4, -1)])
	equal(1, AimLine.tower_hit(Vector2.ZERO, Vector2(1, 0), towers, _none, REACH, RADIUS))


func test_a_skeleton_in_front_of_the_tower_takes_the_shot() -> void:
	var towers := PackedVector2Array([Vector2(6, 0)])
	equal(-1, AimLine.tower_hit(Vector2.ZERO, Vector2(1, 0), towers, PackedVector2Array([Vector2(3, 0.3)]), REACH, RADIUS))


func test_a_skeleton_behind_the_tower_or_beside_the_line_does_not() -> void:
	var towers := PackedVector2Array([Vector2(6, 0)])
	var enemies := PackedVector2Array([Vector2(8, 0), Vector2(3, 2.5)])
	equal(0, AimLine.tower_hit(Vector2.ZERO, Vector2(1, 0), towers, enemies, REACH, RADIUS))


func test_no_direction_aims_at_nothing() -> void:
	equal(-1, AimLine.tower_hit(Vector2.ZERO, Vector2.ZERO, PackedVector2Array([Vector2(1, 0)]), _none, REACH, RADIUS))
