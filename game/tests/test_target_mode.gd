extends TestSuite
## What a tower aims at (B-953).

const C := TargetMode.Candidate


func _crowd() -> Array[TargetMode.Candidate]:
	# remaining, distance, hit points: the first is furthest along, the second nearest, the third toughest and last.
	return [C.new(10.0, 6.0, 2), C.new(30.0, 2.0, 2), C.new(50.0, 7.0, 9)]


func test_the_first_mode_takes_the_skeleton_furthest_along_the_road() -> void:
	equal(0, TargetMode.pick(TargetMode.Mode.FIRST, _crowd()))


func test_the_last_mode_takes_the_skeleton_that_has_just_come() -> void:
	equal(2, TargetMode.pick(TargetMode.Mode.LAST, _crowd()))


func test_the_nearest_mode_takes_the_skeleton_closest_to_the_tower() -> void:
	equal(1, TargetMode.pick(TargetMode.Mode.NEAREST, _crowd()))


func test_the_strongest_mode_takes_the_most_hit_points() -> void:
	equal(2, TargetMode.pick(TargetMode.Mode.STRONGEST, _crowd()))


func test_a_tie_goes_to_the_skeleton_furthest_along() -> void:
	var tied: Array[TargetMode.Candidate] = [C.new(40.0, 3.0, 4), C.new(20.0, 3.0, 4), C.new(30.0, 3.0, 4)]
	equal(1, TargetMode.pick(TargetMode.Mode.NEAREST, tied))
	equal(1, TargetMode.pick(TargetMode.Mode.STRONGEST, tied))


func test_nobody_in_reach_picks_nobody() -> void:
	equal(-1, TargetMode.pick(TargetMode.Mode.FIRST, [] as Array[TargetMode.Candidate]))


func test_the_button_cycles_through_the_four_modes_and_back() -> void:
	var mode := TargetMode.Mode.FIRST
	var seen: Array[int] = []
	for i: int in 4:
		mode = TargetMode.next(mode)
		seen.append(mode)
	equal([1, 2, 3, 0] as Array[int], seen)
	equal(4, TargetMode.TITLES.size())
