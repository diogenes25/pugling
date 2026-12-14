extends TestSuite
## Where the signs on the field stand (B-1047, B-1626): free spots stay, a covered sign moves up or down to the
## nearest free spot, never off the screen and never onto what is blocked.

const SCREEN := Rect2(0, 0, 1000, 600)


func test_a_sign_on_a_free_spot_stays_where_it_belongs() -> void:
	var layout := LabelLayout.new(SCREEN)
	layout.block(Rect2(0, 0, 100, 50))
	equal(Rect2(400, 300, 120, 40), layout.place(Rect2(400, 300, 120, 40)))


func test_two_signs_on_one_spot_end_up_apart_the_later_one_on_the_nearer_side() -> void:
	var layout := LabelLayout.new(SCREEN)
	var first := layout.place(Rect2(400, 300, 120, 40))
	var above := layout.place(Rect2(420, 290, 120, 40))
	var below := layout.place(Rect2(380, 320, 120, 40))
	equal(Rect2(400, 300, 120, 40), first)
	check(above.end.y <= first.position.y and above.position.x == 420.0, "the one wanted higher to move up, got %s" % above)
	check(below.position.y >= first.end.y and below.position.x == 380.0, "the one wanted lower to move down, got %s" % below)
	equal(0, layout.overlaps())


func test_a_sign_never_lands_on_what_is_blocked() -> void:
	# The hero's carrying strength under the store's word (B-1626): the bar stays, the word moves.
	var layout := LabelLayout.new(SCREEN)
	var bars := Rect2(440, 330, 120, 40)
	layout.block(bars)
	var word := layout.place(Rect2(450, 340, 100, 30))
	check(not word.intersects(bars), "the word to leave the bars, got %s" % word)
	equal(0, layout.overlaps())


func test_a_sign_under_the_top_edge_moves_down_instead() -> void:
	# The HUD fills the top left: a tower sign there can only go down.
	var layout := LabelLayout.new(SCREEN)
	var hud := Rect2(0, 0, 540, 80)
	layout.block(hud)
	var sign := layout.place(Rect2(100, 20, 120, 40))
	check(sign.position.y >= hud.end.y and SCREEN.encloses(sign), "the sign below the HUD on the screen, got %s" % sign)


func test_a_sign_sticking_out_of_the_screen_is_pulled_back() -> void:
	var layout := LabelLayout.new(SCREEN)
	var sign := layout.place(Rect2(950, -10, 120, 40))
	equal(Rect2(880, 0, 120, 40), sign)


func test_a_sign_with_no_free_spot_in_reach_stays_put_and_counts_as_overlap() -> void:
	var layout := LabelLayout.new(SCREEN)
	layout.block(Rect2(0, 0, 1000, 600))
	equal(Rect2(400, 300, 120, 40), layout.place(Rect2(400, 300, 120, 40)))
	equal(1, layout.overlaps())


func test_blocked_rects_on_each_other_are_no_overlap_of_the_signs() -> void:
	var layout := LabelLayout.new(SCREEN)
	layout.block(Rect2(0, 0, 200, 100))
	layout.block(Rect2(100, 50, 200, 100))
	equal(0, layout.overlaps())


func test_a_sign_caught_between_the_top_edge_and_a_tall_list_moves_sideways() -> void:
	# The badge of a tower off screen at the top right, over the pick list on the right (smoke_level, full store).
	var layout := LabelLayout.new(SCREEN)
	var list := Rect2(800, 60, 200, 500)
	layout.block(list)
	var badge := layout.place(Rect2(820, 10, 130, 100))
	check(not badge.intersects(list) and SCREEN.encloses(badge) and badge.position.y == 10.0,
			"the badge to move left beside the list, got %s" % badge)
	equal(0, layout.overlaps())


func test_the_signs_are_the_placed_rects_without_the_blocked_ones() -> void:
	var layout := LabelLayout.new(SCREEN)
	layout.block(Rect2(0, 0, 100, 50))
	var placed := layout.place(Rect2(400, 300, 120, 40))
	equal([placed] as Array[Rect2], layout.signs())


func test_at_the_same_distance_above_and_below_a_sign_moves_up() -> void:
	# Signs hang over what they name.
	var layout := LabelLayout.new(SCREEN)
	var first := layout.place(Rect2(400, 300, 120, 40))
	var second := layout.place(Rect2(400, 300, 120, 40))
	check(second.end.y <= first.position.y and second.position.x == 400.0, "the second one above the first, got %s" % second)


func test_a_free_spot_within_reach_is_taken() -> void:
	# Blocked down to y 350: the nearest free spot below is 258 px away, inside REACH.
	var layout := LabelLayout.new(SCREEN)
	layout.block(Rect2(0, 0, 1000, 350))
	var sign := layout.place(Rect2(400, 100, 120, 40))
	check(sign.position.y >= 353.0 and sign.position.y - 100.0 <= LabelLayout.REACH, "the sign below the block, got %s" % sign)
	equal(0, layout.overlaps())


func test_a_free_spot_beyond_reach_is_not_taken() -> void:
	# Blocked down to y 500: the nearest free spot is 403 px away, where the sign would point at the wrong tower.
	var layout := LabelLayout.new(SCREEN)
	layout.block(Rect2(0, 0, 1000, 500))
	equal(Rect2(400, 100, 120, 40), layout.place(Rect2(400, 100, 120, 40)))
	equal(1, layout.overlaps())


func test_a_moved_sign_keeps_the_gap_to_the_one_it_made_way_for() -> void:
	var layout := LabelLayout.new(SCREEN)
	var first := layout.place(Rect2(400, 300, 120, 40))
	var second := layout.place(Rect2(400, 300, 120, 40))
	check(first.position.y - second.end.y >= 3.0, "a gap of 3 px between the signs, got %s" % second)


func _sign_of(bounds: Rect2, offset: Vector2, drawn: Array[Rect2]) -> Overlay.TowerSign:
	var sign := Overlay.TowerSign.new()
	sign.bounds = bounds
	sign.offset = offset
	sign.drawn = drawn
	return sign


func test_a_painted_rectangle_inside_the_plan_is_no_escape() -> void:
	var sign := _sign_of(Rect2(100, 100, 100, 60), Vector2.ZERO, [Rect2(110, 110, 80, 40)])
	equal(0, sign.escaped().size())


func test_a_painted_rectangle_beyond_the_plan_is_an_escape() -> void:
	# The ring of the level badge sticking two pixels out of the plan to the left.
	var sign := _sign_of(Rect2(100, 100, 100, 60), Vector2.ZERO, [Rect2(98, 110, 40, 40)])
	equal(1, sign.escaped().size())


func test_the_plan_moves_with_the_layout_when_the_sign_gave_way() -> void:
	# Moved 30 down by the layout: the painted panel stands there, the planned spot is where it was.
	var sign := _sign_of(Rect2(100, 100, 100, 60), Vector2(0, 30), [Rect2(110, 150, 80, 40)])
	equal(0, sign.escaped().size())
	var unmoved := _sign_of(Rect2(100, 100, 100, 60), Vector2.ZERO, [Rect2(110, 150, 80, 40)])
	equal(1, unmoved.escaped().size())
