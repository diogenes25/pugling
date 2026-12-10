extends TestSuite
## The right thumb's aim stick: where it may start, what letting go fires.

const WIDTH: float = 1000.0


func _touch(index: int, pressed: bool, at: Vector2) -> InputEventScreenTouch:
	var touch := InputEventScreenTouch.new()
	touch.index = index
	touch.pressed = pressed
	touch.position = at
	return touch


func _drag(index: int, at: Vector2) -> InputEventScreenDrag:
	var drag := InputEventScreenDrag.new()
	drag.index = index
	drag.position = at
	return drag


func _free(_at: Vector2) -> bool:
	return false


func _stroke(stick: AimStick, from: Vector2, to: Vector2, blocked: Callable) -> void:
	stick.handle(_touch(1, true, from), WIDTH, blocked)
	stick.handle(_drag(1, to), WIDTH, blocked)
	stick.handle(_touch(1, false, to), WIDTH, blocked)


func test_a_drag_on_the_right_fires_where_it_points() -> void:
	var stick := AimStick.new()
	_stroke(stick, Vector2(700, 400), Vector2(700, 310), _free)
	var shots := stick.take_released()
	equal(1, shots.size())
	check(shots.size() == 1 and shots[0].is_equal_approx(Vector2(0, -1)), "an upward drag to aim up, got %s" % [shots])
	equal(0, stick.take_released().size())


func test_a_short_tap_fires_at_the_nearest_skeleton() -> void:
	var stick := AimStick.new()
	_stroke(stick, Vector2(700, 400), Vector2(705, 402), _free)
	equal([Vector2.ZERO] as Array[Vector2], stick.take_released())


func test_the_left_half_belongs_to_the_walking_stick() -> void:
	var stick := AimStick.new()
	_stroke(stick, Vector2(300, 400), Vector2(300, 300), _free)
	equal(0, stick.take_released().size())


func test_a_touch_on_a_button_never_aims() -> void:
	var stick := AimStick.new()
	_stroke(stick, Vector2(900, 650), Vector2(900, 550), func(at: Vector2) -> bool: return at.y > 600)
	equal(0, stick.take_released().size())
	check(not stick.held(), "the stick not to hold the button's finger")


func test_letting_go_after_a_pause_fires_nothing() -> void:
	var stick := AimStick.new()
	stick.handle(_touch(1, true, Vector2(700, 400)), WIDTH, _free)
	stick.handle(_drag(1, Vector2(790, 400)), WIDTH, _free)
	stick.release()
	stick.handle(_touch(1, false, Vector2(790, 400)), WIDTH, _free)
	equal(0, stick.take_released().size())


func test_dragging_back_to_the_middle_and_letting_go_cancels() -> void:
	var stick := AimStick.new()
	stick.handle(_touch(1, true, Vector2(700, 400)), WIDTH, _free)
	stick.handle(_drag(1, Vector2(780, 400)), WIDTH, _free)
	stick.handle(_drag(1, Vector2(703, 401)), WIDTH, _free)
	stick.handle(_touch(1, false, Vector2(703, 401)), WIDTH, _free)
	equal(0, stick.take_released().size())


# B-1620, way 2: a thumb between the two sticks belonged to neither.
func test_every_point_across_the_screen_belongs_to_exactly_one_stick() -> void:
	var orphans := PackedStringArray()
	for x: int in range(0, int(WIDTH), 5):
		var walk := TouchStick.new()
		var aim := AimStick.new()
		var at := Vector2(x, 400)
		walk.handle(_touch(0, true, at), WIDTH)
		aim.handle(_touch(0, true, at), WIDTH, _free)
		if walk.held() == aim.held():
			orphans.append(str(x))
	check(orphans.is_empty(), "every x to start exactly one stick, these start %s: %s" % [
			"both or none", ", ".join(orphans)])


