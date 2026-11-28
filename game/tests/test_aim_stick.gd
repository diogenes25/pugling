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