# B-1620, way 3: a lost release (pause, an Android system gesture) kept the stick busy and every new thumb was ignored.
func test_a_new_finger_on_the_right_takes_over_a_hanging_one() -> void:
	var stick := AimStick.new()
	stick.handle(_touch(1, true, Vector2(700, 400)), WIDTH, _free)
	stick.handle(_drag(1, Vector2(790, 400)), WIDTH, _free)
	# Finger 1's release never arrives; the next thumb lands elsewhere and aims up.
	stick.handle(_touch(2, true, Vector2(800, 300)), WIDTH, _free)
	equal(Vector2(800, 300), stick.center)
	stick.handle(_drag(2, Vector2(800, 210)), WIDTH, _free)
	stick.handle(_touch(2, false, Vector2(800, 210)), WIDTH, _free)
	var shots := stick.take_released()
	check(shots.size() == 1 and shots[0].is_equal_approx(Vector2(0, -1)), "only the new thumb's upward shot, got %s" % [shots])
	# The old finger's late release fires nothing.
	stick.handle(_touch(1, false, Vector2(790, 400)), WIDTH, _free)
	equal(0, stick.take_released().size())


# Statement of intent: the two sticks are separate objects, so the take-over cannot reach the walking stick today; the
# case holds that a right-hand take-over never becomes a reason to share state between them.
func test_taking_over_on_the_right_leaves_the_walking_thumb_alone() -> void:
	var walk := TouchStick.new()
	var aim := AimStick.new()
	var events: Array[InputEvent] = [_touch(0, true, Vector2(200, 500)), _drag(0, Vector2(290, 500)),
			_touch(1, true, Vector2(700, 400)), _touch(2, true, Vector2(800, 300))]
	for event: InputEvent in events:
		walk.handle(event, WIDTH)
		aim.handle(event, WIDTH, _free)
	check(walk.held() and walk.vector.is_equal_approx(Vector2(1, 0)), "the left thumb to keep walking right")
	equal(Vector2(800, 300), aim.center)


# B-1620, way 1: the buttons' hit zones were grown by 8 px, so a thumb beside "geben" did not aim.
func test_a_thumb_just_beside_a_button_aims() -> void:
	var button := Rect2(500, 600, 300, 110)
	check(not AimStick.on_button([button], Vector2(804, 650)), "a point 4 px right of the button to be free")
	check(AimStick.on_button([button], Vector2(790, 650)), "a point on the button to be on it")


func test_the_bottom_buttons_leave_one_button_width_free_beside_the_aim_corner() -> void:
	var screen_width := 1600.0
	var give_width := 300.0
	var right := AimStick.buttons_right(screen_width, give_width)
	check(right <= screen_width - AimStick.CORNER - give_width,
			"the give button's right edge %s to be one button width left of the corner at %s" % [right,
			screen_width - AimStick.CORNER])


# B-1620, AK 4: every turned-away finger names its reason in the game log.
func test_a_turned_away_finger_names_its_reason() -> void:
	var stick := AimStick.new()
	equal("Zone", stick.handle(_touch(1, true, Vector2(300, 400)), WIDTH, _free))
	equal("Knopf", stick.handle(_touch(1, true, Vector2(900, 650)), WIDTH, func(at: Vector2) -> bool: return at.y > 600))
	equal("", stick.handle(_touch(1, true, Vector2(700, 400)), WIDTH, _free))
	equal("belegt, übernommen", stick.handle(_touch(2, true, Vector2(800, 300)), WIDTH, _free))
	equal("", stick.handle(_drag(2, Vector2(800, 250)), WIDTH, _free))


# B-1620 review: Android cancels a touch on a system gesture; that must drop the aim, not fire it.
func test_a_canceled_touch_fires_nothing_and_frees_the_stick() -> void:
	var stick := AimStick.new()
	stick.handle(_touch(1, true, Vector2(700, 400)), WIDTH, _free)
	stick.handle(_drag(1, Vector2(790, 400)), WIDTH, _free)
	var cancel := _touch(1, false, Vector2(790, 400))
	cancel.canceled = true
	stick.handle(cancel, WIDTH, _free)
	equal(0, stick.take_released().size())
	check(not stick.held(), "a canceled touch to free the stick")


# B-1620 review: "geben" and "Verbessern" moved into the left half, so the walking stick must leave their touches alone.
func test_a_tap_on_a_button_in_the_left_half_does_not_walk() -> void:
	var walk := TouchStick.new()
	var on_button := func(at: Vector2) -> bool: return Rect2(300, 600, 260, 110).has_point(at)
	check(not walk.handle(_touch(0, true, Vector2(400, 650)), WIDTH, on_button), "a tap on the button not to start walking")
	check(walk.handle(_touch(1, true, Vector2(200, 400)), WIDTH, on_button), "a thumb beside it to walk")
